// Ricerca nei documenti di una cartella, per (ask "domanda" :docs "cartella"), (docs-search ...) e l'agente:
//   - il testo dei file (testo semplice; Word, Excel, PowerPoint e OpenDocument leggendo l'XML; PDF, RTF, email con i
//     filtri di Windows, gli stessi di Windows Search) diviso in pezzi di circa 1000 caratteri;
//   - ogni pezzo diventa un vettore (embedding) con Qwen3-Embedding 0.6B su llama-server, sul PC: lo stesso modello della
//     ricerca per significato di CorbolFile, che di solito lo ha già scaricato. Senza il modello si cercano le parole;
//   - l'indice sta in %LOCALAPPDATA%\CorbolPrompt\docs, uno per cartella, e si aggiorna solo per i file cambiati;
//   - mai i file con chiavi e credenziali (AiGuard.ForbiddenPath), né cartelle come .git, node_modules, bin, obj.
// Niente esce dal PC per costruire l'indice. I pezzi trovati vanno al servizio scelto solo con (ask ... :docs).
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Corbol;

namespace CorbolPrompt
{
    // ---------------------------------------------------------------------------------------------
    // llama-server con il modello degli embeddings, avviato alla prima richiesta e chiuso dopo 3 minuti senza uso
    sealed class EmbedServer
    {
        public static readonly EmbedServer Instance = new EmbedServer();
        const int IdleMinutes = 3;

        readonly object gate = new object();
        Process proc;
        int port, busy;
        string key;
        DateTime lastUse;
        Timer idleTimer;

        public static bool ModelReady
        {
            get { return AiDownloader.ModelPath(AiCatalog.Embedding) != null && AiDownloader.LlamaReady("cpu"); }
        }

        // Vettori normalizzati (lunghezza 1), uno per testo, nello stesso ordine
        public float[][] Embed(IList<string> texts)
        {
            Exception last = null;
            for (int attempt = 0; attempt < 2; attempt++)
            {
                int p; string k;
                lock (gate) { EnsureRunningLocked(); p = port; k = key; busy++; }
                try { return Post(p, k, texts); }
                catch (Exception ex)
                {
                    last = ex;
                    lock (gate) if (proc == null || proc.HasExited) StopLocked(); else if (!(ex is WebException)) break;
                }
                finally { lock (gate) { busy--; lastUse = DateTime.Now; } }
            }
            throw last;
        }

        void EnsureRunningLocked()
        {
            if (proc != null && !proc.HasExited) return;
            StopLocked();
            string model = AiDownloader.ModelPath(AiCatalog.Embedding);
            string exe = AiDownloader.ServerExe("cpu");   // il modello è piccolo: il processore basta e non disturba la scheda video
            if (model == null || exe == null)
                throw new Exception(L.T("Il modello degli embeddings non è scaricato: (docs-download).", "The embeddings model is not downloaded: (docs-download)."));
            port = LocalAi.FreePort();
            key = LocalAi.RandomKey();
            var a = new StringBuilder();
            a.Append("-m \"").Append(model).Append("\" --embedding --pooling last -c 8192 -np 4 -b 4096 -ub 4096");
            a.Append(" --host 127.0.0.1 --port ").Append(port).Append(" --api-key ").Append(key);
            a.Append(" -ngl 0 -t ").Append(Math.Max(1, Environment.ProcessorCount / 2));
            var p = new Process
            {
                StartInfo = new ProcessStartInfo(exe)
                {
                    Arguments = a.ToString(), WorkingDirectory = Path.GetDirectoryName(exe), UseShellExecute = false, CreateNoWindow = true,
                    RedirectStandardOutput = true, RedirectStandardError = true
                }
            };
            p.OutputDataReceived += delegate { };
            p.ErrorDataReceived += delegate { };
            p.Start();
            proc = p;
            LocalAi.AttachToJob(p);
            try { p.PriorityClass = ProcessPriorityClass.BelowNormal; } catch { }
            p.BeginOutputReadLine();
            p.BeginErrorReadLine();
            var sw = Stopwatch.StartNew();
            while (!Healthy())
            {
                if (p.HasExited) { proc = null; throw new Exception(L.F("Il motore degli embeddings si è chiuso durante l'avvio (codice {0}).", "The embeddings engine closed while starting (code {0}).", p.ExitCode)); }
                if (sw.ElapsedMilliseconds > 120000) { StopLocked(); throw new Exception(L.T("Il motore degli embeddings non è partito in tempo.", "The embeddings engine did not start in time.")); }
                Thread.Sleep(200);
            }
            lastUse = DateTime.Now;
            if (idleTimer == null) idleTimer = new Timer(delegate { StopIfIdle(); }, null, 30000, 30000);
        }

        bool Healthy()
        {
            try
            {
                var req = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:" + port + "/health");
                req.Timeout = 2000;
                req.Proxy = null;
                req.Headers[HttpRequestHeader.Authorization] = "Bearer " + key;
                using (var resp = (HttpWebResponse)req.GetResponse()) return resp.StatusCode == HttpStatusCode.OK;
            }
            catch { return false; }
        }

        static float[][] Post(int port, string key, IList<string> texts)
        {
            var req = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:" + port + "/v1/embeddings");
            req.Method = "POST";
            req.ContentType = "application/json";
            req.Proxy = null;
            req.Timeout = req.ReadWriteTimeout = 15 * 60 * 1000;
            req.Headers[HttpRequestHeader.Authorization] = "Bearer " + key;
            byte[] body = Encoding.UTF8.GetBytes(AiJson.Json.Serialize(new Dictionary<string, object> { { "input", texts.ToArray() }, { "model", "embedding" } }));
            using (var s = req.GetRequestStream()) s.Write(body, 0, body.Length);
            string json;
            using (var resp = (HttpWebResponse)req.GetResponse())
            using (var r = new StreamReader(resp.GetResponseStream(), Encoding.UTF8)) json = r.ReadToEnd();
            var data = AiJson.Get(AiJson.Parse(json), "data") as IList;
            if (data == null || data.Count != texts.Count) throw new Exception(L.T("Risposta non valida dal motore degli embeddings.", "Invalid answer from the embeddings engine."));
            var res = new float[texts.Count][];
            for (int i = 0; i < data.Count; i++)
            {
                var item = data[i] as IDictionary<string, object>;
                int idx = i;
                object io;
                if (item != null && item.TryGetValue("index", out io) && io != null) idx = Convert.ToInt32(io, CultureInfo.InvariantCulture);
                var arr = item != null ? AiJson.Get(item, "embedding") as IList : null;
                if (arr == null || idx < 0 || idx >= res.Length) throw new Exception(L.T("Risposta non valida dal motore degli embeddings.", "Invalid answer from the embeddings engine."));
                var v = new float[arr.Count];
                for (int j = 0; j < v.Length; j++) v[j] = Convert.ToSingle(arr[j], CultureInfo.InvariantCulture);
                res[idx] = DocIndex.Normalize(v);
            }
            return res;
        }

        public void Stop() { lock (gate) StopLocked(); }

        void StopLocked()
        {
            var p = proc;
            proc = null;
            if (p == null) return;
            try { if (!p.HasExited) { p.Kill(); p.WaitForExit(5000); } } catch { }
            try { p.Dispose(); } catch { }
        }

        void StopIfIdle()
        {
            if (!Monitor.TryEnter(gate)) return;
            try { if (proc != null && busy == 0 && DateTime.Now - lastUse > TimeSpan.FromMinutes(IdleMinutes)) StopLocked(); }
            finally { Monitor.Exit(gate); }
        }
    }

    // ---------------------------------------------------------------------------------------------
    // Il testo di un documento
    static class DocText
    {
        public const long MaxBytes = 30L << 20;
        public const int MaxChars = 400000;     // circa 400 pezzi per file al massimo

        static readonly HashSet<string> TextExts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".txt", ".md", ".markdown", ".csv", ".tsv", ".log", ".json", ".xml", ".ini", ".cfg", ".conf", ".yaml", ".yml", ".toml",
            ".cs", ".py", ".js", ".ts", ".java", ".c", ".cpp", ".h", ".hpp", ".go", ".rs", ".php", ".rb", ".sql", ".bat", ".cmd", ".ps1", ".sh",
            ".srt", ".vtt", ".tex", ".nfo", ".css", ".vb", ".lua", ".kt", ".swift", ".lisp", ".lsp", ".el", ".clj", ".abc", ".org", ".rst", ".adoc"
        };
        static readonly HashSet<string> ZipExts = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".docx", ".docm", ".xlsx", ".xlsm", ".pptx", ".pptm", ".odt", ".ods", ".odp" };
        static readonly HashSet<string> FilterExts = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".pdf", ".doc", ".xls", ".ppt", ".rtf", ".msg", ".eml", ".htm", ".html", ".mht", ".xps" };

        public static bool Supported(string path)
        {
            string e = Path.GetExtension(path);
            return TextExts.Contains(e) || ZipExts.Contains(e) || FilterExts.Contains(e);
        }

        // Il testo, "" se non ne ha o non si legge
        public static string Read(string path)
        {
            string e = Path.GetExtension(path);
            try
            {
                if (TextExts.Contains(e)) return ReadPlain(path);
                if (ZipExts.Contains(e)) return ReadZip(path, e.ToLowerInvariant());
                if (e.Equals(".htm", StringComparison.OrdinalIgnoreCase) || e.Equals(".html", StringComparison.OrdinalIgnoreCase))
                    return Html(ReadPlain(path));
                if (FilterExts.Contains(e)) return ReadFiltered(path) ?? "";
            }
            catch { }
            return "";
        }

        static string ReadPlain(string path)
        {
            using (var r = new StreamReader(path, Encoding.UTF8, true))
            {
                var buf = new char[MaxChars];
                int n = r.ReadBlock(buf, 0, buf.Length);
                string s = new string(buf, 0, n);
                return s.IndexOf('\0') >= 0 ? "" : s;   // un file binario con un nome da file di testo
            }
        }

        static string Html(string s)
        {
            s = Regex.Replace(s, @"<(script|style)[^>]*>.*?</\1>", " ", RegexOptions.Singleline | RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"<(br|/p|/div|/li|/h\d|/tr)[^>]*>", "\n", RegexOptions.IgnoreCase);
            return WebUtility.HtmlDecode(Regex.Replace(s, "<[^>]+>", " "));
        }

        // Office e OpenDocument sono zip con dentro XML: si prendono i testi, un a capo per paragrafo
        static string ReadZip(string path, string ext)
        {
            var sb = new StringBuilder();
            using (var z = ZipFile.OpenRead(path))
            {
                IEnumerable<ZipArchiveEntry> parts;
                if (ext.StartsWith(".doc")) parts = z.Entries.Where(x => x.FullName == "word/document.xml" || Regex.IsMatch(x.FullName, @"^word/(header|footer|footnotes)\d*\.xml$"));
                else if (ext.StartsWith(".xls")) parts = z.Entries.Where(x => x.FullName == "xl/sharedStrings.xml" || Regex.IsMatch(x.FullName, @"^xl/worksheets/sheet\d+\.xml$"));
                else if (ext.StartsWith(".ppt")) parts = z.Entries.Where(x => Regex.IsMatch(x.FullName, @"^ppt/slides/slide\d+\.xml$")).OrderBy(x => int.Parse(Regex.Match(x.FullName, @"\d+").Value));
                else parts = z.Entries.Where(x => x.FullName == "content.xml");
                foreach (var part in parts)
                {
                    if (part.Length > 50L << 20) continue;
                    string xml;
                    using (var r = new StreamReader(part.Open(), Encoding.UTF8)) xml = r.ReadToEnd();
                    // fine di paragrafo, riga, cella, diapositiva: un a capo; i numeri delle celle (<v>) restano
                    xml = Regex.Replace(xml, @"</(w:p|a:p|text:p|text:h|row|table:table-row)>", "\n");
                    xml = Regex.Replace(xml, @"<(w:tab|text:tab|w:br|text:line-break)[^>]*/>", " ");
                    xml = Regex.Replace(xml, @"</(c|table:table-cell)>", "\t");
                    sb.Append(WebUtility.HtmlDecode(Regex.Replace(xml, "<[^>]+>", ""))).Append('\n');
                    if (sb.Length > MaxChars) break;
                }
            }
            return sb.Length > MaxChars ? sb.ToString(0, MaxChars) : sb.ToString();
        }

        // I filtri di Windows (IFilter) girano su un thread a parte: se un filtro si blocca, si lascia perdere il file
        static string ReadFiltered(string path)
        {
            string res = null;
            var th = new Thread(() => { try { res = Filter(path, MaxChars); } catch { } }) { IsBackground = true };
            th.SetApartmentState(ApartmentState.STA);
            th.Start();
            return th.Join(30000) ? res : null;
        }

        // ---- IFilter (query.dll), come in CorbolFile ----

        [ComImport, Guid("89BCB740-6119-101A-BCB7-00DD010655AF"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IFilter
        {
            [PreserveSig] int Init(uint grfFlags, uint cAttributes, IntPtr aAttributes, out uint pdwFlags);
            [PreserveSig] int GetChunk(out STAT_CHUNK pStat);
            [PreserveSig] int GetText(ref uint pcwcBuffer, [Out, MarshalAs(UnmanagedType.LPArray)] char[] awcBuffer);
            [PreserveSig] int GetValue(out IntPtr ppPropValue);
            [PreserveSig] int BindRegion(FILTERREGION origPos, ref Guid riid, out IntPtr ppunk);
        }
        [StructLayout(LayoutKind.Sequential)] struct PROPSPEC { public uint ulKind; public IntPtr propid; }
        [StructLayout(LayoutKind.Sequential)] struct FULLPROPSPEC { public Guid guidPropSet; public PROPSPEC psProperty; }
        [StructLayout(LayoutKind.Sequential)]
        struct STAT_CHUNK
        {
            public uint idChunk;
            public int breakType;
            public int flags;
            public uint locale;
            public FULLPROPSPEC attribute;
            public uint idChunkSource, cwcStartSource, cwcLenSource;
        }
        [StructLayout(LayoutKind.Sequential)] struct FILTERREGION { public uint idChunk, cwcStart, cwcExtent; }

        [DllImport("query.dll", CharSet = CharSet.Unicode)] static extern int LoadIFilter(string pwcsPath, IntPtr pUnkOuter, out IntPtr ppIUnk);

        const int FILTER_E_EMBEDDING_UNAVAILABLE = unchecked((int)0x80041707), FILTER_E_LINK_UNAVAILABLE = unchecked((int)0x80041708), FILTER_S_LAST_TEXT = 0x00041709;
        const int CHUNK_TEXT = 1;
        const uint InitFlags = 0x1 | 0x2 | 0x4 | 0x8 | 0x10;

        [ComImport, Guid("b824b49d-22ac-4161-ac8a-9916e8fa3f7f"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IInitializeWithStream { [PreserveSig] int Initialize(System.Runtime.InteropServices.ComTypes.IStream pstream, uint grfMode); }
        [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)]
        static extern int SHCreateStreamOnFileEx(string pszFile, uint grfMode, uint dwAttributes, bool fCreate, IntPtr pstmTemplate, out System.Runtime.InteropServices.ComTypes.IStream ppstm);

        static Guid? FilterClsid(string ext)
        {
            try
            {
                using (var k = Microsoft.Win32.Registry.ClassesRoot.OpenSubKey(ext + "\\PersistentHandler"))
                {
                    string ph = k != null ? k.GetValue(null) as string : null;
                    if (ph == null) return null;
                    using (var f = Microsoft.Win32.Registry.ClassesRoot.OpenSubKey("CLSID\\" + ph + "\\PersistentAddinsRegistered\\{89BCB740-6119-101A-BCB7-00DD010655AF}"))
                    {
                        string c = f != null ? f.GetValue(null) as string : null;
                        Guid v;
                        if (c != null && Guid.TryParse(c, out v)) return v;
                    }
                }
            }
            catch { }
            return null;
        }

        static string Filter(string path, int max)
        {
            IntPtr unk;
            if (LoadIFilter(path, IntPtr.Zero, out unk) == 0 && unk != IntPtr.Zero)
            {
                object o = null;
                try { o = Marshal.GetObjectForIUnknown(unk); return ReadFilter((IFilter)o, max); }
                catch { return null; }
                finally
                {
                    if (o != null) try { Marshal.ReleaseComObject(o); } catch { }
                    Marshal.Release(unk);
                }
            }
            var clsid = FilterClsid(Path.GetExtension(path));
            if (clsid == null) return null;
            object fo = null;
            System.Runtime.InteropServices.ComTypes.IStream st = null;
            try
            {
                fo = Activator.CreateInstance(Type.GetTypeFromCLSID(clsid.Value));
                var iws = fo as IInitializeWithStream;
                if (iws != null)
                {
                    if (SHCreateStreamOnFileEx(path, 0x20, 0, false, IntPtr.Zero, out st) != 0 || st == null) return null;
                    if (iws.Initialize(st, 0) < 0) return null;
                }
                else
                {
                    var pf = fo as System.Runtime.InteropServices.ComTypes.IPersistFile;
                    if (pf == null) return null;
                    pf.Load(path, 0);
                }
                var f = fo as IFilter;
                return f == null ? null : ReadFilter(f, max);
            }
            catch { return null; }
            finally
            {
                if (st != null) try { Marshal.ReleaseComObject(st); } catch { }
                if (fo != null) try { Marshal.ReleaseComObject(fo); } catch { }
            }
        }

        static string ReadFilter(IFilter f, int max)
        {
            uint fl;
            if (f.Init(InitFlags, 0, IntPtr.Zero, out fl) < 0) return null;
            var sb = new StringBuilder();
            var buf = new char[4096];
            for (int chunks = 0; sb.Length < max && chunks < 100000; chunks++)
            {
                STAT_CHUNK st;
                int r = f.GetChunk(out st);
                if (r == FILTER_E_EMBEDDING_UNAVAILABLE || r == FILTER_E_LINK_UNAVAILABLE) continue;
                if (r < 0) break;
                if ((st.flags & CHUNK_TEXT) == 0) continue;
                if (sb.Length > 0) sb.Append(st.breakType >= 2 ? '\n' : ' ');
                while (sb.Length < max)
                {
                    uint n = (uint)buf.Length;
                    int t = f.GetText(ref n, buf);
                    if (t < 0) break;
                    int k = (int)Math.Min(n, (uint)buf.Length);
                    while (k > 0 && buf[k - 1] == '\0') k--;
                    sb.Append(buf, 0, k);
                    if (t == FILTER_S_LAST_TEXT) break;
                }
            }
            return sb.ToString();
        }
    }

    // ---------------------------------------------------------------------------------------------
    sealed class DocChunk
    {
        public string File;        // percorso relativo alla cartella
        public int Start;          // posizione nel testo del file
        public string Text;
        public float[] Vec;        // null = senza vettore (modello non disponibile quando si è letto il file)
    }

    sealed class DocHit
    {
        public DocChunk Chunk;
        public double Score;
    }

    sealed class DocIndex
    {
        public const int ChunkChars = 1000, Overlap = 150, MaxFiles = 5000;
        // Somiglianza minima con il modello (misurata con Qwen3-Embedding: pezzi pertinenti 0,6-0,7, domande fuori tema sotto 0,3)
        public const double MinSemantic = 0.40;
        const int Magic = 0x43444F31;   // "CDO1"
        const string QueryInstruction = "Instruct: Given a question, retrieve the passages of documents that answer it\nQuery: ";

        public readonly string Folder;
        public string IndexPath;
        // Testi → vettori normalizzati; null = solo parole. Il nome identifica il modello: se cambia, i vettori si rifanno
        public Func<IList<string>, float[][]> Embedder;
        public string EmbedderName = "";

        sealed class FileEntry { public long Size, Mtime; public List<DocChunk> Chunks = new List<DocChunk>(); }
        Dictionary<string, FileEntry> files = new Dictionary<string, FileEntry>(StringComparer.OrdinalIgnoreCase);
        string storedModel = "";

        public int FileCount { get { return files.Count; } }
        public int ChunkCount { get { return files.Values.Sum(f => f.Chunks.Count); } }
        public int VectorCount { get { return files.Values.Sum(f => f.Chunks.Count(c => c.Vec != null)); } }

        public static string DefaultDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CorbolPrompt", "docs"); }
        }

        public DocIndex(string folder, string dir = null)
        {
            Folder = Path.GetFullPath(folder).TrimEnd('\\');
            string id;
            using (var sha = SHA1.Create())
                id = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(Folder.ToLowerInvariant()))).Replace("-", "").Substring(0, 16).ToLowerInvariant();
            IndexPath = Path.Combine(dir ?? DefaultDir, id + ".idx");
        }

        // ---- aggiornamento ----

        public sealed class Stats { public int Read, Unchanged, Removed, Skipped, Embedded; public List<string> Errors = new List<string>(); }

        // I file della cartella (e sottocartelle) che si possono leggere
        IEnumerable<string> Walk(string dir, int depth)
        {
            if (depth > 12) yield break;
            string[] fs = new string[0], ds = new string[0];
            try { fs = Directory.GetFiles(dir); ds = Directory.GetDirectories(dir); } catch { }
            foreach (var f in fs.OrderBy(x => x, StringComparer.OrdinalIgnoreCase)) yield return f;
            foreach (var d in ds.OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
            {
                string n = Path.GetFileName(d);
                if (n.StartsWith(".") || SkipDirs.Contains(n)) continue;
                try { if ((new DirectoryInfo(d).Attributes & (FileAttributes.Hidden | FileAttributes.System | FileAttributes.ReparsePoint)) != 0) continue; } catch { continue; }
                foreach (var f in Walk(d, depth + 1)) yield return f;
            }
        }

        static readonly HashSet<string> SkipDirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { "node_modules", "bin", "obj", "packages", "__pycache__", "venv", "env", "target", "dist", "build", "$RECYCLE.BIN", "System Volume Information" };

        public Stats Update(Func<bool> cancelled, Action<string> progress)
        {
            if (!Directory.Exists(Folder)) throw new DirectoryNotFoundException(Folder);
            if (AiGuard.ForbiddenPath(Folder) != null) throw new UnauthorizedAccessException(L.F("cartella con chiavi o credenziali, non si indicizza: {0}", "folder with keys or credentials, not indexed: {0}", Folder));
            Load();
            var st = new Stats();
            bool modelChanged = storedModel != EmbedderName;
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int count = 0;
            foreach (var full in Walk(Folder, 0))
            {
                if (cancelled != null && cancelled()) break;
                if (!DocText.Supported(full)) continue;
                if (AiGuard.ForbiddenPath(full) != null) { st.Skipped++; continue; }
                if (++count > MaxFiles) { st.Errors.Add(L.F("più di {0} file: gli altri non si leggono", "more than {0} files: the others are not read", MaxFiles)); break; }
                string rel = full.Substring(Folder.Length).TrimStart('\\');
                seen.Add(rel);
                FileInfo fi;
                try { fi = new FileInfo(full); } catch { continue; }
                if (fi.Length > DocText.MaxBytes) { st.Skipped++; continue; }
                long mt = fi.LastWriteTimeUtc.Ticks;
                FileEntry e;
                if (files.TryGetValue(rel, out e) && e.Size == fi.Length && e.Mtime == mt) { st.Unchanged++; continue; }
                if (progress != null) progress(rel);
                string text = DocText.Read(full);
                e = new FileEntry { Size = fi.Length, Mtime = mt, Chunks = Split(rel, text) };
                files[rel] = e;
                st.Read++;
            }
            foreach (var gone in files.Keys.Where(k => !seen.Contains(k)).ToList()) { files.Remove(gone); st.Removed++; }
            // i vettori che mancano (file nuovi o cambiati, modello cambiato o appena scaricato)
            if (Embedder != null)
            {
                var todo = files.Values.SelectMany(f => f.Chunks).Where(c => c.Vec == null || modelChanged).ToList();
                for (int i = 0; i < todo.Count; i += 16)
                {
                    if (cancelled != null && cancelled()) break;
                    var batch = todo.Skip(i).Take(16).ToList();
                    if (progress != null) progress(L.F("vettori {0}/{1}", "vectors {0}/{1}", i, todo.Count));
                    var vs = Embedder(batch.Select(c => "File: " + Path.GetFileName(c.File) + "\n" + c.Text).ToList());
                    for (int j = 0; j < batch.Count; j++) batch[j].Vec = vs[j];
                    st.Embedded += batch.Count;
                }
                storedModel = EmbedderName;
            }
            else if (modelChanged && storedModel.Length > 0)
            {
                // senza modello: i vettori vecchi restano (si usano solo con lo stesso modello)
            }
            Save();
            return st;
        }

        // Pezzi di circa ChunkChars caratteri che finiscono a fine paragrafo o frase, con un po' di sovrapposizione
        public static List<DocChunk> Split(string file, string text)
        {
            var list = new List<DocChunk>();
            text = Regex.Replace(text ?? "", @"[ \t\f\v ]+", " ");
            text = Regex.Replace(text, @"\s*\n\s*\n\s*", "\n\n").Trim();
            if (text.Length == 0) return list;
            int pos = 0;
            while (pos < text.Length)
            {
                int end = Math.Min(text.Length, pos + ChunkChars);
                if (end < text.Length)
                {
                    int min = pos + ChunkChars / 2;
                    int cut = text.LastIndexOf("\n\n", end, end - min, StringComparison.Ordinal);
                    if (cut < 0) cut = LastSentenceEnd(text, min, end);
                    if (cut < 0) cut = text.LastIndexOf(' ', end - 1, end - min);
                    if (cut > min) end = cut;
                }
                string t = text.Substring(pos, end - pos).Trim();
                if (t.Length > 0) list.Add(new DocChunk { File = file, Start = pos, Text = t });
                if (end >= text.Length) break;
                int next = end - Overlap;
                if (next <= pos) next = end;
                // la sovrapposizione parte da inizio parola
                int sp = text.IndexOf(' ', next);
                pos = sp > 0 && sp < end ? sp + 1 : next;
            }
            return list;
        }

        static int LastSentenceEnd(string t, int min, int end)
        {
            for (int i = end - 1; i > min; i--)
                if ((t[i - 1] == '.' || t[i - 1] == '!' || t[i - 1] == '?' || t[i - 1] == '\n') && (t[i] == ' ' || t[i] == '\n')) return i;
            return -1;
        }

        // ---- ricerca ----

        static readonly CompareInfo Cmp = CultureInfo.InvariantCulture.CompareInfo;
        const CompareOptions Loose = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
        static readonly HashSet<string> Stop = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "che", "chi", "cosa", "come", "dove", "quando", "quale", "quali", "quanto", "quanti", "del", "della", "dei", "delle", "degli", "dal", "dalla",
            "nel", "nella", "nei", "nelle", "per", "con", "una", "uno", "gli", "le", "non", "sono", "era", "the", "and", "for", "with", "what", "which",
            "who", "how", "where", "when", "from", "that", "this", "are", "was", "does", "did", "dice", "detto", "parla"
        };

        public static List<string> Terms(string q)
        {
            var l = new List<string>();
            foreach (Match m in Regex.Matches(q ?? "", @"[\p{L}\p{N}]+"))
            {
                string t = m.Value;
                if (t.Length < 3 || Stop.Contains(t)) continue;
                if (t.Length > 5 && !t.All(char.IsDigit)) t = t.Substring(0, t.Length - 2);   // contratto/contratti
                if (!l.Contains(t, StringComparer.OrdinalIgnoreCase)) l.Add(t);
            }
            return l;
        }

        // I pezzi più vicini alla domanda: prodotto scalare dei vettori più un premio per le parole presenti
        public List<DocHit> Search(string q, int n)
        {
            if (files.Count == 0) Load();
            float[] qv = null;
            if (Embedder != null && storedModel == EmbedderName && VectorCount > 0)
                qv = Embedder(new[] { QueryInstruction + q })[0];
            var terms = Terms(q);
            var hits = new List<DocHit>();
            foreach (var c in files.Values.SelectMany(f => f.Chunks))
            {
                double lex = 0;
                if (terms.Count > 0)
                {
                    int hit = 0;
                    foreach (var t in terms) if (Cmp.IndexOf(c.Text, t, Loose) >= 0 || Cmp.IndexOf(c.File, t, Loose) >= 0) hit++;
                    lex = hit / (double)terms.Count;
                }
                double score;
                if (qv != null && c.Vec != null && c.Vec.Length == qv.Length)
                {
                    double dot = 0;
                    for (int j = 0; j < qv.Length; j++) dot += qv[j] * c.Vec[j];
                    if (dot < MinSemantic && lex < 0.999) continue;   // né vicino per significato, né con tutte le parole
                    score = dot + 0.15 * lex;
                }
                else score = lex;
                if (score > 0) hits.Add(new DocHit { Chunk = c, Score = score });
            }
            // al massimo 3 pezzi per file, così la risposta vede più documenti
            return hits.OrderByDescending(h => h.Score).GroupBy(h => h.Chunk.File).SelectMany(g => g.Take(3))
                       .OrderByDescending(h => h.Score).Take(Math.Max(1, n)).ToList();
        }

        public static float[] Normalize(float[] v)
        {
            double norm = 0;
            foreach (var x in v) norm += x * x;
            norm = Math.Sqrt(norm);
            if (norm > 0) for (int j = 0; j < v.Length; j++) v[j] = (float)(v[j] / norm);
            return v;
        }

        // ---- salvataggio: vettori a 8 bit con un fattore per pezzo ----

        public void Load()
        {
            files = new Dictionary<string, FileEntry>(StringComparer.OrdinalIgnoreCase);
            storedModel = "";
            if (!File.Exists(IndexPath)) return;
            try
            {
                using (var r = new BinaryReader(File.OpenRead(IndexPath), Encoding.UTF8))
                {
                    if (r.ReadInt32() != Magic) return;
                    if (!string.Equals(r.ReadString(), Folder, StringComparison.OrdinalIgnoreCase)) return;
                    storedModel = r.ReadString();
                    int nf = r.ReadInt32();
                    for (int i = 0; i < nf; i++)
                    {
                        string rel = r.ReadString();
                        var e = new FileEntry { Size = r.ReadInt64(), Mtime = r.ReadInt64() };
                        int nc = r.ReadInt32();
                        for (int k = 0; k < nc; k++)
                        {
                            var c = new DocChunk { File = rel, Start = r.ReadInt32(), Text = r.ReadString() };
                            int dim = r.ReadInt32();
                            if (dim > 0)
                            {
                                float scale = r.ReadSingle();
                                var q = r.ReadBytes(dim);
                                c.Vec = new float[dim];
                                for (int j = 0; j < dim; j++) c.Vec[j] = (sbyte)q[j] * scale;
                            }
                            e.Chunks.Add(c);
                        }
                        files[rel] = e;
                    }
                }
            }
            catch { files.Clear(); storedModel = ""; }   // indice rovinato: si rifà
        }

        void Save()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(IndexPath));
            string tmp = IndexPath + ".tmp";
            using (var w = new BinaryWriter(File.Create(tmp), Encoding.UTF8))
            {
                w.Write(Magic);
                w.Write(Folder);
                w.Write(storedModel ?? "");
                w.Write(files.Count);
                foreach (var kv in files)
                {
                    w.Write(kv.Key);
                    w.Write(kv.Value.Size);
                    w.Write(kv.Value.Mtime);
                    w.Write(kv.Value.Chunks.Count);
                    foreach (var c in kv.Value.Chunks)
                    {
                        w.Write(c.Start);
                        w.Write(c.Text);
                        if (c.Vec == null) { w.Write(0); continue; }
                        w.Write(c.Vec.Length);
                        float max = c.Vec.Max(x => Math.Abs(x));
                        float scale = max > 0 ? max / 127f : 1f;
                        w.Write(scale);
                        var q = new byte[c.Vec.Length];
                        for (int j = 0; j < q.Length; j++) q[j] = (byte)(sbyte)Math.Round(c.Vec[j] / scale);
                        w.Write(q);
                    }
                }
            }
            if (File.Exists(IndexPath)) File.Replace(tmp, IndexPath, null);
            else File.Move(tmp, IndexPath);
        }
    }
}
