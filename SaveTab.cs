// "Salva la conversazione": una scheda diventa una pagina web o un file Markdown, con la formattazione.
// - ClaudeLog: le conversazioni di Claude Code aperte nella scheda, lette dai file che Claude Code tiene sul PC
//   (sullo schermo le tabelle sono caratteri disegnati e tagliati alla larghezza; lì c'è la risposta originale);
// - MdHtml: il Markdown delle risposte in HTML (tabelle, elenchi, codice, titoli, citazioni);
// - ScreenHtml: lo schermo con i suoi colori;
// - TabDoc: mette insieme i pezzi e scrive il documento.
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace CorbolPrompt
{
    class SavedMessage
    {
        public bool User;
        public string Text;
        public DateTime When = DateTime.MinValue;   // ora locale; MinValue = non si sa
    }

    class SavedChat
    {
        public string Title = "", Who = "";         // Who: chi risponde ("Claude Code", "Assistente")
        public List<SavedMessage> Messages = new List<SavedMessage>();
    }

    // ---------- conversazioni di Claude Code ----------

    static class ClaudeLog
    {
        static readonly Regex ResumeRx = new Regex(@"--resume[ =]+([0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12})", RegexOptions.IgnoreCase);

        // Le cartelle di configurazione (una per account): .claude, .claude-*, e CLAUDE_CONFIG_DIR se c'è
        public static List<string> ConfigDirs()
        {
            var dirs = new List<string>();
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), env = Environment.GetEnvironmentVariable("CLAUDE_CONFIG_DIR");
            if (!string.IsNullOrEmpty(env)) dirs.Add(env);
            dirs.Add(Path.Combine(home, ".claude"));
            try { dirs.AddRange(Directory.GetDirectories(home, ".claude-*")); } catch { }
            return dirs.Where(Directory.Exists).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        // Le conversazioni nominate sullo schermo: uscendo, Claude Code scrive "claude --resume <id>"
        public static List<string> IdsIn(string screen)
        {
            return ResumeRx.Matches(screen ?? "").Cast<Match>().Select(m => m.Groups[1].Value.ToLowerInvariant()).Distinct().ToList();
        }

        // La conversazione aperta adesso in uno di questi processi (dal più vicino alla shell), o null.
        // Claude Code scrive sessions\<numero del processo>.json; started dice quando è partito il processo:
        // un file rimasto lì con un numero riusato da un altro programma non vale.
        public static string RunningId(IEnumerable<string> configDirs, IEnumerable<int> pids, Func<int, DateTime> started)
        {
            var dirs = configDirs.ToList();
            foreach (int pid in pids)
                foreach (var d in dirs)
                    try
                    {
                        string f = Path.Combine(d, "sessions", pid + ".json");
                        if (!File.Exists(f)) continue;
                        var o = new JavaScriptSerializer().DeserializeObject(ReadShared(f)) as Dictionary<string, object>;
                        string id = Str(o, "sessionId");
                        object at;
                        if (id == null || !o.TryGetValue("startedAt", out at)) continue;
                        var when = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddMilliseconds(Convert.ToDouble(at, CultureInfo.InvariantCulture));
                        if (when < started(pid).ToUniversalTime().AddSeconds(-3)) continue;
                        return id.ToLowerInvariant();
                    }
                    catch { }
            return null;
        }

        // Il file di una conversazione: projects\<cartella di lavoro>\<id>.jsonl, o null
        public static string FileOf(IEnumerable<string> configDirs, string id)
        {
            Guid g;
            if (!Guid.TryParse(id, out g)) return null;
            string best = null;
            foreach (var d in configDirs)
                try
                {
                    foreach (var p in Directory.GetDirectories(Path.Combine(d, "projects")))
                    {
                        string f = Path.Combine(p, id + ".jsonl");
                        if (File.Exists(f) && (best == null || File.GetLastWriteTimeUtc(f) > File.GetLastWriteTimeUtc(best))) best = f;
                    }
                }
                catch { }
            return best;
        }

        // Claude Code può avere il file aperto: si legge senza bloccarlo
        static StreamReader OpenShared(string file)
        {
            return new StreamReader(new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete), Encoding.UTF8);
        }

        static string ReadShared(string file) { using (var r = OpenShared(file)) return r.ReadToEnd(); }

        public static SavedChat Load(string file)
        {
            using (var r = OpenShared(file)) return Parse(r);
        }

        // Solo quello che si sono detti l'utente e Claude: niente ragionamenti, strumenti, messaggi automatici o sottoagenti
        public static SavedChat Parse(TextReader reader)
        {
            var chat = new SavedChat { Who = "Claude Code" };
            var js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 1000 };
            var seen = new HashSet<string>();
            bool named = false;
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                // le righe sono tante e a volte enormi (risultati degli strumenti): si leggono solo quelle che servono
                bool user = line.Contains("\"type\":\"user\""), said = line.Contains("\"type\":\"assistant\"") && line.Contains("\"type\":\"text\""),
                     queued = line.Contains("\"type\":\"queued_command\""), title = line.Contains("\"type\":\"ai-title\"") || line.Contains("\"type\":\"custom-title\"");
                if (!(user || said || queued || title) || line.Contains("\"type\":\"tool_result\"")) continue;
                Dictionary<string, object> o;
                try { o = js.DeserializeObject(line) as Dictionary<string, object>; } catch { continue; }   // l'ultima riga può essere a metà
                if (o == null || True(o, "isSidechain") || True(o, "isMeta") || True(o, "isCompactSummary")) continue;
                string type = Str(o, "type");
                if (type == "ai-title") { if (!named) chat.Title = Str(o, "aiTitle") ?? chat.Title; continue; }
                if (type == "custom-title") { string t = Str(o, "customTitle"); if (!string.IsNullOrEmpty(t)) { chat.Title = t; named = true; } continue; }

                string text = null;
                bool isUser = type != "assistant";
                if (type == "user")
                {
                    if (!Human(o)) continue;
                    text = CleanUser(TextOf(Get(Get(o, "message"), "content")));
                }
                else if (type == "attachment")
                {
                    // scritto mentre Claude lavorava
                    var a = Get(o, "attachment") as Dictionary<string, object>;
                    if (a == null || Str(a, "type") != "queued_command" || Str(a, "commandMode") != "prompt" || True(a, "isMeta") || !Human(a)) continue;
                    text = CleanUser(TextOf(Get(a, "prompt")));
                }
                else if (type == "assistant") text = TextOf(Get(Get(o, "message"), "content"));
                if (string.IsNullOrWhiteSpace(text)) continue;
                string uuid = Str(o, "uuid");
                if (uuid != null && !seen.Add(uuid)) continue;

                DateTime when;
                if (!DateTime.TryParse(Str(o, "timestamp"), CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out when)) when = DateTime.MinValue;
                else when = when.ToLocalTime();
                text = text.Replace("\r\n", "\n").Trim('\n', ' ');
                var last = chat.Messages.Count > 0 ? chat.Messages[chat.Messages.Count - 1] : null;
                // le frasi tra uno strumento e l'altro fanno parte della stessa risposta
                if (last != null && !isUser && !last.User) last.Text += "\n\n" + text;
                else chat.Messages.Add(new SavedMessage { User = isUser, Text = text, When = when });
            }
            return chat;
        }

        static bool Human(Dictionary<string, object> o)
        {
            string kind = Str(Get(o, "origin") as Dictionary<string, object>, "kind");
            return kind == null || kind == "human";
        }

        // I comandi con la barra sono salvati con dei tag; il resto dei messaggi automatici non interessa
        static string CleanUser(string s)
        {
            if (s == null) return null;
            string t = s.TrimStart();
            var name = Regex.Match(t, @"<command-name>\s*(.*?)\s*</command-name>", RegexOptions.Singleline);
            if (name.Success && t.StartsWith("<command-"))
            {
                var args = Regex.Match(t, @"<command-args>\s*(.*?)\s*</command-args>", RegexOptions.Singleline);
                return (name.Groups[1].Value + " " + (args.Success ? args.Groups[1].Value : "")).Trim();
            }
            if (Regex.IsMatch(t, @"^<(local-command-|task-notification|system-reminder|agent-message)") || t.StartsWith("[Request interrupted")) return null;
            return s;
        }

        static string TextOf(object content)
        {
            var s = content as string;
            if (s != null) return s;
            var parts = content as object[];
            if (parts == null) return null;
            var list = new List<string>();
            foreach (var p in parts.OfType<Dictionary<string, object>>())
            {
                string type = Str(p, "type");
                if (type == "text") list.Add(Str(p, "text") ?? "");
                else if (type == "image") list.Add("[" + L.T("immagine", "image") + "]");
            }
            return string.Join("\n\n", list.Where(x => x.Trim().Length > 0));
        }

        static object Get(object o, string key)
        {
            var d = o as Dictionary<string, object>;
            object v;
            return d != null && d.TryGetValue(key, out v) ? v : null;
        }

        static string Str(Dictionary<string, object> o, string key) { return Get(o, key) as string; }
        static bool True(Dictionary<string, object> o, string key) { return Equals(Get(o, key), true); }
    }

    // ---------- Markdown → HTML ----------

    static class MdHtml
    {
        static readonly Regex FenceRx = new Regex(@"^( *)(`{3,}|~{3,})[ \t]*([^`]*)$");
        static readonly Regex HeadRx = new Regex(@"^ {0,3}(#{1,6})[ \t]+(.*?)[ \t]*#*[ \t]*$");
        static readonly Regex RuleRx = new Regex(@"^ {0,3}([-*_])([ \t]*\1){2,}[ \t]*$");
        static readonly Regex ItemRx = new Regex(@"^( *)([-*+•]|\d{1,9}[.)])( +)(.*)$");
        static readonly Regex DelimRx = new Regex(@"^ *\|? *:?-+:? *(\| *:?-+:? *)*\|? *$");

        public static string Convert(string md)
        {
            var lines = (md ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Replace("\t", "    ").Replace("\x01", "").Split('\n').ToList();
            var sb = new StringBuilder();
            Blocks(lines, sb, false, 0);
            return sb.ToString();
        }

        static int Indent(string s) { int i = 0; while (i < s.Length && s[i] == ' ') i++; return i; }
        static string Cut(string s, int n) { return s.Substring(Math.Min(n, Indent(s))); }

        static bool TableAt(List<string> l, int i)
        {
            return i + 1 < l.Count && l[i].Contains("|") && l[i + 1].Contains("-") && DelimRx.IsMatch(l[i + 1]) && Cells(l[i]).Count == Cells(l[i + 1]).Count;
        }

        static bool StartsBlock(List<string> l, int i)
        {
            string s = l[i];
            return FenceRx.IsMatch(s) || HeadRx.IsMatch(s) || RuleRx.IsMatch(s) || ItemRx.IsMatch(s) || s.TrimStart().StartsWith(">") || TableAt(l, i);
        }

        // tight: dentro una voce di elenco i paragrafi semplici non hanno <p>
        static void Blocks(List<string> l, StringBuilder sb, bool tight, int depth)
        {
            int i = 0;
            if (depth > 30) { sb.Append("<pre>").Append(Esc(string.Join("\n", l))).Append("</pre>\n"); return; }
            while (i < l.Count)
            {
                string s = l[i];
                if (s.Trim().Length == 0) { i++; continue; }
                Match m;
                if ((m = FenceRx.Match(s)).Success)
                {
                    int ind = m.Groups[1].Length;
                    string f = m.Groups[2].Value;
                    var code = new List<string>();
                    for (i++; i < l.Count; i++)
                    {
                        string t = l[i].Trim();
                        if (t.Length >= f.Length && t.Trim(f[0]).Length == 0) { i++; break; }
                        code.Add(Cut(l[i], ind));
                    }
                    sb.Append("<pre><code>").Append(Esc(string.Join("\n", code))).Append("</code></pre>\n");
                }
                else if ((m = HeadRx.Match(s)).Success)
                {
                    // i titoli della risposta stanno sotto quelli del documento
                    int n = Math.Min(6, m.Groups[1].Length + 2);
                    sb.Append("<h" + n + ">").Append(Inline(m.Groups[2].Value)).Append("</h" + n + ">\n");
                    i++;
                }
                else if (RuleRx.IsMatch(s)) { sb.Append("<hr>\n"); i++; }
                else if (TableAt(l, i)) i = Table(l, i, sb);
                else if (s.TrimStart().StartsWith(">"))
                {
                    var q = new List<string>();
                    for (; i < l.Count && l[i].TrimStart().StartsWith(">"); i++)
                    {
                        string t = l[i].TrimStart().Substring(1);
                        q.Add(t.StartsWith(" ") ? t.Substring(1) : t);
                    }
                    sb.Append("<blockquote>\n");
                    Blocks(q, sb, false, depth + 1);
                    sb.Append("</blockquote>\n");
                }
                else if (ItemRx.IsMatch(s)) i = ListAt(l, i, sb, depth);
                else
                {
                    var p = new List<string> { s.Trim() };
                    for (i++; i < l.Count && l[i].Trim().Length > 0 && !StartsBlock(l, i); i++) p.Add(l[i].Trim());
                    // gli a capo restano dove li ha messi chi ha scritto
                    string html = Inline(string.Join("\n", p)).Replace("\n", "<br>\n");
                    sb.Append(tight ? html + "\n" : "<p>" + html + "</p>\n");
                }
            }
        }

        static int ListAt(List<string> l, int i, StringBuilder sb, int depth)
        {
            var first = ItemRx.Match(l[i]);
            int baseInd = first.Groups[1].Length;
            bool ordered = char.IsDigit(first.Groups[2].Value[0]);
            string start = ordered ? first.Groups[2].Value.TrimEnd('.', ')') : "";
            sb.Append(ordered ? (start == "1" ? "<ol>\n" : "<ol start=\"" + start + "\">\n") : "<ul>\n");
            while (i < l.Count)
            {
                var m = ItemRx.Match(l[i]);
                if (!m.Success || m.Groups[1].Length < baseInd || m.Groups[1].Length > baseInd + 1 || char.IsDigit(m.Groups[2].Value[0]) != ordered || RuleRx.IsMatch(l[i])) break;
                int content = m.Groups[1].Length + m.Groups[2].Length + (m.Groups[3].Length > 4 ? 1 : m.Groups[3].Length);
                var item = new List<string> { m.Groups[4].Value };
                bool blank = false;
                for (i++; i < l.Count; i++)
                {
                    string s = l[i];
                    if (s.Trim().Length == 0) { blank = true; item.Add(""); continue; }
                    int ind = Indent(s);
                    // più a destra del segno: fa parte della voce (basta poco: i modelli non contano sempre gli spazi)
                    if (ind >= baseInd + 2) { item.Add(Cut(s, content)); blank = false; continue; }
                    if (blank || StartsBlock(l, i)) break;
                    item.Add(s.Trim());
                }
                string box = "";
                var task = Regex.Match(item[0], @"^\[([ xX])\] +");
                if (task.Success) { box = task.Groups[1].Value == " " ? "☐ " : "☑ "; item[0] = item[0].Substring(task.Length); }
                sb.Append("<li>").Append(box);
                Blocks(item, sb, true, depth + 1);
                sb.Append("</li>\n");
            }
            sb.Append(ordered ? "</ol>\n" : "</ul>\n");
            return i;
        }

        // Le celle di una riga: le barre dentro il codice o dopo \ non dividono
        static List<string> Cells(string row)
        {
            row = row.Trim();
            var cells = new List<string>();
            var sb = new StringBuilder();
            for (int i = row.StartsWith("|") ? 1 : 0; i < row.Length; i++)
            {
                char c = row[i];
                if (c == '\\' && i + 1 < row.Length && row[i + 1] == '|') { sb.Append('|'); i++; continue; }
                if (c == '`')
                {
                    int n = 1;
                    while (i + n < row.Length && row[i + n] == '`') n++;
                    string tick = new string('`', n);
                    int end = row.IndexOf(tick, i + n, StringComparison.Ordinal);
                    if (end > 0) { sb.Append(row.Substring(i, end + n - i).Replace("\\|", "|")); i = end + n - 1; continue; }
                }
                if (c == '|') { cells.Add(sb.ToString().Trim()); sb.Clear(); continue; }
                sb.Append(c);
            }
            if (sb.ToString().Trim().Length > 0) cells.Add(sb.ToString().Trim());
            return cells;
        }

        static int Table(List<string> l, int i, StringBuilder sb)
        {
            var head = Cells(l[i]);
            var align = Cells(l[i + 1]).Select(c => c.EndsWith(":") ? (c.StartsWith(":") ? " class=\"c\"" : " class=\"r\"") : "").ToList();
            sb.Append("<div class=\"tab\"><table>\n<thead><tr>");
            for (int k = 0; k < head.Count; k++) sb.Append("<th" + align[k] + ">").Append(Inline(head[k])).Append("</th>");
            sb.Append("</tr></thead>\n<tbody>\n");
            for (i += 2; i < l.Count && l[i].Trim().Length > 0 && l[i].Contains("|"); i++)
            {
                var row = Cells(l[i]);
                sb.Append("<tr>");
                for (int k = 0; k < head.Count; k++) sb.Append("<td" + align[k] + ">").Append(k < row.Count ? Inline(row[k]) : "").Append("</td>");
                sb.Append("</tr>\n");
            }
            sb.Append("</tbody>\n</table></div>\n");
            return i;
        }

        public static string Esc(string s) { return WebUtility.HtmlEncode(s ?? ""); }

        // Grassetto, corsivo, codice, link. Codice e link si mettono da parte (\x01numero\x01) perché il resto non li tocchi.
        static string Inline(string s)
        {
            var kept = new List<string>();
            string html = Marks(s, kept);
            // un pezzo messo da parte può contenerne altri (il codice dentro il testo di un link)
            for (int n = 0; n < 10 && html.IndexOf('\x01') >= 0; n++)
                html = Regex.Replace(html, "\x01(\\d+)\x01", m => kept[int.Parse(m.Groups[1].Value)]);
            return html;
        }

        static string Keep(List<string> kept, string html) { kept.Add(html); return "\x01" + (kept.Count - 1) + "\x01"; }

        static string Link(List<string> kept, string url, string inner)
        {
            return Keep(kept, "<a href=\"" + Esc(url) + "\">" + inner + "</a>");
        }

        static string Marks(string s, List<string> kept)
        {
            s = Regex.Replace(s, @"(?<!`)(`+)(?!`)(.+?)(?<!`)\1(?!`)", m =>
            {
                string c = m.Groups[2].Value;
                if (c.Length > 2 && c[0] == ' ' && c[c.Length - 1] == ' ') c = c.Substring(1, c.Length - 2);
                return Keep(kept, "<code>" + Esc(c) + "</code>");
            }, RegexOptions.Singleline);
            s = Regex.Replace(s, @"\\([\\`*_{}\[\]()#+\-.!|~<>])", m => Keep(kept, Esc(m.Groups[1].Value)));
            // solo indirizzi web e di posta: gli altri (file, javascript...) restano testo
            s = Regex.Replace(s, @"!?\[([^\[\]]*)\]\(<?((?:https?://|mailto:)[^\s<>()]*(?:\([^\s<>()]*\)[^\s<>()]*)*)>?(?:\s+""[^""]*"")?\)",
                m => Link(kept, m.Groups[2].Value, m.Groups[1].Value.Length == 0 ? Esc(m.Groups[2].Value) : Style(m.Groups[1].Value)), RegexOptions.IgnoreCase);
            s = Regex.Replace(s, "<?(https?://[^\\s<>\"'`|\x01]*[^\\s<>\"'`|\x01.,;:!?)*_\\]])>?", m => Link(kept, m.Groups[1].Value, Esc(m.Groups[1].Value)), RegexOptions.IgnoreCase);
            return Style(s);
        }

        static string Style(string s)
        {
            s = Esc(s);
            s = Regex.Replace(s, @"&lt;br ?/?&gt;", "<br>", RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"\*\*(?=\S)(.+?)(?<=\S)\*\*", "<strong>$1</strong>", RegexOptions.Singleline);
            s = Regex.Replace(s, @"(?<!\w)__(?=\S)(.+?)(?<=\S)__(?!\w)", "<strong>$1</strong>", RegexOptions.Singleline);
            s = Regex.Replace(s, @"(?<![\w*])\*(?=[^\s*])([^*]+?)(?<=\S)\*(?![\w*])", "<em>$1</em>", RegexOptions.Singleline);
            s = Regex.Replace(s, @"(?<!\w)_(?=[^\s_])([^_]+?)(?<=\S)_(?!\w)", "<em>$1</em>", RegexOptions.Singleline);
            s = Regex.Replace(s, @"~~(?=\S)(.+?)(?<=\S)~~", "<del>$1</del>", RegexOptions.Singleline);
            return s;
        }
    }

    // ---------- lo schermo con i colori ----------

    delegate void CellColors(Cell c, out Color fore, out Color back);

    static class ScreenHtml
    {
        // Le righe restano com'erano sullo schermo, così tabelle e riquadri disegnati non si spezzano. Va chiamato con il lock del terminale.
        public static string Convert(Terminal t, CellColors colors, Color fore, Color back)
        {
            var sb = new StringBuilder();
            int empty = 0;
            for (int i = 0; i < t.DocLines; i++)
            {
                string h = Line(t.DocLine(i), colors, fore, back);
                if (h.Length == 0) { empty++; continue; }
                if (sb.Length > 0) sb.Append('\n', empty + 1);
                empty = 0;
                sb.Append(h);
            }
            return sb.ToString();
        }

        static string Line(Line ln, CellColors colors, Color fore, Color back)
        {
            var sb = new StringBuilder();
            var run = new StringBuilder();
            string style = "";
            int end = ln.C.Length;
            Color f, b;
            for (; end > 0; end--)
            {
                var c = ln.C[end - 1];
                colors(c, out f, out b);
                if (c.Ext != null || (c.Ch != ' ' && c.Ch != '\0') || b.ToArgb() != back.ToArgb()) break;
            }
            for (int x = 0; x < end; x++)
            {
                var c = ln.C[x];
                if ((c.Attr & Terminal.WideTail) != 0) continue;
                colors(c, out f, out b);
                string s = "";
                if (f.ToArgb() != fore.ToArgb()) s += "color:" + Hex(f) + ";";
                if (b.ToArgb() != back.ToArgb()) s += "background:" + Hex(b) + ";";
                if ((c.Attr & Terminal.Bold) != 0) s += "font-weight:bold;";
                if ((c.Attr & Terminal.Italic) != 0) s += "font-style:italic;";
                bool u = (c.Attr & Terminal.Under) != 0, k = (c.Attr & Terminal.Strike) != 0;
                if (u || k) s += "text-decoration:" + (u ? "underline" : "") + (u && k ? " " : "") + (k ? "line-through" : "") + ";";
                if (s != style) { Flush(sb, run, style); style = s; }
                if ((c.Attr & Terminal.Hidden) != 0) run.Append(' ');   // nascosto (una password): non si salva
                else if (c.Ext != null) run.Append(c.Ext);
                else run.Append(c.Ch == '\0' ? ' ' : c.Ch);
            }
            Flush(sb, run, style);
            return sb.ToString();
        }

        static void Flush(StringBuilder sb, StringBuilder run, string style)
        {
            if (run.Length == 0) return;
            string t = MdHtml.Esc(run.ToString());
            run.Clear();
            sb.Append(style.Length == 0 ? t : "<span style=\"" + style + "\">" + t + "</span>");
        }

        static string Hex(Color c) { return "#" + (c.ToArgb() & 0xFFFFFF).ToString("x6"); }
    }

    // ---------- il documento ----------

    class TabDoc
    {
        public string Title = "", Folder = "";
        public DateTime When = DateTime.Now;
        public List<SavedChat> Chats = new List<SavedChat>();
        public string ScreenText = "", ScreenAsHtml = "";
        public bool HasClaude;                       // nella scheda c'è una conversazione di Claude Code: lo schermo la ripete

        public bool Empty { get { return Chats.Count == 0 && ScreenText.Trim().Length == 0; } }

        static string Stamp(SavedMessage m) { return m.When == DateTime.MinValue ? "" : m.When.ToString("g"); }
        static string Heading(SavedChat c) { return c.Who + (c.Title.Length > 0 ? " · " + c.Title : ""); }

        string Info { get { return "CorbolPrompt · " + When.ToString("g") + (string.IsNullOrEmpty(Folder) ? "" : " · " + Folder); } }

        const string Css = @"
body{font:16px/1.55 'Segoe UI',system-ui,sans-serif;color:#1f2328;background:#fff;max-width:60rem;margin:2rem auto;padding:0 1rem}
h1{font-size:1.6rem;margin:0}h2{font-size:1.25rem;margin:2.5rem 0 1rem;border-bottom:1px solid #d0d7de;padding-bottom:.3rem}
h3,h4,h5,h6{font-size:1.05rem;margin:1.2rem 0 .4rem}.info{color:#57606a;margin:.2rem 0 0}
.msg{margin:1.2rem 0;overflow-wrap:break-word}.who{font-weight:600;color:#16820c;margin-bottom:.2rem}.who span{font-weight:400;color:#57606a;font-size:.85em;margin-left:.5rem}
.user{background:#eef4ff;border-radius:8px;padding:.7rem 1rem}.user .who{color:#2563eb}.user .text{white-space:pre-wrap}
p{margin:.6rem 0}li{margin:.2rem 0}blockquote{margin:.6rem 0;padding:0 1rem;color:#57606a;border-left:4px solid #d0d7de}
code{font-family:'Cascadia Mono',Consolas,monospace;font-size:.88em;background:#eff1f3;border-radius:4px;padding:.1em .3em}
pre{font-family:'Cascadia Mono',Consolas,monospace;font-size:.88em;background:#f6f8fa;border-radius:6px;padding:.8rem;overflow-x:auto}pre code{background:none;padding:0;font-size:1em}
.tab{overflow-x:auto;margin:.8rem 0}table{border-collapse:collapse}th,td{border:1px solid #c5ccd3;padding:.35rem .7rem;text-align:left;vertical-align:top}th{background:#f1f3f5}.r{text-align:right}.c{text-align:center}
summary{cursor:pointer;font-size:1.25rem;font-weight:600;margin:2.5rem 0 1rem}
.screen{color:#cccccc;background:#0c0c0c;line-height:1.2;-webkit-print-color-adjust:exact;print-color-adjust:exact}
@media print{body{max-width:none;margin:0}tr{break-inside:avoid}pre{white-space:pre-wrap}}
";

        public string ToHtml()
        {
            var sb = new StringBuilder("<!DOCTYPE html>\n<html lang=\"" + L.T("it", "en") + "\">\n<head>\n<meta charset=\"utf-8\">\n");
            // niente script e niente da internet: la pagina è solo testo
            sb.Append("<meta http-equiv=\"Content-Security-Policy\" content=\"default-src 'none'; style-src 'unsafe-inline'\">\n");
            sb.Append("<meta name=\"viewport\" content=\"width=device-width\">\n<title>").Append(MdHtml.Esc(Title)).Append("</title>\n<style>").Append(Css).Append("</style>\n</head>\n<body>\n");
            sb.Append("<h1>").Append(MdHtml.Esc(Title)).Append("</h1>\n<p class=\"info\">").Append(MdHtml.Esc(Info)).Append("</p>\n");
            foreach (var c in Chats)
            {
                sb.Append("<h2>").Append(MdHtml.Esc(Heading(c))).Append("</h2>\n");
                foreach (var m in c.Messages)
                {
                    sb.Append("<div class=\"msg" + (m.User ? " user" : "") + "\"><div class=\"who\">").Append(MdHtml.Esc(m.User ? L.T("Tu", "You") : c.Who));
                    if (Stamp(m).Length > 0) sb.Append("<span>").Append(MdHtml.Esc(Stamp(m))).Append("</span>");
                    sb.Append("</div>\n<div class=\"text\">").Append(m.User ? MdHtml.Esc(m.Text) : MdHtml.Convert(m.Text)).Append("</div></div>\n");
                }
            }
            if (ScreenAsHtml.Length > 0)
                sb.Append("<details" + (HasClaude ? "" : " open") + "><summary>").Append(MdHtml.Esc(L.T("Schermo del terminale", "Terminal screen")))
                  .Append("</summary>\n<pre class=\"screen\">").Append(ScreenAsHtml).Append("</pre></details>\n");
            return sb.Append("</body>\n</html>\n").ToString();
        }

        public string ToMarkdown()
        {
            var sb = new StringBuilder("# " + Title + "\n\n" + Info + "\n");
            foreach (var c in Chats)
            {
                sb.Append("\n# " + Heading(c) + "\n");
                foreach (var m in c.Messages)
                {
                    sb.Append("\n## " + (m.User ? L.T("Tu", "You") : c.Who) + (Stamp(m).Length > 0 ? " · " + Stamp(m) : "") + "\n\n");
                    sb.Append(m.User ? string.Join("\n", m.Text.Split('\n').Select(x => ("> " + x).TrimEnd())) : m.Text).Append('\n');
                }
            }
            // con Claude Code lo schermo ripete la conversazione, senza formattazione: nel Markdown non serve
            if (!HasClaude && ScreenText.Trim().Length > 0)
            {
                string fence = "```";
                while (ScreenText.Contains(fence)) fence += "`";
                sb.Append("\n# " + L.T("Schermo del terminale", "Terminal screen") + "\n\n" + fence + "text\n" + ScreenText.TrimEnd('\n', ' ') + "\n" + fence + "\n");
            }
            return sb.ToString();
        }

        // Il nome proposto per il file: il titolo senza i caratteri vietati, e la data
        public static string FileName(string title, DateTime when)
        {
            var bad = Path.GetInvalidFileNameChars();
            string n = Regex.Replace(new string((title ?? "").Select(c => bad.Contains(c) ? ' ' : c).ToArray()), @"\s+", " ").Trim(' ', '.');
            if (n.Length > 60) n = n.Substring(0, 60).TrimEnd();
            return (n.Length > 0 ? n : "CorbolPrompt") + " " + when.ToString("yyyy-MM-dd HH.mm", CultureInfo.InvariantCulture);
        }
    }
}
