// "Ogni output diventa una tabella": riconosce le colonne nel testo che un comando ha lasciato sullo
// schermo, senza rilanciarlo. Prova in ordine: JSON, CSV/TSV, tabelle di PowerShell e di cmd con la riga
// di trattini (o di "="), l'elenco di dir, gli elenchi "Nome : valore" (Format-List, ipconfig), le colonne
// allineate senza riga di trattini (netstat, docker ps); se niente va, una riga di testo per riga.
// Poi capisce il tipo di ogni colonna (numero, dimensione, percentuale, data) per ordinare e fare grafici.
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace CorbolPrompt
{
    enum ColKind { Text, Number, Size, Percent, Date }

    class TableData
    {
        public string Format = "lines";   // json, csv, table, dir, list, columns, lines
        public readonly List<string> Columns = new List<string>();
        public readonly List<string[]> Rows = new List<string[]>();
        public ColKind[] Kinds = new ColKind[0];
        public char[] Decimal = new char[0];   // separatore dei decimali di ogni colonna numerica
        public bool InvariantNumbers;           // numeri col punto (JSON)

        public int Count { get { return Rows.Count; } }

        // Il valore di una cella per ordinare e per i grafici: double (numeri, dimensioni in byte,
        // percentuali), DateTime, o la stringa; null se la cella è vuota o non si legge
        public object Value(int row, int col)
        {
            string s = col < Rows[row].Length ? Rows[row][col] : "";
            if (string.IsNullOrWhiteSpace(s)) return null;
            double d; DateTime t;
            switch (Kinds[col])
            {
                case ColKind.Number: return TableParse.TryNumber(s, Decimal[col], out d) ? (object)d : null;
                case ColKind.Size: return TableParse.TrySize(s, Decimal[col], out d) ? (object)d : null;
                case ColKind.Percent: return TableParse.TryPercent(s, Decimal[col], out d) ? (object)d : null;
                case ColKind.Date: return TableParse.TryDate(s, out t) ? (object)t : null;
                default: return s;
            }
        }

        // Per i test: formato, colonne e righe in una stringa
        public string Describe()
        {
            var sb = new StringBuilder(Format + ": " + string.Join(" | ", Columns));
            if (Kinds.Length > 0) sb.Append("  [" + string.Join(",", Kinds.Select(k => k.ToString().ToLowerInvariant())) + "]");
            foreach (var r in Rows) sb.Append("\n").Append(string.Join(" | ", r));
            return sb.ToString();
        }
    }

    static class TableParse
    {
        const int MaxRows = 100000;

        public static TableData Parse(string text)
        {
            text = (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n');
            var lines = text.Split('\n').Select(l => l.TrimEnd()).ToList();
            var t = Json(text) ?? Csv(lines) ?? RuleTable(lines) ?? Dir(lines) ?? List(lines) ?? Columns(lines) ?? Lines(lines);
            if (t.Rows.Count > MaxRows) t.Rows.RemoveRange(MaxRows, t.Rows.Count - MaxRows);
            Normalize(t);
            Infer(t);
            return t;
        }

        // Righe e colonne scambiate: una riga per colonna, con il suo nome nella prima cella. Le nuove colonne
        // prendono il nome dalla prima colonna, se è un testo diverso in ogni riga (la Sezione di ipconfig,
        // il Nome di un elenco); se no si chiamano 1, 2, 3...
        public static TableData Transpose(TableData t)
        {
            var r = new TableData { Format = t.Format, InvariantNumbers = t.InvariantNumbers };
            r.Columns.Add(L.T("Campo", "Field"));
            int n = t.Columns.Count;
            bool named = t.Rows.Count > 1 && n > 1 && t.Kinds.Length > 0 && t.Kinds[0] == ColKind.Text
                && t.Rows.All(x => x[0].Trim().Length > 0) && t.Rows.Select(x => x[0]).Distinct().Count() == t.Rows.Count;
            for (int i = 0; i < t.Rows.Count; i++) r.Columns.Add(named ? t.Rows[i][0] : t.Rows.Count == 1 ? L.T("Valore", "Value") : (i + 1).ToString());
            for (int c = named ? 1 : 0; c < n; c++)
            {
                var row = new string[t.Rows.Count + 1];
                row[0] = t.Columns[c];
                for (int i = 0; i < t.Rows.Count; i++) row[i + 1] = t.Rows[i][c];
                r.Rows.Add(row);
            }
            Normalize(r);
            Infer(r);
            return r;
        }

        // Una tabella già divisa in celle (le tabelle HTML di Lince): colonne messe a posto e tipi capiti come per il testo
        public static TableData FromCells(List<string> columns, List<string[]> rows, string format)
        {
            var t = new TableData { Format = format };
            t.Columns.AddRange(columns);
            t.Rows.AddRange(rows.Take(MaxRows));
            Normalize(t);
            Infer(t);
            return t;
        }

        // ogni riga con tante celle quante le colonne; nomi di colonna non vuoti e diversi tra loro
        static void Normalize(TableData t)
        {
            int n = Math.Max(t.Columns.Count, t.Rows.Count == 0 ? 0 : t.Rows.Max(r => r.Length));
            while (t.Columns.Count < n) t.Columns.Add("");
            for (int i = 0; i < t.Columns.Count; i++)
            {
                string c = t.Columns[i].Trim();
                if (c.Length == 0) c = L.F("Colonna {0}", "Column {0}", i + 1);
                string u = c;
                for (int k = 2; t.Columns.Take(i).Contains(u); k++) u = c + " " + k;
                t.Columns[i] = u;
            }
            for (int i = 0; i < t.Rows.Count; i++)
                if (t.Rows[i].Length != n)
                {
                    var r = new string[n];
                    for (int j = 0; j < n; j++) r[j] = j < t.Rows[i].Length ? t.Rows[i][j] ?? "" : "";
                    t.Rows[i] = r;
                }
        }

        // ---------- JSON ----------

        static TableData Json(string text)
        {
            string s = text.Trim();
            if (s.Length < 2 || !((s[0] == '[' && s[s.Length - 1] == ']') || (s[0] == '{' && s[s.Length - 1] == '}'))) return null;
            object o;
            var ser = new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 200 };
            try { o = ser.DeserializeObject(s); }
            catch { return null; }
            var t = new TableData { Format = "json", InvariantNumbers = true };
            var list = o as object[];
            var dict = o as IDictionary<string, object>;
            if (dict != null)
            {
                // { "a": {...}, "b": {...} }: una riga per chiave; altrimenti un oggetto solo
                if (dict.Count > 1 && dict.Values.All(v => v is IDictionary<string, object>))
                {
                    var rows = dict.Select(kv => (IDictionary<string, object>)kv.Value).ToList();
                    t.Columns.Add(L.T("Chiave", "Key"));
                    AddObjects(t, ser, rows, dict.Keys.ToList());
                    return t;
                }
                list = new object[] { dict };
            }
            if (list == null || list.Length == 0) return null;
            if (list.All(v => v is IDictionary<string, object>))
                AddObjects(t, ser, list.Cast<IDictionary<string, object>>().ToList(), null);
            else
            {
                t.Columns.Add(L.T("Valore", "Value"));
                foreach (var v in list) t.Rows.Add(new[] { JsonText(ser, v) });
            }
            return t;
        }

        static void AddObjects(TableData t, JavaScriptSerializer ser, List<IDictionary<string, object>> rows, List<string> keys)
        {
            int first = t.Columns.Count;
            var cols = new List<string>();
            foreach (var r in rows) foreach (var k in r.Keys) if (!cols.Contains(k)) cols.Add(k);
            t.Columns.AddRange(cols);
            for (int i = 0; i < rows.Count; i++)
            {
                var cells = new string[first + cols.Count];
                if (keys != null) cells[0] = keys[i];
                for (int j = 0; j < cols.Count; j++)
                {
                    object v;
                    cells[first + j] = rows[i].TryGetValue(cols[j], out v) ? JsonText(ser, v) : "";
                }
                t.Rows.Add(cells);
            }
        }

        static string JsonText(JavaScriptSerializer ser, object v)
        {
            if (v == null) return "";
            if (v is string) return (string)v;
            if (v is bool) return (bool)v ? "true" : "false";
            if (v is IDictionary || v is object[] || v is ArrayList) return ser.Serialize(v);
            var f = v as IFormattable;
            return f != null ? f.ToString(null, CultureInfo.InvariantCulture) : v.ToString();
        }

        // ---------- CSV / TSV ----------

        static TableData Csv(List<string> all)
        {
            var lines = all.Where(l => l.Trim().Length > 0).ToList();
            if (lines.Count > 0 && lines[0].StartsWith("#TYPE ")) lines.RemoveAt(0);   // ConvertTo-Csv di Windows PowerShell
            if (lines.Count < 2) return null;
            foreach (char d in new[] { '\t', ',', ';', '|' })
            {
                var split = lines.Select(l => SplitCsv(l, d)).ToList();
                int n = split[0].Count;
                if (n < 2) continue;
                int same = split.Count(r => r.Count == n);
                if (same < lines.Count * 0.9) continue;
                // virgole e punti e virgola anche nei testi normali: senza virgolette serve più prova
                bool quoted = lines[0].TrimStart().StartsWith("\"");
                if (!quoted && d != '\t' && (same < lines.Count || lines[0].Contains("  "))) continue;
                var t = new TableData { Format = "csv" };
                t.Columns.AddRange(split[0].Select(c => c.Trim()));
                foreach (var r in split.Skip(1)) t.Rows.Add(r.ToArray());
                return t;
            }
            return null;
        }

        public static List<string> SplitCsv(string line, char d)
        {
            var res = new List<string>();
            var sb = new StringBuilder();
            bool q = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (q)
                {
                    if (c == '"') { if (i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; } else q = false; }
                    else sb.Append(c);
                }
                else if (c == '"' && sb.ToString().Trim().Length == 0) { sb.Clear(); q = true; }
                else if (c == d) { res.Add(sb.ToString()); sb.Clear(); }
                else sb.Append(c);
            }
            res.Add(sb.ToString());
            return res;
        }

        // ---------- colonne: pezzi di testo assegnati alle colonne ----------

        // tratti di caratteri non spazio: [inizio, fine)
        static List<int[]> Runs(string l)
        {
            var r = new List<int[]>();
            for (int i = 0; i < l.Length; )
            {
                if (l[i] == ' ') { i++; continue; }
                int s = i;
                while (i < l.Length && l[i] != ' ') i++;
                r.Add(new[] { s, i });
            }
            return r;
        }

        // Divide una riga nelle colonne date (tratti [inizio, fine)): ogni parola va alla colonna con cui
        // si sovrappone di più o, se non tocca nessuna colonna, alla più vicina; mai a una colonna prima
        // di quella della parola precedente. Le parole di una colonna restano con i loro spazi.
        static string[] SplitByColumns(string line, List<int[]> cols)
        {
            var cells = new string[cols.Count];
            int[] from = new int[cols.Count], to = new int[cols.Count];
            for (int i = 0; i < cols.Count; i++) from[i] = -1;
            int prev = 0;
            foreach (var w in Runs(line))
            {
                int best = -1, bestOv = 0, near = -1, nearD = int.MaxValue;
                for (int c = 0; c < cols.Count; c++)
                {
                    int ov = Math.Min(w[1], cols[c][1]) - Math.Max(w[0], cols[c][0]);
                    if (ov > bestOv) { bestOv = ov; best = c; }
                    int dist = w[0] >= cols[c][1] ? w[0] - cols[c][1] : w[1] <= cols[c][0] ? cols[c][0] - w[1] : 0;
                    if (dist < nearD) { nearD = dist; near = c; }
                }
                int col = Math.Max(prev, best >= 0 ? best : near);
                if (from[col] < 0) from[col] = w[0];
                to[col] = w[1];
                prev = col;
            }
            // gli spazi di allineamento dentro una cella ("18/11/2026    17:05") diventano uno
            for (int i = 0; i < cols.Count; i++) cells[i] = from[i] < 0 ? "" : MultiSpace.Replace(line.Substring(from[i], to[i] - from[i]), " ");
            return cells;
        }

        static readonly Regex MultiSpace = new Regex(@" {2,}");

        static bool IsRule(string l)
        {
            string s = l.Trim();
            if (s.Length < 2) return false;
            foreach (char c in s) if (c != '-' && c != '=' && c != ' ') return false;
            return s.Count(c => c != ' ') >= 2;
        }

        // ---------- tabelle con la riga di trattini (PowerShell, tasklist) ----------

        static readonly Regex ContextLine = new Regex(@"^\s+([^\s:][^:]{0,40}):\s+(\S.*)$");

        static TableData RuleTable(List<string> lines)
        {
            var segs = new List<Tuple<string, List<int[]>, List<string>, string[]>>();   // intestazione, colonne, righe, contesto
            for (int i = 1; i < lines.Count; i++)
            {
                if (!IsRule(lines[i]) || lines[i - 1].Trim().Length == 0 || IsRule(lines[i - 1])) continue;
                var cols = Runs(lines[i]);
                var rows = new List<string>();
                int j = i + 1;
                for (; j < lines.Count && lines[j].Trim().Length > 0; j++)
                {
                    if (j + 1 < lines.Count && IsRule(lines[j + 1])) break;   // comincia un'altra tabella
                    rows.Add(lines[j]);
                }
                // "    Directory: C:\..." poco sopra l'intestazione
                string[] ctx = null;
                for (int k = i - 2, seen = 0; k >= 0 && seen < 4; k--, seen++)
                {
                    if (lines[k].Trim().Length == 0) continue;
                    var m = ContextLine.Match(lines[k]);
                    if (m.Success) ctx = new[] { m.Groups[1].Value.Trim(), m.Groups[2].Value.Trim() };
                    break;
                }
                segs.Add(Tuple.Create(lines[i - 1], cols, rows, ctx));
                i = j - 1;
            }
            if (segs.Count == 0) return null;
            // le tabelle con la stessa intestazione (Get-ChildItem -Recurse) si uniscono; si tiene il gruppo più grande
            var group = segs.GroupBy(s => Regex.Replace(s.Item1.Trim(), @"\s+", " ")).OrderByDescending(g => g.Sum(s => s.Item3.Count)).First().ToList();
            var first = group[0];
            var t = new TableData { Format = "table" };
            bool addCtx = group.Count > 1 && group.All(s => s.Item4 != null);
            if (addCtx) t.Columns.Add(group[0].Item4[0]);
            t.Columns.AddRange(SplitByColumns(first.Item1, first.Item2).Select(c => c.Trim()));
            foreach (var s in group)
                foreach (var r in s.Item3)
                {
                    var cells = SplitByColumns(r, s.Item2);
                    t.Rows.Add(addCtx ? new[] { s.Item4[1] }.Concat(cells).ToArray() : cells);
                }
            return t;
        }

        // ---------- dir di cmd ----------

        static readonly Regex DirLine = new Regex(@"^(\d{1,4}[/.\-]\d{1,2}[/.\-]\d{2,4})\s+(\d{1,2}[:.]\d{2}(?:\s?[AaPp]\.?[Mm]\.?)?)\s+(<[A-Z]+>|[\d.,\u00A0\u202F' ]*\d)\s+(.+)$");
        static readonly Regex DirHeader = new Regex(@"^\s+\S.*?\s([A-Za-z]:\\.*|\\\\.*)$");

        static TableData Dir(List<string> lines)
        {
            int hits = lines.Count(l => DirLine.IsMatch(l));
            if (hits < 2) return null;
            var t = new TableData { Format = "dir" };
            string folder = null;
            int folders = lines.Count(l => !DirLine.IsMatch(l) && DirHeader.IsMatch(l) && !l.Contains(" : "));
            var rows = new List<string[]>();
            foreach (var l in lines)
            {
                var m = DirLine.Match(l);
                if (!m.Success)
                {
                    var h = DirHeader.Match(l);
                    if (h.Success && !l.Contains(" : ")) folder = h.Groups[1].Value.Trim();
                    continue;
                }
                string name = m.Groups[4].Value, size = m.Groups[3].Value.Trim();
                if (name == "." || name == "..") continue;
                bool isDir = size.StartsWith("<");
                // <JUNCTION> e <SYMLINKD> scrivono anche la destinazione: "nome [destinazione]"
                var r = new List<string> { m.Groups[1].Value + " " + m.Groups[2].Value, isDir ? "" : size, name, isDir ? size.Trim('<', '>').ToLowerInvariant() == "dir" ? L.T("cartella", "folder") : size : L.T("file", "file") };
                if (folders > 1) r.Add(folder ?? "");
                rows.Add(r.ToArray());
            }
            t.Columns.AddRange(new[] { L.T("Data", "Date"), L.T("Dimensione", "Size"), L.T("Nome", "Name"), L.T("Tipo", "Type") });
            if (folders > 1) t.Columns.Add(L.T("Cartella", "Folder"));
            t.Rows.AddRange(rows);
            return t;
        }

        // ---------- elenchi "Nome : valore" ----------

        // chiave (anche "Indirizzo IPv4. . . . . :" di ipconfig), poi ":" e il valore; non "C:\" né "10:30"
        static readonly Regex KeyLine = new Regex(@"^(\s*)([^\s:\\/][^:\\/]{0,60}?)[\s.]*:(?:\s+(.*))?$");

        static bool IsKey(string l, out int indent, out string key, out string val)
        {
            indent = 0; key = val = null;
            var m = KeyLine.Match(l);
            if (!m.Success) return false;
            key = m.Groups[2].Value.Trim().TrimEnd('.', ' ');
            if (key.Length == 0 || !key.Any(char.IsLetter)) return false;
            indent = m.Groups[1].Value.Length;
            val = m.Groups[3].Success ? m.Groups[3].Value.Trim() : "";
            return true;
        }

        static TableData List(List<string> lines)
        {
            var body = lines.Where(l => l.Trim().Length > 0).ToList();
            if (body.Count < 2) return null;
            int keyLines = 0, valued = 0; int ind; string k, v;
            var keys = new HashSet<string>();
            var colon = new Dictionary<int, int>();   // colonna dei ":" → quante righe
            foreach (var l in body)
                if (IsKey(l, out ind, out k, out v))
                {
                    keyLines++;
                    if (v.Length == 0) continue;
                    valued++;
                    keys.Add(k);
                    int p = l.IndexOf(':');
                    colon[p] = (colon.ContainsKey(p) ? colon[p] : 0) + 1;
                }
            // gli elenchi veri hanno i ":" allineati (Format-List, ipconfig); i due punti dentro un testo no
            if (keys.Count < 2 || keyLines < body.Count * 0.6 || colon.Values.Max() < Math.Max(2, valued * 0.5)) return null;

            var t = new TableData { Format = "list" };
            var cols = new List<string>();
            var records = new List<Dictionary<string, string>>();
            Dictionary<string, string> cur = null;
            string lastKey = null, section = null;
            bool blank = false, sections = false, dotted = false;
            string sectionCol = L.T("Sezione", "Section");
            foreach (var raw in lines)
            {
                if (raw.Trim().Length == 0) { blank = true; continue; }
                if (IsKey(raw, out ind, out k, out v))
                {
                    if (v.Length == 0 && ind == 0)
                    {
                        // "Scheda Ethernet Ethernet:" di ipconfig: comincia una sezione
                        section = k; sections = true; cur = null; blank = false; lastKey = null;
                        continue;
                    }
                    if (cur == null || cur.ContainsKey(k) || (blank && !sections))
                    {
                        cur = new Dictionary<string, string>();
                        if (section != null) cur[sectionCol] = section;
                        records.Add(cur);
                    }
                    cur[k] = v;
                    if (!cols.Contains(k)) cols.Add(k);
                    lastKey = k;
                    dotted = raw.Contains(". :") || raw.Contains(". .");
                    blank = false;
                }
                else if (cur != null && lastKey != null && raw.Length - raw.TrimStart().Length > 0)
                {
                    // riga che continua il valore precedente: in ipconfig (puntini) un altro valore, come un
                    // secondo server DNS; in Format-List il seguito di un testo lungo andato a capo
                    cur[lastKey] = cur[lastKey] + (cur[lastKey].Length > 0 ? (dotted ? ", " : " ") : "") + raw.Trim();
                    blank = false;
                }
                else blank = false;
            }
            if (records.Count == 0) return null;
            if (sections) t.Columns.Add(sectionCol);
            t.Columns.AddRange(cols);
            foreach (var r in records)
                t.Rows.Add(t.Columns.Select(c => { string x; return r.TryGetValue(c, out x) ? x : ""; }).ToArray());
            return t;
        }

        // ---------- colonne allineate senza riga di trattini (netstat, docker ps) ----------

        static readonly Regex NumberToken = new Regex(@"^[-+]?[\d.,:/%]+[A-Za-z]{0,2}$");

        static TableData Columns(List<string> lines)
        {
            TableData best = null;
            int bestCells = 0;
            for (int i = 0; i < lines.Count; )
            {
                if (lines[i].Trim().Length == 0) { i++; continue; }
                int s = i;
                while (i < lines.Count && lines[i].Trim().Length > 0) i++;
                var t = AlignedBlock(lines.GetRange(s, i - s));
                int cells = t == null ? 0 : t.Rows.Sum(r => r.Length);   // senza intestazione Columns è ancora vuota
                if (cells > bestCells) { best = t; bestCells = cells; }
            }
            return best;
        }

        static TableData AlignedBlock(List<string> block)
        {
            if (block.Count < 3) return null;
            string head = block[0];
            var headTokens = head.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            // un'intestazione ha solo nomi: niente numeri, niente punteggiatura da frase
            bool hasHeader = headTokens.Length >= 2 && headTokens.All(w => !NumberToken.IsMatch(w) && w.IndexOfAny(",;:()[]{}\"'*".ToCharArray()) < 0);
            var data = hasHeader ? block.Skip(1).ToList() : block;
            int width = block.Max(l => l.Length);
            var used = new bool[width];
            foreach (var l in data) for (int x = 0; x < l.Length; x++) if (l[x] != ' ') used[x] = true;
            // uno stacco tra colonne conta solo dove arriva la maggior parte delle righe (se no la coda di una
            // riga lunga si spezzerebbe a ogni spazio) e se è largo almeno due spazi in qualche riga
            int need = Math.Max(2, (int)Math.Ceiling(data.Count * 0.6));
            for (int x = 0; x < width; )
            {
                if (used[x]) { x++; continue; }
                int a = x;
                while (x < width && !used[x]) x++;
                bool reach = data.Count(l => l.Length > x) >= need;
                bool wide = x - a >= 2 || data.Any(l => (a > 0 && a - 1 < l.Length && l[a - 1] == ' ') || (x < l.Length && l[x] == ' ' && x + 1 < l.Length && l[x + 1] == ' '));
                if (a > 0 && (!reach || !wide)) for (int k = a; k < x; k++) used[k] = true;
            }
            var spans = new List<int[]>();
            for (int x = 0; x < width; )
            {
                if (!used[x]) { x++; continue; }
                int a = x;
                while (x < width && used[x]) x++;
                spans.Add(new[] { a, x });
            }
            if (spans.Count < 2) return null;
            if (hasHeader)
            {
                // gruppi di parole dell'intestazione separati da almeno due spazi ("Local Address", "CONTAINER ID")
                var groups = new List<int[]>();
                foreach (var w in Runs(head))
                    if (groups.Count > 0 && w[0] - groups[groups.Count - 1][1] < 2) groups[groups.Count - 1][1] = w[1];
                    else groups.Add(new[] { w[0], w[1] });
                // le colonne di dati che nessun gruppo tocca, o che toccano lo stesso gruppo della precedente,
                // sono pezzi della colonna prima ("Up 2 hours")
                var merged = new List<int[]>();
                int lastGroup = -1;
                foreach (var sp in spans)
                {
                    int g = -1;
                    for (int k = 0; k < groups.Count; k++)
                        if (Math.Min(sp[1], groups[k][1]) > Math.Max(sp[0], groups[k][0])) { g = k; break; }
                    if (merged.Count > 0 && (g < 0 || g == lastGroup)) merged[merged.Count - 1][1] = sp[1];
                    else { merged.Add(new[] { sp[0], sp[1] }); if (g >= 0) lastGroup = g; }
                }
                // un gruppo dell'intestazione che cade tra due colonne di dati (titolo allineato a destra) va alla vicina
                spans = merged;
                if (spans.Count < 2 || groups.Count < 2) return null;
            }
            var t = new TableData { Format = "columns" };
            var rows = data.Select(l => SplitByColumns(l, spans)).ToList();
            if (rows.Count(r => r.Count(c => c.Length > 0) >= 2) < rows.Count * (hasHeader ? 0.6 : 0.8)) return null;
            if (hasHeader) t.Columns.AddRange(SplitByColumns(head, spans).Select(c => c.Trim()));
            t.Rows.AddRange(rows);
            return t;
        }

        // ---------- una riga per riga ----------

        static TableData Lines(List<string> lines)
        {
            var t = new TableData { Format = "lines" };
            t.Columns.Add(L.T("Testo", "Text"));
            foreach (var l in lines) if (l.Trim().Length > 0) t.Rows.Add(new[] { l });
            return t;
        }

        // ---------- tipi delle colonne ----------

        static void Infer(TableData t)
        {
            int n = t.Columns.Count;
            t.Kinds = new ColKind[n];
            t.Decimal = new char[n];
            char local = CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator == "," ? ',' : '.';
            for (int c = 0; c < n; c++)
            {
                var cells = t.Rows.Select(r => r[c]).Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim()).ToList();
                t.Decimal[c] = t.InvariantNumbers ? '.' : local;
                if (cells.Count == 0) continue;
                if (!t.InvariantNumbers)
                {
                    // il separatore dei decimali che legge più celle; a pari merito quello di Windows
                    double d;
                    int comma = cells.Count(s => TryNumber(StripUnit(s), ',', out d)), dot = cells.Count(s => TryNumber(StripUnit(s), '.', out d));
                    t.Decimal[c] = comma > dot ? ',' : dot > comma ? '.' : local;
                }
                char dec = t.Decimal[c];
                double v; DateTime dt;
                int need = Math.Max(1, (int)Math.Ceiling(cells.Count * 0.9));
                if (cells.Count(s => TryNumber(s, dec, out v)) >= need) t.Kinds[c] = ColKind.Number;
                else if (cells.Count(s => TrySize(s, dec, out v)) >= need) t.Kinds[c] = ColKind.Size;
                else if (cells.Count(s => TryPercent(s, dec, out v)) >= need) t.Kinds[c] = ColKind.Percent;
                else if (cells.Count(s => TryDate(s, out dt)) >= need) t.Kinds[c] = ColKind.Date;
            }
        }

        static string StripUnit(string s)
        {
            var m = SizeRx.Match(s);
            if (m.Success) return m.Groups[1].Value;
            return s.TrimEnd('%', ' ');
        }

        // Numero con il separatore dei decimali dec e, facoltativo, quello delle migliaia (l'altro, o spazi)
        // a gruppi di tre: "1.234,5" con ',', "1,234.5" con '.', "-87,25", "15000"
        public static bool TryNumber(string s, char dec, out double value)
        {
            value = 0;
            s = s.Trim();
            if (s.Length == 0 || s.Length > 40) return false;
            char group = dec == ',' ? '.' : ',';
            int i = 0;
            bool neg = false;
            if (s[0] == '-' || s[0] == '+' || s[0] == '−') { neg = s[0] != '+'; i = 1; }
            var digits = new StringBuilder();
            int groupLen = -1, intDigits = 0;
            for (; i < s.Length; i++)
            {
                char c = s[i];
                if (c >= '0' && c <= '9') { digits.Append(c); intDigits++; if (groupLen >= 0) groupLen++; }
                else if (c == group || c == '\u00A0' || c == '\u202F' || c == '\'')
                {
                    if (intDigits == 0 || (groupLen >= 0 && groupLen != 3) || (groupLen < 0 && intDigits > 3)) return false;
                    groupLen = 0;
                }
                else break;
            }
            if (intDigits == 0 || (groupLen >= 0 && groupLen != 3)) return false;
            if (i < s.Length)
            {
                if (s[i] != dec || i + 1 >= s.Length) return false;
                digits.Append('.');
                for (i++; i < s.Length; i++)
                {
                    if (s[i] < '0' || s[i] > '9') return false;
                    digits.Append(s[i]);
                }
            }
            if (!double.TryParse(digits.ToString(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value)) return false;
            if (neg) value = -value;
            return true;
        }

        static readonly Regex SizeRx = new Regex(@"^([-+]?[\d.,\u00A0' ]*\d)\s*(B|bytes?|byte|K|KB|KiB|M|MB|MiB|G|GB|GiB|T|TB|TiB)$", RegexOptions.IgnoreCase);

        // "12 KB", "1,5 GB", "6.384 K" (tasklist), "2048 byte": in byte, potenze di 1024
        public static bool TrySize(string s, char dec, out double bytes)
        {
            bytes = 0;
            var m = SizeRx.Match(s.Trim());
            if (!m.Success || !TryNumber(m.Groups[1].Value.Trim(), dec, out bytes)) return false;
            string u = m.Groups[2].Value.ToUpperInvariant();
            int p = u.StartsWith("K") ? 1 : u.StartsWith("M") ? 2 : u.StartsWith("G") ? 3 : u.StartsWith("T") ? 4 : 0;
            bytes *= Math.Pow(1024, p);
            return true;
        }

        public static bool TryPercent(string s, char dec, out double value)
        {
            value = 0;
            s = s.Trim();
            return s.EndsWith("%") && TryNumber(s.Substring(0, s.Length - 1).Trim(), dec, out value);
        }

        static readonly Regex DateLike = new Regex(@"^\d{1,4}[/.\-]\d{1,2}[/.\-]\d{1,4}|^\d{4}-\d{2}-\d{2}T|^[A-Za-z]{3,9},? \d{1,2}|^\d{1,2} [A-Za-z]{3,9}");

        public static bool TryDate(string s, out DateTime value)
        {
            value = default(DateTime);
            s = Regex.Replace(s.Trim(), @"\s+", " ");
            if (!DateLike.IsMatch(s)) return false;
            return DateTime.TryParse(s, CultureInfo.CurrentCulture, DateTimeStyles.AllowWhiteSpaces, out value)
                || DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out value);
        }
    }
}
