// Annulla dei comandi: "cosa ha cambiato questo comando" e ↶ Annulla.
//
// Un FileSystemWatcher dice che un file è cambiato solo DOPO che è cambiato: per annullare serve
// una copia presa prima dell'Invio. Per questo ogni scheda ha un FolderGuard che, mentre si è al
// prompt, tiene una copia di riserva della cartella corrente: un thread in background la legge
// e copia i file nel deposito (UndoStore), una volta sola per contenuto (SHA-256), e il watcher
// gli dice quali file ricopiare.
// All'Invio Begin() congela l'elenco dei file; a fine comando End() confronta i percorsi toccati
// (o, se il watcher ha perso avvisi, tutta la cartella) con quell'elenco e restituisce i
// cambiamenti; UndoStore.Undo() li annulla.
// Si protegge solo la cartella corrente, entro i limiti di UndoLimits.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace CorbolPrompt
{
    enum ChangeKind { Created, Modified, Deleted, Renamed }

    class FileChange
    {
        public ChangeKind Kind;
        public string Path, OldPath;        // percorsi completi; OldPath solo per Renamed
        public bool IsDir;                  // una cartella creata o eliminata
        public bool Excluded;               // cambiamenti dentro una cartella esclusa (node_modules, .git), presi in blocco
        public string Before;               // impronta del contenuto di prima nel deposito, o null
        public long SizeBefore = -1, SizeAfter = -1;   // -1 = il file non c'è
        public DateTime TimeBefore, TimeAfter;         // ultima modifica (UTC)
        public string Why;                  // perché non si può annullare; null = si può
        public bool Undoable { get { return Why == null; } }

        public string Describe(string root)
        {
            string k = Kind == ChangeKind.Created ? "+" : Kind == ChangeKind.Modified ? "~" : Kind == ChangeKind.Deleted ? "-" : ">";
            return k + (IsDir ? "/ " : " ") + (OldPath != null ? Rel(root, OldPath) + " -> " : "") + Rel(root, Path) + (Why != null ? " !" : "");
        }

        internal static string Rel(string root, string p)
        {
            return root != null && p.StartsWith(root + "\\", StringComparison.OrdinalIgnoreCase) ? p.Substring(root.Length + 1) : p;
        }
    }

    class CommandChanges
    {
        public string Root;
        public readonly List<FileChange> Files = new List<FileChange>();
        public bool TooMany;     // troppi cambiamenti: Files è vuoto, Total dice quanti
        public bool Partial;     // all'Invio la copia della cartella non era completa
        public int Total;
        public int FileCount { get { return TooMany ? Total : Files.Count(f => !f.IsDir || f.Excluded); } }
        public bool Empty { get { return !TooMany && Files.Count == 0; } }

        // una riga per cambiamento, percorsi relativi, in ordine: per i test e per il registro
        public string Describe()
        {
            if (TooMany) return "troppi: " + Total;
            return string.Join("\n", Files.Select(f => f.Describe(Root)).OrderBy(s => s, StringComparer.OrdinalIgnoreCase));
        }
    }

    class UndoLimits
    {
        public int MaxFiles = 20000;                 // file elencati per cartella
        public long MaxBytes = 500L << 20;           // contenuto copiato per cartella
        public long MaxFileBytes = 50L << 20;        // un file più grande non si copia
        public int MaxChanges = 2000;                // oltre: "troppi cambiamenti"
        public int HoldMs = 200;                     // quanto Begin aspetta per copiare i file appena cambiati
        public string[] SkipDirs = { "node_modules", ".git" };                              // sorvegliate ma non copiate
        public string[] IgnoreDirs = { "AppData", "$RECYCLE.BIN", "System Volume Information" };   // ignorate del tutto
    }

    // Il deposito delle copie: un file per contenuto, col nome della sua impronta SHA-256
    class UndoStore
    {
        public readonly string Dir;
        // i file creati dal comando vanno nel Cestino; i test lo sostituiscono
        public Action<string> Recycle = path =>
            Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(path, Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs,
                Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);

        public static string DefaultDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CorbolPrompt", "undo"); }
        }

        public UndoStore(string dir)
        {
            Dir = Path.GetFullPath(dir).TrimEnd('\\');
            Directory.CreateDirectory(Path.Combine(Dir, "objects"));
            Directory.CreateDirectory(Path.Combine(Dir, "tmp"));
        }

        string ObjPath(string hash) { return Path.Combine(Dir, "objects", hash.Substring(0, 2), hash); }
        public bool Has(string hash) { return hash != null && File.Exists(ObjPath(hash)); }
        public bool Contains(string path) { return path.StartsWith(Dir + "\\", StringComparison.OrdinalIgnoreCase) || string.Equals(path, Dir, StringComparison.OrdinalIgnoreCase); }

        static string Hex(byte[] b)
        {
            var sb = new StringBuilder(b.Length * 2);
            foreach (var x in b) sb.Append(x.ToString("x2"));
            return sb.ToString();
        }

        static FileStream OpenRead(string file)
        {
            return new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 16, FileOptions.SequentialScan);
        }

        static void Touch(string obj) { try { File.SetLastWriteTimeUtc(obj, DateTime.UtcNow); } catch { } }

        // Copia il file nel deposito e ne restituisce l'impronta; null se è più grande di max
        public string Put(string file, long max)
        {
            using (var src = OpenRead(file))
            {
                if (src.Length > max) return null;
                string tmp = Path.Combine(Dir, "tmp", Guid.NewGuid().ToString("N"));
                try
                {
                    string hash;
                    using (var sha = SHA256.Create())
                    {
                        using (var dst = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write))
                        {
                            var buf = new byte[1 << 16];
                            int n;
                            while ((n = src.Read(buf, 0, buf.Length)) > 0) { sha.TransformBlock(buf, 0, n, null, 0); dst.Write(buf, 0, n); }
                        }
                        sha.TransformFinalBlock(new byte[0], 0, 0);
                        hash = Hex(sha.Hash);
                    }
                    string obj = ObjPath(hash);
                    if (File.Exists(obj)) Touch(obj);
                    else
                    {
                        Directory.CreateDirectory(Path.GetDirectoryName(obj));
                        try { File.Move(tmp, obj); }
                        catch (IOException) { if (!File.Exists(obj)) throw; }   // un altro thread l'ha appena messo
                    }
                    return hash;
                }
                finally { try { if (File.Exists(tmp)) File.Delete(tmp); } catch { } }
            }
        }

        // L'impronta di un file, senza copiarlo
        public static string HashOf(string file)
        {
            using (var src = OpenRead(file))
            using (var sha = SHA256.Create())
                return Hex(sha.ComputeHash(src));
        }

        // Rimette il contenuto salvato al posto di dest, con la sua data di modifica
        public void Restore(string hash, string dest, DateTime time)
        {
            string obj = ObjPath(hash);
            if (!File.Exists(obj)) throw new IOException(L.T("la copia non c'è più nel deposito", "the copy is no longer in the store"));
            Directory.CreateDirectory(Path.GetDirectoryName(dest));
            string tmp = dest + ".corbol-undo";
            File.Copy(obj, tmp, true);
            if (File.Exists(dest)) { File.SetAttributes(dest, FileAttributes.Normal); File.Delete(dest); }
            File.Move(tmp, dest);
            if (time != default(DateTime)) File.SetLastWriteTimeUtc(dest, time);
            Touch(obj);
        }

        // Il contenuto salvato, o null se non c'è più
        public byte[] Read(string hash)
        {
            string obj = hash != null ? ObjPath(hash) : null;
            if (obj == null || !File.Exists(obj)) return null;
            Touch(obj);
            return File.ReadAllBytes(obj);
        }

        // Toglie le copie più vecchie di maxAge e, se il deposito supera maxBytes, le meno usate
        public void Cleanup(long maxBytes, TimeSpan maxAge)
        {
            var now = DateTime.UtcNow;
            foreach (var f in new DirectoryInfo(Path.Combine(Dir, "tmp")).EnumerateFiles())
                if (now - f.LastWriteTimeUtc > TimeSpan.FromDays(1)) try { f.Delete(); } catch { }
            var objs = new DirectoryInfo(Path.Combine(Dir, "objects")).EnumerateFiles("*", SearchOption.AllDirectories)
                .OrderBy(f => f.LastWriteTimeUtc).ToList();
            long total = objs.Sum(f => f.Length);
            foreach (var f in objs)
            {
                if (now - f.LastWriteTimeUtc <= maxAge && total <= maxBytes) break;
                try { long n = f.Length; f.Delete(); total -= n; } catch { }
            }
        }

        public class UndoResult
        {
            public readonly List<FileChange> Conflicts = new List<FileChange>();   // cambiati di nuovo dopo il comando
            public readonly List<string> Errors = new List<string>();
            public readonly List<FileChange> Failed = new List<FileChange>();   // non annullati (errore o cartella non vuota)
            public CommandChanges Reverse;   // l'annullamento stesso, per poterlo annullare
            public bool Done;
        }

        static void Stat(string path, out long size, out DateTime time)
        {
            var fi = new FileInfo(path);
            if (fi.Exists) { size = fi.Length; time = fi.LastWriteTimeUtc; }
            else { size = -1; time = default(DateTime); }
        }

        // Il file è ancora come l'ha lasciato il comando?
        static bool Matches(string path, long size, DateTime time)
        {
            if (size < 0) return !File.Exists(path) && !Directory.Exists(path);
            var fi = new FileInfo(path);
            return fi.Exists && fi.Length == size && fi.LastWriteTimeUtc == time;
        }

        static bool Conflict(FileChange f)
        {
            if (f.IsDir) return f.Kind == ChangeKind.Deleted && File.Exists(f.Path);
            if (f.Kind == ChangeKind.Renamed) return !Matches(f.Path, f.SizeAfter, f.TimeAfter) || File.Exists(f.OldPath);
            return !Matches(f.Path, f.SizeAfter, f.TimeAfter);
        }

        // Annulla i cambiamenti scelti (which == null: tutti quelli annullabili).
        // Se qualcuno è stato ricambiato dopo il comando non fa niente e li elenca in Conflicts,
        // a meno di force. Prima di sovrascrivere o togliere un file ne salva la versione attuale
        // (fino a maxSave byte), così anche l'annullamento si può annullare (Reverse).
        public UndoResult Undo(CommandChanges c, ICollection<FileChange> which, bool force, long maxSave = 50L << 20)
        {
            var r = new UndoResult();
            var list = (which ?? c.Files).Where(f => f.Undoable).ToList();
            foreach (var f in list) if (Conflict(f)) r.Conflicts.Add(f);
            if (r.Conflicts.Count > 0 && !force) return r;
            var rev = r.Reverse = new CommandChanges { Root = c.Root };
            // prima le cartelle eliminate (dalla più esterna), poi i file, infine le cartelle create (dalla più interna)
            foreach (var f in list.Where(f => f.IsDir && f.Kind == ChangeKind.Deleted).OrderBy(f => f.Path.Length))
                Try(r, f, () =>
                {
                    if (Directory.Exists(f.Path)) return;
                    Directory.CreateDirectory(f.Path);
                    rev.Files.Add(new FileChange { Kind = ChangeKind.Created, IsDir = true, Path = f.Path });
                });
            foreach (var f in list.Where(f => !f.IsDir)) Try(r, f, () => UndoFile(f, rev, maxSave));
            foreach (var f in list.Where(f => f.IsDir && f.Kind == ChangeKind.Created).OrderByDescending(f => f.Path.Length))
                Try(r, f, () =>
                {
                    if (!Directory.Exists(f.Path)) return;
                    if (Directory.EnumerateFileSystemEntries(f.Path).Any())
                    {
                        r.Errors.Add(L.F("{0}: la cartella non è vuota, la lascio dov'è", "{0}: the folder is not empty, leaving it", f.Path));
                        r.Failed.Add(f);
                        return;
                    }
                    Directory.Delete(f.Path);
                    rev.Files.Add(new FileChange { Kind = ChangeKind.Deleted, IsDir = true, Path = f.Path });
                });
            r.Done = true;
            return r;
        }

        static void Try(UndoResult r, FileChange f, Action a)
        {
            try { a(); }
            catch (Exception e) { r.Errors.Add(f.Path + ": " + e.Message); r.Failed.Add(f); }
        }

        // Salva la versione attuale di un file prima di toccarlo; null se non c'è o è troppo grande
        string SaveCurrent(string path, long maxSave, FileChange into)
        {
            long size; DateTime time;
            Stat(path, out size, out time);
            into.SizeBefore = size;
            into.TimeBefore = time;
            if (size < 0) return null;
            string h = Put(path, maxSave);
            if (h == null) into.Why = L.T("file troppo grande per la copia", "file too large to copy");
            return h;
        }

        void UndoFile(FileChange f, CommandChanges rev, long maxSave)
        {
            var back = new FileChange();
            switch (f.Kind)
            {
                case ChangeKind.Created:
                    if (!File.Exists(f.Path)) return;
                    back.Kind = ChangeKind.Deleted;
                    back.Path = f.Path;
                    back.Before = SaveCurrent(f.Path, maxSave, back);
                    Recycle(f.Path);
                    break;
                case ChangeKind.Modified:
                case ChangeKind.Deleted:
                    back.Path = f.Path;
                    back.Before = SaveCurrent(f.Path, maxSave, back);
                    back.Kind = back.SizeBefore < 0 ? ChangeKind.Created : ChangeKind.Modified;
                    if (back.Kind == ChangeKind.Created) back.Why = null;
                    Restore(f.Before, f.Path, f.TimeBefore);
                    break;
                case ChangeKind.Renamed:
                    if (File.Exists(f.Path) && !File.Exists(f.OldPath) && Matches(f.Path, f.SizeAfter, f.TimeAfter))
                    {
                        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(f.OldPath));
                        File.Move(f.Path, f.OldPath);
                        back.Kind = ChangeKind.Renamed;
                        back.Path = f.OldPath;
                        back.OldPath = f.Path;
                        back.Before = f.Before;
                        back.SizeBefore = f.SizeAfter;
                        back.TimeBefore = f.TimeAfter;
                        break;
                    }
                    // ricambiato dopo il comando (si arriva qui solo con force): si rimette il contenuto di prima
                    // al vecchio nome e si toglie quello nuovo
                    if (f.Before == null) throw new IOException(L.T("non posso rimetterlo com'era: il contenuto di prima non è stato copiato", "cannot put it back: the old content was not copied"));
                    UndoFile(new FileChange { Kind = ChangeKind.Deleted, Path = f.OldPath, Before = f.Before, TimeBefore = f.TimeBefore, SizeBefore = f.SizeBefore }, rev, maxSave);
                    UndoFile(new FileChange { Kind = ChangeKind.Created, Path = f.Path }, rev, maxSave);
                    return;
            }
            long size; DateTime time;
            Stat(back.Path, out size, out time);
            back.SizeAfter = size;
            back.TimeAfter = time;
            if (back.Kind == ChangeKind.Created || back.Kind == ChangeKind.Renamed) back.Why = null;
            rev.Files.Add(back);
        }
    }

    // La copia di riserva della cartella corrente di una scheda, e il confronto a fine comando
    class FolderGuard : IDisposable
    {
        // Hash null = contenuto non copiato; NoCopy dice perché: 0 non ancora, 1 troppo grande,
        // 2 oltre il limite della cartella, 3 non leggibile, 4 cambiato poco prima dell'Invio
        class Entry { public long Size, Time; public string Hash; public byte NoCopy; }

        static Dictionary<string, T> NewDict<T>() { return new Dictionary<string, T>(StringComparer.OrdinalIgnoreCase); }
        static HashSet<string> NewSet() { return new HashSet<string>(StringComparer.OrdinalIgnoreCase); }

        readonly UndoStore store;
        public readonly UndoLimits Limits;
        readonly object sync = new object();       // protegge tutti i campi qui sotto
        readonly object workLock = new object();   // tenuto mentre si legge o copia un file al prompt
        readonly AutoResetEvent signal = new AutoResetEvent(false);
        Thread worker;
        volatile bool disposed;
        int busy;   // passi del lavoro in corso (Interlocked)

        FileSystemWatcher fsw;
        string root, pendingRoot;
        bool rootChangePending;
        Dictionary<string, Entry> files = NewDict<Entry>();
        HashSet<string> dirs = NewSet();
        bool complete, needScan;
        long bytesSaved;
        readonly HashSet<string> dirty = NewSet();            // cambiati al prompt, da rileggere
        readonly Queue<string> toSave = new Queue<string>();  // da copiare
        readonly Queue<string> urgent = new Queue<string>();  // da copiare per primi: appena cambiati

        // durante un comando
        volatile bool running;
        int gen;
        string snapRoot;
        Dictionary<string, Entry> snapFiles;
        HashSet<string> snapDirs;
        bool snapComplete, overflow;
        Dictionary<string, WatcherChangeTypes> touched;   // percorso → primo avviso
        Dictionary<string, string> renamedFrom;           // nome nuovo → nome vecchio
        HashSet<string> excludedTouched;

        public FolderGuard(UndoStore store, UndoLimits limits)
        {
            this.store = store;
            Limits = limits ?? new UndoLimits();
        }

        public string Root { get { lock (sync) return root; } }
        public bool Running { get { return running; } }

        // La copia è completa: elenco intero e contenuti copiati (entro i limiti)
        public bool Ready
        {
            get { lock (sync) return root != null && complete && !needScan && dirty.Count == 0 && toSave.Count == 0 && urgent.Count == 0 && Thread.VolatileRead(ref busy) == 0; }
        }

        public static string Normalize(string dir)
        {
            if (string.IsNullOrEmpty(dir)) return null;
            try { dir = Path.GetFullPath(dir); } catch { return null; }
            return dir.Length > 3 ? dir.TrimEnd('\\') : dir;
        }

        // Dove non si sorveglia: la radice di un disco, la cartella di Windows, il deposito stesso
        bool Unwatchable(string dir)
        {
            if (dir == null || !Directory.Exists(dir)) return true;
            string r = Path.GetPathRoot(dir);
            if (r == null || string.Equals(r.TrimEnd('\\'), dir.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) return true;
            string win = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            if (!string.IsNullOrEmpty(win) && (string.Equals(dir, win, StringComparison.OrdinalIgnoreCase) || dir.StartsWith(win + "\\", StringComparison.OrdinalIgnoreCase))) return true;
            return store.Contains(dir);
        }

        // Sorveglia una nuova cartella (la cartella corrente della scheda). null = smetti.
        public void Watch(string dir)
        {
            dir = Normalize(dir);
            lock (sync)
            {
                if (running) { pendingRoot = dir; rootChangePending = true; return; }   // a fine comando
                if (string.Equals(dir, root, StringComparison.OrdinalIgnoreCase) && (dir != null) == (fsw != null)) return;
                StopWatcher();
                root = null;
                files = NewDict<Entry>();
                dirs = NewSet();
                dirty.Clear(); toSave.Clear(); urgent.Clear();
                complete = false; needScan = false; bytesSaved = 0;
                gen++;
                if (Unwatchable(dir)) return;
                try
                {
                    var w = new FileSystemWatcher(dir)
                    {
                        IncludeSubdirectories = true,
                        InternalBufferSize = 64 * 1024,
                        NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite | NotifyFilters.Size
                    };
                    FileSystemEventHandler h = (s, e) => OnEvent(w, e.FullPath, e.ChangeType, null);
                    w.Created += h; w.Changed += h; w.Deleted += h;
                    w.Renamed += (s, e) => OnEvent(w, e.FullPath, WatcherChangeTypes.Renamed, e.OldFullPath);
                    w.Error += (s, e) => { lock (sync) { if (fsw != w) return; if (running) overflow = true; else needScan = true; } signal.Set(); };
                    w.EnableRaisingEvents = true;
                    fsw = w;
                }
                catch { fsw = null; return; }
                root = dir;
                needScan = true;
                if (worker == null)
                {
                    worker = new Thread(Work) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "CorbolPrompt undo" };
                    worker.Start();
                }
            }
            signal.Set();
        }

        void StopWatcher()
        {
            if (fsw == null) return;
            try { fsw.EnableRaisingEvents = false; fsw.Dispose(); } catch { }
            fsw = null;
        }

        // Per i test: come se il watcher avesse perso degli avvisi
        public void SimulateOverflow()
        {
            lock (sync) { if (running) overflow = true; else needScan = true; }
            signal.Set();
        }

        string Rel(string full)
        {
            if (root == null || store.Contains(full) || !full.StartsWith(root + "\\", StringComparison.OrdinalIgnoreCase)) return null;
            return full.Substring(root.Length + 1);
        }

        // 0 = normale, 1 = da ignorare, 2 = dentro una cartella esclusa (excl = quella cartella)
        int Classify(string rel, out string excl)
        {
            excl = null;
            var parts = rel.Split('\\');
            for (int i = 0; i < parts.Length; i++)
            {
                foreach (var d in Limits.IgnoreDirs) if (string.Equals(parts[i], d, StringComparison.OrdinalIgnoreCase)) return 1;
                foreach (var d in Limits.SkipDirs)
                    if (string.Equals(parts[i], d, StringComparison.OrdinalIgnoreCase)) { excl = string.Join("\\", parts, 0, i + 1); return 2; }
            }
            return 0;
        }

        void OnEvent(FileSystemWatcher w, string full, WatcherChangeTypes t, string oldFull)
        {
            lock (sync)
            {
                if (w != fsw) return;
                Note(full, t);
                if (oldFull != null)
                {
                    Note(oldFull, WatcherChangeTypes.Deleted);
                    string a = Rel(full), b = Rel(oldFull), ea, eb;
                    if (running && a != null && b != null && Classify(a, out ea) == 0 && Classify(b, out eb) == 0) renamedFrom[a] = b;
                }
            }
            if (!running) signal.Set();
        }

        void Note(string full, WatcherChangeTypes t)
        {
            string rel = Rel(full), excl;
            if (rel == null) return;
            int k = Classify(rel, out excl);
            if (running)
            {
                if (k == 2) excludedTouched.Add(excl);
                else if (k == 0 && !touched.ContainsKey(rel)) touched[rel] = t;
            }
            else if (k == 0) dirty.Add(rel);
        }

        // ---------- il lavoro in background, al prompt ----------

        void Work()
        {
            while (!disposed)
            {
                signal.WaitOne(1000);
                try
                {
                    while (!disposed && !running)
                    {
                        bool scan;
                        lock (sync) scan = needScan && root != null;
                        if (scan) { ScanAll(); continue; }
                        if (SyncOneDirty()) continue;
                        if (SaveOne(false)) continue;
                        break;
                    }
                }
                catch { }   // non deve mai fermarsi
            }
        }

        // Elenca file e cartelle sotto start (relativo a r), saltando le cartelle escluse, quelle ignorate
        // e i collegamenti; false se si è fermato (troppi file o keepGoing falso)
        bool Enumerate(string r, string start, int max, List<KeyValuePair<string, FileInfo>> fl, List<string> dl, Func<bool> keepGoing)
        {
            var stack = new Stack<string>();
            stack.Push(start);
            while (stack.Count > 0)
            {
                if (!keepGoing()) return false;
                string d = stack.Pop();
                string fullD = d.Length == 0 ? r : Path.Combine(r, d);
                List<FileSystemInfo> items;
                try { items = new DirectoryInfo(fullD).EnumerateFileSystemInfos().ToList(); }
                catch { continue; }
                foreach (var it in items)
                {
                    string rel = d.Length == 0 ? it.Name : d + "\\" + it.Name, excl;
                    if (Classify(rel, out excl) != 0 || store.Contains(it.FullName)) continue;
                    if (it is DirectoryInfo)
                    {
                        if ((it.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                        dl.Add(rel);
                        stack.Push(rel);
                    }
                    else
                    {
                        if (fl.Count >= max) return false;
                        fl.Add(new KeyValuePair<string, FileInfo>(rel, (FileInfo)it));
                    }
                }
            }
            return true;
        }

        void ScanAll()
        {
            string r; int g;
            lock (sync) { r = root; g = gen; needScan = false; }
            var fl = new List<KeyValuePair<string, FileInfo>>();
            var dl = new List<string>();
            Interlocked.Increment(ref busy);
            try
            {
                bool full = Enumerate(r, "", Limits.MaxFiles, fl, dl, () => !running && !disposed);
                lock (sync)
                {
                    if (root != r || gen != g || running) { if (root == r) needScan = true; return; }
                    var old = files;
                    files = NewDict<Entry>();
                    dirs = NewSet();
                    foreach (var d in dl) dirs.Add(d);
                    toSave.Clear(); urgent.Clear();
                    bytesSaved = 0;
                    foreach (var kv in fl)
                    {
                        long size = kv.Value.Length, time = kv.Value.LastWriteTimeUtc.Ticks;
                        Entry e;
                        if (old.TryGetValue(kv.Key, out e) && e.Size == size && e.Time == time && (e.Hash != null || e.NoCopy == 1 || e.NoCopy == 3))
                        {
                            files[kv.Key] = e;
                            if (e.Hash != null) bytesSaved += size;
                        }
                        else AddEntry(kv.Key, size, time, false);
                    }
                    complete = full;
                }
            }
            finally { Interlocked.Decrement(ref busy); }
        }

        // Un file nuovo o cambiato nell'elenco (dentro lock sync)
        void AddEntry(string rel, long size, long time, bool soon)
        {
            Entry e;
            if (files.TryGetValue(rel, out e) && e.Size == size && e.Time == time) return;
            if (e == null && files.Count >= Limits.MaxFiles) { complete = false; return; }
            files[rel] = e = new Entry { Size = size, Time = time };
            if (size > Limits.MaxFileBytes) e.NoCopy = 1;
            else if (bytesSaved + size > Limits.MaxBytes) e.NoCopy = 2;
            else (soon ? urgent : toSave).Enqueue(rel);
            for (int i = rel.LastIndexOf('\\'); i > 0; i = rel.LastIndexOf('\\', i - 1)) dirs.Add(rel.Substring(0, i));
        }

        void RemoveUnder(Dictionary<string, Entry> fs, HashSet<string> ds, string rel)
        {
            fs.Remove(rel);
            ds.Remove(rel);
            string p = rel + "\\";
            foreach (var k in fs.Keys.Where(k => k.StartsWith(p, StringComparison.OrdinalIgnoreCase)).ToList()) fs.Remove(k);
            ds.RemoveWhere(k => k.StartsWith(p, StringComparison.OrdinalIgnoreCase));
        }

        bool SyncOneDirty()
        {
            lock (workLock)
            {
                string r, rel; int g;
                lock (sync)
                {
                    if (running || root == null || dirty.Count == 0) return false;
                    rel = dirty.First();
                    dirty.Remove(rel);
                    r = root; g = gen;
                }
                Interlocked.Increment(ref busy);
                try { Refresh(r, rel, g); }
                finally { Interlocked.Decrement(ref busy); }
                return true;
            }
        }

        // Rilegge un percorso cambiato al prompt
        void Refresh(string r, string rel, int g)
        {
            string full = Path.Combine(r, rel);
            var fi = new FileInfo(full);
            List<KeyValuePair<string, FileInfo>> fl = null;
            List<string> dl = null;
            bool isDir = !fi.Exists && Directory.Exists(full), newDir = false;
            if (isDir)
            {
                lock (sync) newDir = !dirs.Contains(rel);
                if (newDir)
                {
                    fl = new List<KeyValuePair<string, FileInfo>>();
                    dl = new List<string>();
                    if (!Enumerate(r, rel, Limits.MaxFiles, fl, dl, () => !running && !disposed)) lock (sync) if (root == r && gen == g) needScan = true;
                }
            }
            lock (sync)
            {
                if (root != r || gen != g || running) { if (root == r) dirty.Add(rel); return; }
                if (fi.Exists) AddEntry(rel, fi.Length, fi.LastWriteTimeUtc.Ticks, true);
                else if (isDir)
                {
                    if (!newDir) return;
                    dirs.Add(rel);
                    foreach (var d in dl) dirs.Add(d);
                    foreach (var kv in fl) AddEntry(kv.Key, kv.Value.Length, kv.Value.LastWriteTimeUtc.Ticks, true);
                }
                else RemoveUnder(files, dirs, rel);
            }
        }

        // Copia un file nel deposito; onlyUrgent: solo quelli appena cambiati
        bool SaveOne(bool onlyUrgent)
        {
            lock (workLock)
            {
                string r, rel = null; int g; Entry e = null;
                lock (sync)
                {
                    if (running || root == null) return false;
                    while (rel == null && (urgent.Count > 0 || (!onlyUrgent && toSave.Count > 0)))
                    {
                        rel = urgent.Count > 0 ? urgent.Dequeue() : toSave.Dequeue();
                        if (!files.TryGetValue(rel, out e) || e.Hash != null || e.NoCopy != 0) rel = null;
                    }
                    if (rel == null) return false;
                    if (bytesSaved + e.Size > Limits.MaxBytes) { e.NoCopy = 2; return true; }
                    r = root; g = gen;
                }
                Interlocked.Increment(ref busy);
                try
                {
                    string full = Path.Combine(r, rel), hash = null;
                    byte why = 0;
                    try { hash = store.Put(full, Limits.MaxFileBytes); if (hash == null) why = 1; }
                    catch { why = 3; }
                    var fi = new FileInfo(full);   // è cambiato mentre lo copiavo?
                    bool same = fi.Exists && fi.Length == e.Size && fi.LastWriteTimeUtc.Ticks == e.Time;
                    lock (sync)
                    {
                        // il comando è partito mentre copiavo: la copia potrebbe essere già del "dopo"
                        if (root != r || gen != g || running) return true;
                        Entry cur;
                        if (!files.TryGetValue(rel, out cur) || cur != e) return true;
                        if (!same) { dirty.Add(rel); return true; }
                        if (hash != null) { e.Hash = hash; bytesSaved += e.Size; }
                        else e.NoCopy = why;
                    }
                    return true;
                }
                finally { Interlocked.Decrement(ref busy); }
            }
        }

        // Per i test: aspetta che la copia sia completa
        public bool WaitReady(int timeoutMs)
        {
            var sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < timeoutMs)
            {
                if (Ready) return true;
                signal.Set();
                Thread.Sleep(20);
            }
            return Ready;
        }

        // ---------- il comando ----------

        static readonly Entry Unknown = new Entry { Size = -2, Time = -2, NoCopy = 4 };

        readonly ManualResetEvent endDone = new ManualResetEvent(true);   // nessun EndAsync in corso

        // A fine comando, senza fermare chi chiama: End() su un altro thread, poi done(cambiamenti o null).
        // Un Begin() che arriva prima aspetta che finisca, così i comandi non si accavallano.
        public void EndAsync(Action<CommandChanges> done)
        {
            if (!running) return;
            endDone.Reset();
            ThreadPool.QueueUserWorkItem(_ =>
            {
                CommandChanges c = null;
                try { c = End(); }
                catch { }
                finally { endDone.Set(); }
                if (done != null) try { done(c); } catch { }
            });
        }

        // All'Invio: copia in fretta i file appena cambiati (al massimo HoldMs) e congela l'elenco
        public void Begin()
        {
            endDone.WaitOne(1000);
            bool got = Monitor.TryEnter(workLock, Limits.HoldMs);
            try
            {
                var sw = Stopwatch.StartNew();
                if (got)
                    while (sw.ElapsedMilliseconds < Limits.HoldMs && !running)
                        if (!SyncOneDirty() && !SaveOne(true)) break;
                lock (sync)
                {
                    if (running) return;
                    gen++;
                    snapRoot = root;
                    snapFiles = NewDict<Entry>();
                    foreach (var kv in files) snapFiles[kv.Key] = new Entry { Size = kv.Value.Size, Time = kv.Value.Time, Hash = kv.Value.Hash, NoCopy = kv.Value.NoCopy };
                    snapDirs = new HashSet<string>(dirs, StringComparer.OrdinalIgnoreCase);
                    snapComplete = complete && !needScan;
                    touched = NewDict<WatcherChangeTypes>();
                    renamedFrom = NewDict<string>();
                    excludedTouched = NewSet();
                    overflow = false;
                    // cambiati al prompt e non ancora riletti: com'erano prima del comando lo dice solo
                    // una lettura veloce, e il loro contenuto non è nella copia
                    if (root != null && dirty.Count <= 500)
                        foreach (var rel in dirty)
                        {
                            string full = Path.Combine(root, rel);
                            var fi = new FileInfo(full);
                            if (fi.Exists)
                            {
                                Entry old;
                                long size = fi.Length, time = fi.LastWriteTimeUtc.Ticks;
                                bool same = snapFiles.TryGetValue(rel, out old) && old.Size == size && old.Time == time;
                                if (!same) snapFiles[rel] = new Entry { Size = size, Time = time, NoCopy = 4 };
                            }
                            else if (Directory.Exists(full)) { if (!snapDirs.Contains(rel)) { snapDirs.Add(rel); snapComplete = false; } }
                            else RemoveUnder(snapFiles, snapDirs, rel);
                            touched[rel] = WatcherChangeTypes.Changed;
                        }
                    else if (root != null)
                    {
                        foreach (var rel in dirty) { snapFiles[rel] = Unknown; touched[rel] = WatcherChangeTypes.Changed; }
                        snapComplete = false;
                    }
                    running = true;
                }
            }
            finally { if (got) Monitor.Exit(workLock); }
        }

        // A fine comando: i cambiamenti, o null se non si sorvegliava niente
        public CommandChanges End(int settleMs = 150)
        {
            if (!running) return null;
            if (settleMs > 0) Thread.Sleep(settleMs);   // gli ultimi avvisi del watcher arrivano un po' dopo
            string r;
            Dictionary<string, WatcherChangeTypes> t;
            Dictionary<string, string> ren;
            HashSet<string> ex;
            bool ov;
            lock (sync)
            {
                r = snapRoot; t = touched; ren = renamedFrom; ex = excludedTouched; ov = overflow;
                touched = NewDict<WatcherChangeTypes>();   // quelli che arrivano durante il confronto
                renamedFrom = NewDict<string>();
                excludedTouched = NewSet();
            }
            CommandChanges c = null;
            HashSet<string> cand = null;
            string newRoot = null;
            bool changeRoot = false;
            try
            {
                if (r != null) c = Compare(r, t, ren, ex, ov, out cand);
            }
            finally
            {
                lock (sync)
                {
                    running = false;
                    if (root == r && root != null)
                    {
                        if (c == null || c.TooMany || ov || cand == null) needScan = true;
                        else foreach (var k in cand) dirty.Add(k);
                        foreach (var k in touched.Keys) dirty.Add(k);
                    }
                    snapFiles = null; snapDirs = null; touched = null; renamedFrom = null; excludedTouched = null;
                    if (rootChangePending) { rootChangePending = false; newRoot = pendingRoot; pendingRoot = null; changeRoot = true; }
                }
                if (changeRoot) Watch(newRoot);
                signal.Set();
            }
            return c;
        }

        static string Reason(byte noCopy)
        {
            switch (noCopy)
            {
                case 1: return L.T("file troppo grande per la copia", "file too large to copy");
                case 2: return L.T("cartella troppo grande per la copia", "folder too large to copy");
                case 3: return L.T("file non leggibile (in uso?)", "file not readable (in use?)");
                default: return L.T("la copia non era ancora pronta", "the copy was not ready yet");
            }
        }

        CommandChanges Compare(string r, Dictionary<string, WatcherChangeTypes> t, Dictionary<string, string> ren, HashSet<string> ex, bool ov, out HashSet<string> cand)
        {
            var c = new CommandChanges { Root = r, Partial = !snapComplete };
            cand = NewSet();
            int cap = Limits.MaxChanges * 2;
            if (ov)
            {
                // il watcher ha perso degli avvisi: si confronta tutta la cartella
                var fl = new List<KeyValuePair<string, FileInfo>>();
                var dl = new List<string>();
                if (!Enumerate(r, "", Limits.MaxFiles, fl, dl, () => true)) c.Partial = true;
                foreach (var kv in fl) cand.Add(kv.Key);
                foreach (var d in dl) cand.Add(d);
                foreach (var k in snapFiles.Keys) cand.Add(k);
                foreach (var k in snapDirs) cand.Add(k);
            }
            else
                foreach (var kv in t)
                {
                    string rel = kv.Key, full = Path.Combine(r, rel);
                    cand.Add(rel);
                    if (Directory.Exists(full))
                    {
                        if (snapDirs.Contains(rel)) continue;
                        // cartella nuova: tutto quello che c'è dentro è nuovo
                        var fl = new List<KeyValuePair<string, FileInfo>>();
                        var dl = new List<string>();
                        Enumerate(r, rel, cap, fl, dl, () => true);
                        foreach (var f in fl) cand.Add(f.Key);
                        foreach (var d in dl) cand.Add(d);
                    }
                    else if (!File.Exists(full) && snapDirs.Contains(rel))
                    {
                        // cartella sparita: tutto quello che c'era dentro
                        string p = rel + "\\";
                        foreach (var k in snapFiles.Keys) if (k.StartsWith(p, StringComparison.OrdinalIgnoreCase)) cand.Add(k);
                        foreach (var k in snapDirs) if (k.StartsWith(p, StringComparison.OrdinalIgnoreCase)) cand.Add(k);
                    }
                    if (cand.Count > cap) break;
                }
            if (cand.Count > cap) { c.TooMany = true; c.Total = Math.Max(cand.Count, t.Count); return c; }

            var created = NewDict<FileChange>();
            var deleted = NewDict<FileChange>();
            foreach (var rel in cand)
            {
                string full = Path.Combine(r, rel);
                Entry b;
                bool hadF = snapFiles.TryGetValue(rel, out b), hadD = snapDirs.Contains(rel);
                WatcherChangeTypes ev;
                bool hasEv = t.TryGetValue(rel, out ev);
                bool looksNew = snapComplete || !hasEv || ev == WatcherChangeTypes.Created || ev == WatcherChangeTypes.Renamed;
                var fi = new FileInfo(full);
                if (fi.Exists)
                {
                    long size = fi.Length;
                    var time = fi.LastWriteTimeUtc;
                    if (hadF)
                    {
                        if (b.Size == size && b.Time == time.Ticks) continue;
                        if (b.Hash != null && b.Size == size && SameContent(full, b.Hash)) continue;   // riscritto uguale
                        c.Files.Add(new FileChange
                        {
                            Kind = ChangeKind.Modified, Path = full, Before = b.Hash,
                            SizeBefore = b.Size, TimeBefore = new DateTime(Math.Max(0, b.Time), DateTimeKind.Utc), SizeAfter = size, TimeAfter = time,
                            Why = b.Hash == null ? Reason(b.NoCopy) : null
                        });
                    }
                    else if (looksNew)
                    {
                        var f = new FileChange { Kind = ChangeKind.Created, Path = full, SizeAfter = size, TimeAfter = time };
                        c.Files.Add(f);
                        created[rel] = f;
                    }
                    else c.Files.Add(new FileChange { Kind = ChangeKind.Modified, Path = full, SizeAfter = size, TimeAfter = time, Why = Reason(2) });
                }
                else if (Directory.Exists(full))
                {
                    if (!hadD && looksNew) c.Files.Add(new FileChange { Kind = ChangeKind.Created, IsDir = true, Path = full });
                }
                else if (hadF)
                {
                    var f = new FileChange
                    {
                        Kind = ChangeKind.Deleted, Path = full, Before = b.Hash,
                        SizeBefore = b.Size, TimeBefore = new DateTime(Math.Max(0, b.Time), DateTimeKind.Utc),
                        Why = b.Hash == null ? Reason(b.NoCopy) : null
                    };
                    c.Files.Add(f);
                    deleted[rel] = f;
                }
                else if (hadD) c.Files.Add(new FileChange { Kind = ChangeKind.Deleted, IsDir = true, Path = full });
                else if (!snapComplete && hasEv && ev != WatcherChangeTypes.Created && ev != WatcherChangeTypes.Renamed)
                    c.Files.Add(new FileChange { Kind = ChangeKind.Deleted, Path = full, Why = Reason(2) });
            }

            PairRenames(r, c, created, deleted, ren);

            foreach (var e in ex.OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
                c.Files.Add(new FileChange
                {
                    Kind = ChangeKind.Modified, IsDir = true, Excluded = true, Path = Path.Combine(r, e),
                    Why = L.T("cartella esclusa dall'Annulla", "folder excluded from Undo")
                });
            if (c.Files.Count > Limits.MaxChanges) { c.TooMany = true; c.Total = c.Files.Count; c.Files.Clear(); }
            else c.Files.Sort((a, b) => string.Compare(a.Path, b.Path, StringComparison.OrdinalIgnoreCase));
            return c;
        }

        static bool SameContent(string full, string hash)
        {
            try { return UndoStore.HashOf(full) == hash; } catch { return false; }
        }

        // Un file eliminato e uno creato sono lo stesso file spostato: se lo dice il watcher
        // (anche per i file dentro una cartella rinominata) o se il contenuto è identico
        static void PairRenames(string r, CommandChanges c, Dictionary<string, FileChange> created, Dictionary<string, FileChange> deleted, Dictionary<string, string> ren)
        {
            Action<string, string> pair = (newRel, oldRel) =>
            {
                FileChange cr, de;
                if (!created.TryGetValue(newRel, out cr) || !deleted.TryGetValue(oldRel, out de)) return;
                c.Files.Remove(cr);
                c.Files.Remove(de);
                created.Remove(newRel);
                deleted.Remove(oldRel);
                c.Files.Add(new FileChange
                {
                    Kind = ChangeKind.Renamed, Path = cr.Path, OldPath = de.Path, Before = de.Before,
                    SizeBefore = de.SizeBefore, TimeBefore = de.TimeBefore, SizeAfter = cr.SizeAfter, TimeAfter = cr.TimeAfter
                });
            };
            foreach (var kv in ren)
            {
                pair(kv.Key, kv.Value);
                string op = kv.Value + "\\";
                foreach (var o in deleted.Keys.Where(k => k.StartsWith(op, StringComparison.OrdinalIgnoreCase)).ToList())
                    pair(kv.Key + "\\" + o.Substring(op.Length), o);
            }
            if (created.Count == 0 || deleted.Count == 0) return;
            var bySize = deleted.Where(kv => kv.Value.Before != null).GroupBy(kv => kv.Value.SizeBefore).ToDictionary(g => g.Key, g => g.ToList());
            foreach (var cr in created.ToList())
            {
                List<KeyValuePair<string, FileChange>> same;
                if (!bySize.TryGetValue(cr.Value.SizeAfter, out same) || same.Count == 0) continue;
                string h;
                try { h = UndoStore.HashOf(cr.Value.Path); } catch { continue; }
                var m = same.FirstOrDefault(kv => kv.Value.Before == h && deleted.ContainsKey(kv.Key));
                if (m.Value == null) continue;
                same.Remove(m);
                pair(cr.Key, m.Key);
            }
        }

        public void Dispose()
        {
            disposed = true;
            lock (sync) { StopWatcher(); root = null; }
            signal.Set();
        }
    }
}
