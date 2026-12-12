// Lince, il browser testuale di CorbolPrompt: da HTML a testo per il terminale.
//   - HtmlDoc.Parse: lettore HTML tollerante (tag non chiusi, <p> e <li> impliciti, script e stili saltati), senza librerie.
//   - LincePage.Render: la pagina come righe di testo con i colori ANSI, larghe al massimo quanto il terminale,
//     con i link numerati [1], [2]... (stile Lynx). Di norma solo il contenuto principale (<main>, <article>),
//     senza menu, barre laterali e piè di pagina; "tutto" mostra la pagina intera.
//   - Le tabelle di dati diventano colonne allineate con una riga di trattini sotto l'intestazione, così il ⊞
//     del terminale le riconosce come tabelle; quelle troppo larghe diventano righe «Intestazione: valore».
//   - I risultati di DuckDuckGo (versione HTML, senza JavaScript) hanno un disegno a parte.
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace CorbolPrompt
{
    class HNode
    {
        public string Tag;      // in minuscolo; null per il testo
        public string Text;     // solo per il testo
        public Dictionary<string, string> Attr;
        public readonly List<HNode> Kids = new List<HNode>();
        public HNode Parent;

        public bool IsText { get { return Tag == null; } }

        public string Get(string name)
        {
            string v;
            return Attr != null && Attr.TryGetValue(name, out v) ? v : null;
        }

        public bool HasClass(string c)
        {
            string v = Get("class");
            if (v == null) return false;
            foreach (var p in v.Split(new[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries)) if (p == c) return true;
            return false;
        }

        public IEnumerable<HNode> Descendants()
        {
            var stack = new Stack<HNode>();
            for (int i = Kids.Count - 1; i >= 0; i--) stack.Push(Kids[i]);
            while (stack.Count > 0)
            {
                var n = stack.Pop();
                yield return n;
                for (int i = n.Kids.Count - 1; i >= 0; i--) stack.Push(n.Kids[i]);
            }
        }

        public HNode Find(string tag) { return Descendants().FirstOrDefault(n => n.Tag == tag); }

        public bool Inside(string tag)
        {
            for (var p = Parent; p != null; p = p.Parent) if (p.Tag == tag) return true;
            return false;
        }

        // Il testo contenuto, con gli spazi ridotti a uno (script e stili esclusi; uno spazio tra i blocchi)
        public string InnerText()
        {
            var sb = new StringBuilder();
            AppendText(this, sb, 0);
            return HtmlDoc.Collapse(sb.ToString());
        }

        static readonly HashSet<string> Spaced = new HashSet<string> { "p", "div", "br", "li", "td", "th", "tr", "h1", "h2", "h3", "h4", "h5", "h6", "dt", "dd", "section", "article", "ul", "ol", "table", "pre", "blockquote", "hr" };

        static void AppendText(HNode n, StringBuilder sb, int depth)
        {
            foreach (var k in n.Kids)
            {
                if (k.IsText) { sb.Append(k.Text); continue; }
                if (k.Tag == "script" || k.Tag == "style" || k.Tag == "template" || depth > 400) continue;
                bool sp = Spaced.Contains(k.Tag);
                if (sp) sb.Append(' ');
                AppendText(k, sb, depth + 1);
                if (sp) sb.Append(' ');
            }
        }
    }

    static class HtmlDoc
    {
        static readonly HashSet<string> Void = new HashSet<string> { "area", "base", "br", "col", "embed", "hr", "img", "input", "link", "meta", "param", "source", "track", "wbr", "keygen" };
        static readonly HashSet<string> RawText = new HashSet<string> { "script", "style", "textarea", "title", "xmp", "noscript", "iframe", "noembed", "noframes" };
        // aprire uno di questi chiude un <p> aperto
        static readonly HashSet<string> ClosesP = new HashSet<string> { "address", "article", "aside", "blockquote", "details", "div", "dl", "fieldset", "figcaption", "figure",
            "footer", "form", "h1", "h2", "h3", "h4", "h5", "h6", "header", "hr", "main", "menu", "nav", "ol", "p", "pre", "section", "table", "ul" };
        // confini oltre i quali non si cerca il tag da chiudere implicitamente
        static readonly HashSet<string> Barrier = new HashSet<string> { "html", "table", "td", "th", "caption", "template", "button", "object" };

        public static HNode Parse(string html)
        {
            html = Clean(html);
            var root = new HNode { Tag = "#root" };
            var stack = new List<HNode> { root };
            int i = 0, n = html.Length;
            var text = new StringBuilder();
            Action flush = () =>
            {
                if (text.Length == 0) return;
                var cur = stack[stack.Count - 1];
                cur.Kids.Add(new HNode { Text = Decode(text.ToString()), Parent = cur });
                text.Clear();
            };
            while (i < n)
            {
                char c = html[i];
                if (c != '<' || i + 1 >= n) { text.Append(c); i++; continue; }
                char d = html[i + 1];
                if (d == '!')
                {
                    flush();
                    if (string.CompareOrdinal(html, i, "<!--", 0, 4) == 0)
                    {
                        int e = html.IndexOf("-->", i + 4, StringComparison.Ordinal);
                        i = e < 0 ? n : e + 3;
                    }
                    else if (string.Compare(html, i, "<![CDATA[", 0, 9, StringComparison.Ordinal) == 0)
                    {
                        int e = html.IndexOf("]]>", i + 9, StringComparison.Ordinal);
                        string inner = e < 0 ? html.Substring(i + 9) : html.Substring(i + 9, e - i - 9);
                        var cur = stack[stack.Count - 1];
                        cur.Kids.Add(new HNode { Text = inner, Parent = cur });
                        i = e < 0 ? n : e + 3;
                    }
                    else { int e = html.IndexOf('>', i); i = e < 0 ? n : e + 1; }
                    continue;
                }
                if (d == '?') { flush(); int e = html.IndexOf('>', i); i = e < 0 ? n : e + 1; continue; }
                if (d == '/')
                {
                    int j = i + 2, s = j;
                    while (j < n && (char.IsLetterOrDigit(html[j]) || html[j] == '-' || html[j] == ':' || html[j] == '_')) j++;
                    if (j == s) { text.Append(c); i++; continue; }
                    flush();
                    string name = html.Substring(s, j - s).ToLowerInvariant();
                    int e = html.IndexOf('>', j);
                    i = e < 0 ? n : e + 1;
                    Close(stack, name);
                    continue;
                }
                if (!char.IsLetter(d)) { text.Append(c); i++; continue; }
                // tag di apertura
                flush();
                int k = i + 1, ns = k;
                while (k < n && !char.IsWhiteSpace(html[k]) && html[k] != '>' && html[k] != '/') k++;
                string tag = html.Substring(ns, k - ns).ToLowerInvariant();
                var attr = new Dictionary<string, string>();
                bool selfClose = false;
                while (k < n)
                {
                    while (k < n && char.IsWhiteSpace(html[k])) k++;
                    if (k >= n) break;
                    if (html[k] == '>') { k++; break; }
                    if (html[k] == '/') { selfClose = true; k++; continue; }
                    int a = k;
                    while (k < n && !char.IsWhiteSpace(html[k]) && html[k] != '=' && html[k] != '>' && !(html[k] == '/' && k + 1 < n && html[k + 1] == '>')) k++;
                    string an = html.Substring(a, k - a).ToLowerInvariant();
                    if (k == a) { k++; continue; }
                    selfClose = false;
                    while (k < n && char.IsWhiteSpace(html[k])) k++;
                    string av = "";
                    if (k < n && html[k] == '=')
                    {
                        k++;
                        while (k < n && char.IsWhiteSpace(html[k])) k++;
                        if (k < n && (html[k] == '"' || html[k] == '\''))
                        {
                            char q = html[k];
                            int e = html.IndexOf(q, k + 1);
                            if (e < 0) e = n;
                            av = html.Substring(k + 1, e - k - 1);
                            k = Math.Min(n, e + 1);
                        }
                        else
                        {
                            int b = k;
                            while (k < n && !char.IsWhiteSpace(html[k]) && html[k] != '>') k++;
                            av = html.Substring(b, k - b);
                        }
                        av = Decode(av);
                    }
                    if (!attr.ContainsKey(an)) attr[an] = av;
                }
                i = k;
                ImplicitClose(stack, tag);
                var parent = stack[stack.Count - 1];
                var node = new HNode { Tag = tag, Attr = attr, Parent = parent };
                parent.Kids.Add(node);
                if (RawText.Contains(tag))
                {
                    int e = IndexOfCloseTag(html, tag, i);
                    string raw = html.Substring(i, (e < 0 ? n : e) - i);
                    if (raw.Length > 0) node.Kids.Add(new HNode { Text = tag == "title" || tag == "textarea" ? Decode(raw) : raw, Parent = node });
                    if (e < 0) i = n;
                    else { int gt = html.IndexOf('>', e); i = gt < 0 ? n : gt + 1; }
                    continue;
                }
                if (Void.Contains(tag) || selfClose) continue;
                if (stack.Count < 512) stack.Add(node);
            }
            flush();
            return root;
        }

        static int IndexOfCloseTag(string html, string tag, int from)
        {
            int p = from;
            while (true)
            {
                int e = html.IndexOf("</", p, StringComparison.Ordinal);
                if (e < 0) return -1;
                if (string.Compare(html, e + 2, tag, 0, tag.Length, StringComparison.OrdinalIgnoreCase) == 0)
                {
                    int after = e + 2 + tag.Length;
                    if (after >= html.Length || !char.IsLetterOrDigit(html[after])) return e;
                }
                p = e + 2;
            }
        }

        static void Close(List<HNode> stack, string name)
        {
            for (int j = stack.Count - 1; j > 0; j--)
            {
                if (stack[j].Tag == name) { stack.RemoveRange(j, stack.Count - j); return; }
                // un </div> non chiude oltre una cella o una tabella aperta dopo
                if ((stack[j].Tag == "table" || stack[j].Tag == "td" || stack[j].Tag == "th") && name != "table" && name != "td" && name != "th" && name != "tr" && name != "tbody" && name != "thead") return;
            }
        }

        static void ImplicitClose(List<HNode> stack, string tag)
        {
            if (ClosesP.Contains(tag)) CloseUntilScope(stack, "p");
            switch (tag)
            {
                case "li": CloseUntilScope(stack, "li", "ul", "ol"); break;
                case "dt": case "dd": CloseUntilScope(stack, "dt", "dl"); CloseUntilScope(stack, "dd", "dl"); break;
                case "tr": CloseUntilScope(stack, "td", "tr"); CloseUntilScope(stack, "th", "tr"); CloseUntilScope(stack, "tr", "table"); break;
                case "td": case "th": CloseUntilScope(stack, "td", "tr"); CloseUntilScope(stack, "th", "tr"); break;
                case "tbody": case "thead": case "tfoot":
                    CloseUntilScope(stack, "td", "table"); CloseUntilScope(stack, "th", "table"); CloseUntilScope(stack, "tr", "table");
                    CloseUntilScope(stack, "tbody", "table"); CloseUntilScope(stack, "thead", "table"); CloseUntilScope(stack, "tfoot", "table"); break;
                case "option": CloseUntilScope(stack, "option", "select"); break;
            }
        }

        // Chiude il tag aperto "name" se lo si trova prima di un confine (uno di stop, o una tabella, una cella...)
        static void CloseUntilScope(List<HNode> stack, string name, params string[] stop)
        {
            for (int j = stack.Count - 1; j > 0; j--)
            {
                string t = stack[j].Tag;
                if (t == name) { stack.RemoveRange(j, stack.Count - j); return; }
                if (stop.Contains(t) || Barrier.Contains(t)) return;
            }
        }

        public static string Decode(string s)
        {
            if (s.IndexOf('&') < 0) return s;
            try { return Clean(WebUtility.HtmlDecode(s)); } catch { return s; }
        }

        // Senza i caratteri di controllo (ESC, BEL, C1 come 0x9B...): il testo del web non deve poter comandare il terminale
        // (titolo, colori, cursore, cartella corrente, segni dei comandi). Restano a capo, ritorno e tabulazione.
        public static string Clean(string s)
        {
            if (s == null) return null;
            int i = 0;
            while (i < s.Length && !IsBad(s[i])) i++;
            if (i == s.Length) return s;
            var sb = new StringBuilder(s.Length);
            sb.Append(s, 0, i);
            for (; i < s.Length; i++) if (!IsBad(s[i])) sb.Append(s[i]);
            return sb.ToString();
        }

        // anche i caratteri invisibili che cambiano la direzione del testo (U+202A-202E, U+2066-2069): con quelli una riga
        // si legge diversa da com'è («Trojan Source»)
        static bool IsBad(char c) { return (c < 0x20 && c != '\n' && c != '\r' && c != '\t') || (c >= 0x7F && c <= 0x9F) || (c >= '\u202A' && c <= '\u202E') || (c >= '\u2066' && c <= '\u2069'); }

        static readonly Regex Spaces = new Regex(@"[\s ]+");
        public static string Collapse(string s) { return Spaces.Replace(s, " ").Trim(); }
    }

    // Un link della pagina: il numero mostrato, l'indirizzo completo e il testo
    class LinceLink
    {
        public int N;
        public string Url, Text;
    }

    class LincePage
    {
        public string Url = "", Title = "";
        public readonly List<LinceLink> Links = new List<LinceLink>();
        public readonly List<TableData> Tables = new List<TableData>();     // le tabelle di dati, per la finestra della tabella e il Lisp
        public readonly List<string> TableNames = new List<string>();       // didascalia, titolo o intestazioni di ognuna
        public readonly List<string[]> Results = new List<string[]>();      // risultati della ricerca: titolo, indirizzo, estratto
        public readonly List<string> Lines = new List<string>();   // con i colori ANSI
        public bool Trimmed;           // mostrato solo il contenuto principale
        public bool IsSearch;          // risultati di DuckDuckGo
        public Dictionary<string, string> NextForm;   // campi per "altri risultati" (DuckDuckGo)
        public string Notice;          // avviso da mostrare in fondo (es. verifica di DuckDuckGo)
        public readonly List<PageData> Data = new List<PageData>();   // i dati nascosti nella pagina (JSON negli <script>)
        public bool LooksJs;           // la pagina la costruisce il JavaScript: nell'HTML c'è poco o niente testo
        public readonly List<string> Scripts = new List<string>();     // gli script esterni dello stesso sito, per cercarci le sorgenti dei dati
        public readonly List<ApiRef> InlineApi = new List<ApiRef>();   // le sorgenti trovate nell'HTML e negli script scritti nella pagina
        public List<ApiRef> Api;       // tutte le sorgenti, anche dagli script esterni; null finché non si cercano

        // Il testo senza i colori (per i test e per copiare)
        public string PlainText { get { return string.Join("\n", Lines.Select(Ansi.Strip)); } }

        // numbers: false = senza i [n] nel testo (i link restano in Links); per il Lisp
        public static LincePage Render(string html, string url, int width, bool whole, bool numbers = true)
        {
            var doc = HtmlDoc.Parse(html);
            var page = new LincePage { Url = url };
            var title = doc.Find("title");
            page.Title = title != null ? HtmlDoc.Collapse(title.InnerText()) : "";
            Uri baseUri = null;
            try { baseUri = new Uri(url); } catch { }
            var b = doc.Find("base");
            if (b != null && !string.IsNullOrEmpty(b.Get("href")) && baseUri != null) try { baseUri = new Uri(baseUri, b.Get("href")); } catch { }

            page.Data.AddRange(LinceData.Extract(doc));
            page.LooksJs = LinceData.LooksJs(doc);
            LinceApi.FromHtml(doc, baseUri, page);
            var r = new Renderer(page, baseUri, Math.Max(20, width)) { NoNumbers = !numbers };
            if (IsDuckDuckGo(url) && RenderSearch(doc, page, r)) { r.Finish(); return page; }

            HNode start = doc.Find("body") ?? doc;
            if (!whole)
            {
                var main = MainContent(doc);
                if (main != null) { start = main; page.Trimmed = true; }
                r.SkipChrome = true;
            }
            r.Block(start);
            r.Finish();
            if (!whole && !page.Trimmed) page.Trimmed = r.SkippedChrome;
            return page;
        }

        // Testo semplice (text/plain, JSON...): com'è, spezzato alla larghezza del terminale
        public static LincePage RenderText(string text, string url, int width)
        {
            var page = new LincePage { Url = url, Title = url };
            text = HtmlDoc.Clean(text);
            foreach (var raw in text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
            {
                string line = raw.Replace("\t", "    ");
                if (line.Length == 0) { page.Lines.Add(""); continue; }
                for (int p = 0; p < line.Length; p += width) page.Lines.Add(line.Substring(p, Math.Min(width, line.Length - p)));
            }
            while (page.Lines.Count > 0 && page.Lines[page.Lines.Count - 1].Length == 0) page.Lines.RemoveAt(page.Lines.Count - 1);
            return page;
        }

        // Una risposta JSON (un'API aperta con «api n»): leggibile come i dati nascosti; null se non è JSON vero
        public static LincePage RenderJson(string text, string url, int width)
        {
            var d = LinceData.Parse(text.Trim(), "json", "");
            if (d == null) return null;
            var page = new LincePage { Url = url, Title = url };
            bool cut;
            page.Lines.AddRange(LinceData.Show(d.Value, width, 5000, out cut));
            if (cut) page.Lines.Add("\x1b[90m" + L.T("… (accorciato: il resto con «lisp» o (http-json url))", "… (shortened: the rest with “lisp” or (http-json url))") + "\x1b[0m");
            page.Data.Add(d);
            return page;
        }

        // Il contenuto principale: <main> o role=main, altrimenti l'<article> più lungo, se c'è abbastanza testo
        static HNode MainContent(HNode doc)
        {
            var mains = doc.Descendants().Where(x => x.Tag == "main" || (x.Tag != null && x.Get("role") == "main")).ToList();
            foreach (var m in mains)
                if (m.InnerText().Length >= 200) return m;
            HNode best = null; int bestLen = 0;
            foreach (var a in doc.Descendants().Where(x => x.Tag == "article"))
            {
                int len = a.InnerText().Length;
                if (len > bestLen) { best = a; bestLen = len; }
            }
            return bestLen >= 300 ? best : null;
        }

        static bool IsDuckDuckGo(string url)
        {
            try { var u = new Uri(url); return u.Host == "html.duckduckgo.com" || (u.Host.EndsWith("duckduckgo.com") && u.AbsolutePath.StartsWith("/html")); }
            catch { return false; }
        }

        // I link di DuckDuckGo passano da //duckduckgo.com/l/?uddg=<indirizzo vero>: si toglie il giro
        public static string Unwrap(string url)
        {
            if (url == null || url.IndexOf("duckduckgo.com/l/", StringComparison.OrdinalIgnoreCase) < 0) return url;
            var m = Regex.Match(url, @"[?&]uddg=([^&]+)");
            if (!m.Success) return url;
            try { return Uri.UnescapeDataString(m.Groups[1].Value); } catch { return url; }
        }

        static bool RenderSearch(HNode doc, LincePage page, Renderer r)
        {
            page.IsSearch = true;
            var results = doc.Descendants().Where(x => x.Tag != null && x.HasClass("result") && !x.HasClass("result--ad")).ToList();
            int shown = 0;
            foreach (var res in results)
            {
                var a = res.Descendants().FirstOrDefault(x => x.Tag == "a" && x.HasClass("result__a"));
                if (a == null) continue;
                string href = Unwrap(a.Get("href"));
                if (string.IsNullOrEmpty(href) || href.Contains("duckduckgo.com/y.js")) continue;
                var snip = res.Descendants().FirstOrDefault(x => x.Tag != null && x.HasClass("result__snippet"));
                string title = a.InnerText();
                r.Heading3Link(title, href);
                string shownUrl = href;
                try { var u = new Uri(href); shownUrl = u.Host + (u.PathAndQuery.Length > 1 ? Uri.UnescapeDataString(u.PathAndQuery) : ""); } catch { }
                r.DimLine(shownUrl);
                if (snip != null) r.Paragraph(snip.InnerText());
                page.Results.Add(new[] { title, href, snip != null ? snip.InnerText() : "" });
                r.BlankLine();
                shown++;
            }
            // il modulo per la pagina successiva: quello con i campi nascosti "s" e "dc"
            foreach (var f in doc.Descendants().Where(x => x.Tag == "form"))
            {
                var inputs = f.Descendants().Where(x => x.Tag == "input" && x.Get("name") != null).ToList();
                if (!inputs.Any(x => x.Get("name") == "s") || !inputs.Any(x => x.Get("name") == "dc")) continue;
                var fields = new Dictionary<string, string>();
                foreach (var x in inputs) if ((x.Get("type") ?? "").ToLowerInvariant() != "submit") fields[x.Get("name")] = x.Get("value") ?? "";
                page.NextForm = fields;
            }
            if (shown == 0)
            {
                string all = (doc.Find("body") ?? doc).InnerText();
                if (Regex.IsMatch(all, "anomaly|captcha|bots use DuckDuckGo", RegexOptions.IgnoreCase))
                    page.Notice = L.T("DuckDuckGo chiede una verifica che si fa solo nel browser: scrivi «fuori» per aprire la ricerca lì.",
                                      "DuckDuckGo asks for a check that only works in the browser: type “out” to open the search there.");
                else if (results.Count == 0 && doc.Descendants().Any(x => x.Tag != null && x.HasClass("no-results")))
                    r.DimLine(L.T("Nessun risultato.", "No results."));
                else if (results.Count == 0) { page.IsSearch = false; return false; }   // non è una pagina di risultati: si mostra com'è
                else r.DimLine(L.T("Nessun risultato.", "No results."));
            }
            return true;
        }
    }

    static class Ansi
    {
        static readonly Regex Seq = new Regex("\x1b\\[[0-9;]*m");
        public static string Strip(string s) { return Seq.Replace(s, ""); }
        // larghezza nel terminale, senza i colori (i caratteri cinesi, giapponesi e coreani occupano due colonne)
        public static int Len(string s) { return Width(Strip(s)); }

        public static int Width(string plain)
        {
            int w = 0;
            foreach (char c in plain) w += Terminal.IsWide(c) ? 2 : 1;
            return w;
        }

        // quanti caratteri dell'inizio di plain stanno in cols colonne
        public static int Fit(string plain, int cols)
        {
            int w = 0;
            for (int i = 0; i < plain.Length; i++)
            {
                w += Terminal.IsWide(plain[i]) ? 2 : 1;
                if (w > cols) return i;
            }
            return plain.Length;
        }

        public const string Reset = "\x1b[0m";
    }

    // Disegna l'albero HTML come righe di testo colorato
    class Renderer
    {
        readonly LincePage page;
        readonly Uri baseUri;
        readonly int width;
        public bool SkipChrome;       // salta nav, aside, footer, header fuori dagli articoli, moduli di ricerca...
        public bool NoNumbers;        // senza i numeri dei link (il testo delle celle per i dati)
        public bool SkippedChrome;

        // stile del testo in linea
        class Style
        {
            public bool Bold, Italic, Underline, Dim;
            public string Color;   // codice SGR del colore, es. "38;5;180"
            public Style Clone() { return (Style)MemberwiseClone(); }
            public string Sgr()
            {
                var parts = new List<string>();
                if (Bold) parts.Add("1");
                if (Dim) parts.Add("2");
                if (Italic) parts.Add("3");
                if (Underline) parts.Add("4");
                if (Color != null) parts.Add(Color);
                return parts.Count == 0 ? "" : "\x1b[" + string.Join(";", parts) + "m";
            }
        }

        const string LinkColor = "38;5;75", NumColor = "38;5;67", CodeColor = "38;5;180", H1Color = "92", H2Color = "32", QuoteColor = "38;5;245";

        // riga in costruzione
        readonly StringBuilder line = new StringBuilder();
        int lineLen;              // lunghezza visibile, rientro compreso
        bool lineHasText;
        bool spacePending;
        int lastWordAt = -1, lastWordLenBefore;
        bool afterLink, inLink;   // subito dopo il numero di un link; dentro il testo di un link   // dove comincia l'ultima parola della riga (per portarla a capo con il numero del link)
        int pendingBlank;         // righe vuote da mettere prima del prossimo testo (i margini si fondono)
        bool started;             // c'è già del testo (niente righe vuote in cima)
        string indent = "", firstIndent = null;   // rientro delle righe; firstIndent: della prima riga (punto elenco)
        readonly Stack<Style> styles = new Stack<Style>();
        int preDepth;

        public Renderer(LincePage page, Uri baseUri, int width)
        {
            this.page = page;
            this.baseUri = baseUri;
            this.width = width;
            styles.Push(new Style());
        }

        Style Cur { get { return styles.Peek(); } }

        // ---------- uscita ----------

        void StartLine()
        {
            if (lineHasText || line.Length > 0) return;
            if (started)
                for (int k = 0; k < pendingBlank; k++) page.Lines.Add(StripRight(indent));
            pendingBlank = 0;
            string ind = firstIndent ?? indent;
            firstIndent = null;
            line.Append(ind);
            lineLen = Ansi.Len(ind);
            started = true;
        }

        static string StripRight(string ind)
        {
            // le righe vuote dentro una citazione tengono la barra
            string plain = Ansi.Strip(ind);
            return plain.Trim().Length == 0 ? "" : ind.TrimEnd();
        }

        void EndLine()
        {
            lastWordAt = -1;
            if (line.Length == 0) return;
            if (!lineHasText && firstIndent == null) { line.Clear(); lineLen = 0; return; }
            page.Lines.Add(line.ToString().TrimEnd() + (line.ToString().Contains("\x1b[") ? Ansi.Reset : ""));
            line.Clear(); lineLen = 0; lineHasText = false; spacePending = false;
        }

        public void Flush() { EndLine(); spacePending = false; }

        void Margin(int n) { Flush(); if (started) pendingBlank = Math.Max(pendingBlank, n); }

        public void BlankLine() { Margin(1); }

        // una parola già senza spazi, con il suo stile
        void Word(string w, Style st)
        {
            if (w.Length == 0) return;
            w = w.Replace(' ', ' ');
            StartLine();
            if (afterLink && !spacePending && inLink) spacePending = true;   // due link uno dopo l'altro: uno spazio in mezzo
            afterLink = false;
            int ww = Ansi.Width(w);
            int avail = width - lineLen - (spacePending && lineHasText ? 1 : 0);
            if (lineHasText && ww > avail)
            {
                EndLine();
                StartLine();
            }
            else if (spacePending && lineHasText) { line.Append(' '); lineLen++; }
            spacePending = false;
            lastWordAt = lineHasText ? line.Length : -1;
            lastWordLenBefore = lineLen;
            // parola più lunga della riga (indirizzi, frasi in cinese o giapponese): si spezza
            while (lineLen + ww > width && width - lineLen > 0 && ww > width - Ansi.Len(indent))
            {
                int take = Math.Max(1, Ansi.Fit(w, width - lineLen));
                Put(w.Substring(0, take), st);
                lineHasText = true;
                EndLine(); StartLine();
                w = w.Substring(take);
                ww = Ansi.Width(w);
            }
            Put(w, st);
            lineHasText = true;
        }

        void Put(string s, Style st)
        {
            string sgr = st.Sgr();
            if (sgr.Length > 0) line.Append(sgr).Append(s).Append(Ansi.Reset);
            else line.Append(s);
            lineLen += Ansi.Width(s);
        }

        void Text(string s)
        {
            if (preDepth > 0) { PreText(s); return; }
            s = s.Replace("­", "").Replace("​", "").Replace("‎", "").Replace("‏", "").Replace("﻿", "");
            if (s.Length == 0) return;
            int i = 0;
            if (char.IsWhiteSpace(s[0]) && s[0] != ' ') spacePending = true;
            while (i < s.Length)
            {
                while (i < s.Length && char.IsWhiteSpace(s[i]) && s[i] != ' ') { spacePending = true; i++; }
                int st = i;
                while (i < s.Length && !(char.IsWhiteSpace(s[i]) && s[i] != ' ')) i++;
                if (i > st) Word(s.Substring(st, i - st), Cur);
            }
        }

        void PreText(string s)
        {
            s = s.Replace("\r\n", "\n").Replace('\r', '\n').Replace("\t", "    ");
            var parts = s.Split('\n');
            for (int p = 0; p < parts.Length; p++)
            {
                if (p > 0) { if (!lineHasText) { StartLine(); lineHasText = true; } EndLine(); }
                string seg = parts[p];
                if (seg.Length == 0) continue;
                StartLine();
                while (seg.Length > 0)
                {
                    int avail = width - lineLen;
                    if (avail <= 0) { EndLine(); StartLine(); avail = width - lineLen; }
                    string take = Ansi.Width(seg) <= avail ? seg : seg.Substring(0, Math.Max(1, Ansi.Fit(seg, avail)));
                    Put(take, Cur);
                    lineHasText = true;
                    seg = seg.Substring(take.Length);
                }
            }
        }

        public void Finish()
        {
            Flush();
            while (page.Lines.Count > 0 && Ansi.Strip(page.Lines[page.Lines.Count - 1]).Trim().Length == 0) page.Lines.RemoveAt(page.Lines.Count - 1);
        }

        // ---------- pezzi usati dalla pagina dei risultati ----------

        public void Heading3Link(string text, string url)
        {
            Margin(0);
            int n = AddLink(url, text);
            var st = Cur.Clone(); st.Bold = true; st.Color = LinkColor;
            foreach (var w in text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) { Word(w, st); spacePending = true; }
            spacePending = false;
            Num(n);
            Flush();
        }

        public void DimLine(string text)
        {
            var st = Cur.Clone(); st.Dim = true;
            foreach (var w in text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) { Word(w, st); spacePending = true; }
            Flush();
        }

        public void Paragraph(string text)
        {
            Text(text);
            Flush();
        }

        // ---------- link ----------

        int AddLink(string href, string text)
        {
            string url = Resolve(href);
            if (url == null) return 0;
            var same = page.Links.FirstOrDefault(l => l.Url == url && l.Text == text);
            if (same != null) return same.N;
            var k = new LinceLink { N = page.Links.Count + 1, Url = url, Text = text };
            page.Links.Add(k);
            return k.N;
        }

        void Num(int n)
        {
            if (n <= 0 || NoNumbers) return;
            var st = new Style { Color = NumColor };
            // il numero resta attaccato alla parola prima
            string s = "[" + n + "]";
            StartLine();
            if (lineLen + s.Length > width && lineHasText)
            {
                // si porta a capo anche l'ultima parola, se non è la sola della riga
                string moved = "";
                if (lastWordAt > 0 && lastWordAt <= line.Length)
                {
                    moved = line.ToString(lastWordAt, line.Length - lastWordAt);
                    line.Length = lastWordAt;
                    lineLen = lastWordLenBefore;
                    while (line.Length > 0 && line[line.Length - 1] == ' ') { line.Length--; lineLen--; }
                }
                EndLine(); StartLine();
                if (moved.Length > 0) { line.Append(moved); lineLen += Ansi.Len(moved); lineHasText = true; }
            }
            Put(s, st);
            lineHasText = true;
            afterLink = true;
        }

        string Resolve(string href)
        {
            if (string.IsNullOrWhiteSpace(href)) return null;
            href = href.Trim();
            if (href.StartsWith("#") || href.StartsWith("javascript:", StringComparison.OrdinalIgnoreCase) || href.StartsWith("data:", StringComparison.OrdinalIgnoreCase)) return null;
            try
            {
                var u = baseUri != null ? new Uri(baseUri, href) : new Uri(href);
                string s = LincePage.Unwrap(u.AbsoluteUri);
                // da una pagina web niente link a file del computer o di altri computer (file://server/...): aprirli
                // manderebbe a quel server il nome utente e l'hash della password di Windows (NTLM)
                Uri w;
                if (baseUri != null && !baseUri.IsFile && (u.IsFile || u.IsUnc || (Uri.TryCreate(s, UriKind.Absolute, out w) && (w.IsFile || w.IsUnc)))) return null;
                // stesso documento con un'ancora: non serve un numero
                if (baseUri != null && u.Fragment.Length > 0 && u.GetLeftPart(UriPartial.Query) == baseUri.GetLeftPart(UriPartial.Query)) return null;
                return s;
            }
            catch { return null; }
        }

        // ---------- blocchi ----------

        static readonly HashSet<string> Skip = new HashSet<string> { "script", "style", "noscript", "template", "svg", "math", "iframe", "object", "embed", "canvas",
            "head", "title", "meta", "link", "button", "select", "textarea", "input", "dialog", "map", "audio", "video", "source", "picture" };
        static readonly HashSet<string> Chrome = new HashSet<string> { "nav", "aside", "footer" };
        static readonly string[] JunkClasses = { "sr-only", "visually-hidden", "screen-reader-text", "screenreader-only", "mw-editsection", "noprint", "skip-link", "cookie", "cookies" };

        bool Hidden(HNode n)
        {
            if (n.Get("hidden") != null) return true;
            if (n.Get("aria-hidden") == "true") return true;
            string st = n.Get("style");
            if (st != null)
            {
                string s = st.Replace(" ", "").ToLowerInvariant();
                if (s.Contains("display:none") || s.Contains("visibility:hidden")) return true;
            }
            foreach (var c in JunkClasses) if (n.HasClass(c)) return true;
            if (SkipChrome)
            {
                string role = n.Get("role");
                if (role == "navigation" || role == "banner" || role == "contentinfo" || role == "search" || role == "complementary") { SkippedChrome = true; return true; }
                if (Chrome.Contains(n.Tag)) { SkippedChrome = true; return true; }
                if (n.Tag == "header" && !n.Inside("article") && !n.Inside("main")) { SkippedChrome = true; return true; }
                if (n.Tag == "form" && (n.Get("role") == "search" || (n.Get("action") ?? "").Contains("search"))) { SkippedChrome = true; return true; }
                // menu a tendina, barre laterali, briciole di pane, finestre a comparsa: nascosti finché non si clicca
                string cls = n.Get("class");
                if (cls != null && n.Tag != "body" && n.Tag != "main" && n.Tag != "article")
                {
                    string lc = cls.ToLowerInvariant();
                    foreach (var part in ChromeClassParts)
                        if (lc.Contains(part)) { SkippedChrome = true; return true; }
                }
            }
            return false;
        }

        static readonly string[] ChromeClassParts = { "dropdown", "navbox", "sidebar", "breadcrumb", "toolbar", "popup", "modal", "advert", "cookie", "newsletter", "interlanguage" };

        public void Block(HNode n)
        {
            foreach (var k in n.Kids) Node(k);
        }

        void Node(HNode n)
        {
            if (n.IsText) { Text(n.Text); return; }
            string t = n.Tag;
            if (Skip.Contains(t) || Hidden(n)) return;
            switch (t)
            {
                case "br":
                    if (!lineHasText) { StartLine(); lineHasText = true; }
                    EndLine(); return;
                case "hr":
                    Margin(1); StartLine();
                    Put(new string('─', Math.Max(3, Math.Min(width - lineLen, 60))), new Style { Dim = true });
                    lineHasText = true; Margin(1); return;
                case "img":
                    {
                        string alt = HtmlDoc.Collapse(n.Get("alt") ?? "");
                        if (alt.Length == 0) return;
                        // l'immagine dentro un link che ha già del testo non si nomina
                        if (n.Inside("a")) return;
                        var st = Cur.Clone(); st.Dim = true;
                        bool first = true;
                        foreach (var w in ("[" + alt + "]").Split(' ')) { if (!first) spacePending = true; Word(w, st); first = false; }
                        return;
                    }
                case "a": Anchor(n); return;
                case "b": case "strong": Inline(n, s => s.Bold = true); return;
                case "i": case "em": case "cite": case "dfn": case "var": Inline(n, s => s.Italic = true); return;
                case "u": case "ins": Inline(n, s => s.Underline = true); return;
                case "s": case "del": case "strike": Inline(n, s => s.Dim = true); return;
                case "code": case "kbd": case "samp": case "tt": Inline(n, s => s.Color = CodeColor); return;
                case "mark": Inline(n, s => s.Color = "30;43"); return;
                case "sup":
                    // nei dati delle celle le note [1] non servono
                    if (NoNumbers && Regex.IsMatch(n.InnerText(), @"^\[[\w\s]{1,6}\]$")) return;
                    Inline(n, null); return;
                case "small": case "sub": Inline(n, null); return;
                case "q": Text("“"); Inline(n, null); Text("”"); return;
                case "h1": case "h2": case "h3": case "h4": case "h5": case "h6": Heading(n); return;
                case "p": Margin(1); Block(n); Margin(1); return;
                case "pre": Pre(n); return;
                case "blockquote": Quote(n); return;
                case "ul": case "ol": case "menu": List(n); return;
                case "li": ListItem(n, "• "); return;
                case "dl": Margin(1); Block(n); Margin(1); return;
                case "dt": Flush(); Inline(n, s => s.Bold = true); Flush(); return;
                case "dd": Indented(n, "    "); return;
                case "table": Table(n); return;
                case "figure": case "address": case "details": case "fieldset": Margin(1); Block(n); Margin(1); return;
                case "figcaption": case "caption": case "legend": case "summary": Flush(); Inline(n, s => s.Italic = true); Flush(); return;
                case "div": case "section": case "article": case "main": case "header": case "footer": case "nav": case "aside": case "form":
                case "center": case "body": case "html": case "tr": case "tbody": case "thead": case "tfoot": case "hgroup": case "search":
                    Flush(); Block(n); Flush(); return;
                case "td": case "th": Block(n); spacePending = true; return;
                default: Block(n); return;
            }
        }

        void Inline(HNode n, Action<Style> change)
        {
            var st = Cur.Clone();
            if (change != null) change(st);
            styles.Push(st);
            Block(n);
            styles.Pop();
        }

        void Anchor(HNode n)
        {
            string href = n.Get("href");
            string text = n.InnerText();
            if (text.Length == 0 && NoNumbers) return;   // nei dati delle celle le icone con link non servono
            if (text.Length == 0)
            {
                // link senza testo: l'immagine dentro (alt) o il titolo
                var img = n.Descendants().FirstOrDefault(x => x.Tag == "img" && !string.IsNullOrWhiteSpace(x.Get("alt")));
                text = img != null ? HtmlDoc.Collapse(img.Get("alt")) : HtmlDoc.Collapse(n.Get("title") ?? n.Get("aria-label") ?? "");
                int num = AddLink(href, text);
                if (num == 0 || text.Length == 0) return;
                var st0 = Cur.Clone(); st0.Color = LinkColor;
                bool first = true;
                inLink = true;
                foreach (var w in text.Split(' ')) { if (!first) spacePending = true; Word(w, st0); first = false; }
                inLink = false;
                Num(num);
                return;
            }
            int nr = AddLink(href, text);
            if (nr == 0) { Block(n); return; }
            bool was = inLink;
            inLink = true;
            Inline(n, s => s.Color = LinkColor);
            inLink = was;
            Num(nr);
        }

        void Heading(HNode n)
        {
            int level = n.Tag[1] - '0';
            Margin(1);
            int startCount = page.Lines.Count;
            Inline(n, s => { s.Bold = true; if (level == 1) s.Color = H1Color; else if (level == 2) s.Color = H2Color; });
            Flush();
            if (level <= 2 && page.Lines.Count > startCount)
            {
                int len = page.Lines.Skip(startCount).Max(l => Ansi.Len(l)) - Ansi.Len(indent);
                page.Lines.Add(indent + "\x1b[" + (level == 1 ? H1Color : H2Color) + "m" + new string(level == 1 ? '═' : '─', Math.Max(3, Math.Min(len, width - Ansi.Len(indent)))) + Ansi.Reset);
            }
            Margin(1);
        }

        void Pre(HNode n)
        {
            Margin(1);
            string old = indent;
            indent += "  ";
            preDepth++;
            Inline(n, s => s.Color = CodeColor);
            preDepth--;
            Flush();
            indent = old;
            Margin(1);
        }

        void Quote(HNode n)
        {
            Margin(1);
            string old = indent;
            indent += "\x1b[" + QuoteColor + "m│\x1b[0m ";
            Block(n);
            Flush();
            indent = old;
            Margin(1);
        }

        void Indented(HNode n, string add)
        {
            Flush();
            string old = indent;
            indent += add;
            Block(n);
            Flush();
            indent = old;
        }

        int listDepth;

        void List(HNode n)
        {
            if (listDepth == 0) Margin(1); else Flush();
            listDepth++;
            int num = 1;
            int s;
            if (n.Tag == "ol" && int.TryParse(n.Get("start"), out s)) num = s;
            string[] bullets = { "• ", "◦ ", "▪ " };
            foreach (var k in n.Kids)
            {
                if (k.Tag == "li")
                {
                    if (Hidden(k)) continue;
                    string mark = n.Tag == "ol" ? num + ". " : bullets[(listDepth - 1) % 3];
                    num++;
                    ListItem(k, mark);
                }
                else Node(k);
            }
            listDepth--;
            if (listDepth == 0) Margin(1); else Flush();
        }

        void ListItem(HNode n, string mark)
        {
            Flush();
            string old = indent;
            firstIndent = indent + mark;
            indent += new string(' ', mark.Length);
            Block(n);
            Flush();
            firstIndent = null;
            indent = old;
        }

        // ---------- tabelle ----------

        static IEnumerable<HNode> Rows(HNode table)
        {
            foreach (var k in table.Kids)
            {
                if (k.Tag == "tr") yield return k;
                else if (k.Tag == "thead" || k.Tag == "tbody" || k.Tag == "tfoot")
                    foreach (var r in k.Kids) if (r.Tag == "tr") yield return r;
            }
        }

        void Table(HNode n)
        {
            var rows = Rows(n).Where(r => !Hidden(r)).ToList();
            var cells = rows.Select(r => r.Kids.Where(c => (c.Tag == "td" || c.Tag == "th") && !Hidden(c)).ToList()).Where(c => c.Count > 0).ToList();
            bool layout = n.Get("role") == "presentation" || n.Descendants().Any(x => x.Tag == "table" || x.Tag == "pre" || x.Tag == "ul" || x.Tag == "ol" || x.Tag == "p" || x.Tag == "div" && x.Kids.Count > 3)
                          || cells.Count == 0 || cells.Max(c => c.Count) < 2;
            var caption = n.Kids.FirstOrDefault(x => x.Tag == "caption");
            if (layout)
            {
                Flush();
                if (caption != null) Node(caption);
                foreach (var r in rows) { Flush(); Block(r); Flush(); }
                Flush();
                return;
            }
            Margin(1);
            if (caption != null) Node(caption);
            // ogni cella come una riga di testo colorato; le righe con una sola cella piena (titoli di sezione) a parte
            var grid = new List<List<string>>();
            var plain = new List<List<string>>();   // lo stesso senza colori e numeri dei link: i dati della tabella
            var isHead = new List<bool>();
            var labeled = new List<bool>();   // la prima cella è un <th>: etichetta della riga
            // celle che occupano più righe (rowspan): colonna → (righe che restano, testo, testo semplice)
            var carry = new Dictionary<int, Tuple<int, string, string>>();
            var carried = new List<bool>();   // la riga ha celle che scendono da sopra
            for (int i = 0; i < cells.Count; i++)
            {
                bool got = false;
                var row = new List<string>();
                var prow = new List<string>();
                bool headRow = cells[i].All(c => c.Tag == "th") || (cells[i][0].Parent.Parent != null && cells[i][0].Parent.Parent.Tag == "thead");
                Action<int> fill = upTo =>
                {
                    // le celle delle righe sopra che scendono fin qui
                    while (row.Count < upTo || carry.ContainsKey(row.Count))
                    {
                        Tuple<int, string, string> t;
                        if (!carry.TryGetValue(row.Count, out t)) { if (row.Count >= upTo) break; row.Add(""); prow.Add(""); continue; }
                        row.Add(t.Item2); prow.Add(t.Item3);
                        got = true;
                        if (t.Item1 <= 1) carry.Remove(row.Count - 1); else carry[row.Count - 1] = Tuple.Create(t.Item1 - 1, t.Item2, t.Item3);
                    }
                };
                foreach (var c in cells[i])
                {
                    fill(0);
                    string txt = CellText(c), pl = CellPlain(c);
                    // celle uguali di fila (versioni per schermi piccoli e grandi): una sola
                    if (txt.Length > 0 && row.LastOrDefault(x => x.Length > 0) == txt) { txt = ""; pl = ""; }
                    int span, rs;
                    if (!int.TryParse(c.Get("colspan"), out span) || span < 1) span = 1;
                    if (!int.TryParse(c.Get("rowspan"), out rs) || rs < 1) rs = 1;
                    for (int k = 0; k < Math.Min(span, 20); k++)
                    {
                        // nelle intestazioni il nome vale per tutte le colonne che copre
                        string tx = k == 0 || headRow ? txt : "", px = k == 0 || headRow ? pl : "";
                        // a schermo la cella non si ripete nelle righe sotto (come in Lynx); nei dati sì
                        if (rs > 1) carry[row.Count] = Tuple.Create(Math.Min(rs, 1000) - 1, headRow ? tx : "", px);
                        row.Add(tx); prow.Add(px);
                    }
                }
                fill(carry.Count > 0 ? carry.Keys.Max() + 1 : 0);
                grid.Add(row);
                plain.Add(prow);
                isHead.Add(headRow);
                carried.Add(got);
                labeled.Add(cells[i][0].Tag == "th" && cells[i].Count > 1 && cells[i].Any(c => c.Tag == "td"));
            }
            // intestazione su più righe («Ultima versione» sopra «Numero» e «Data»): una riga sola
            for (int h = 0; h + 1 < grid.Count && isHead[h] && !labeled[h] && cells[h].Count > 1; )
            {
                if (!(isHead[h + 1] && !labeled[h + 1] && h + 2 < grid.Count)) break;
                int n2 = Math.Max(grid[h].Count, grid[h + 1].Count);
                for (int c = 0; c < n2; c++)
                {
                    string a1 = c < grid[h].Count ? grid[h][c] : "", a2 = c < grid[h + 1].Count ? grid[h + 1][c] : "";
                    string p1 = c < plain[h].Count ? plain[h][c] : "", p2 = c < plain[h + 1].Count ? plain[h + 1][c] : "";
                    if (c >= grid[h].Count) { grid[h].Add(""); plain[h].Add(""); }
                    if (p2.Length > 0 && p2 != p1) { grid[h][c] = (a1 + " " + a2).Trim(); plain[h][c] = (p1 + " " + p2).Trim(); }
                }
                grid.RemoveAt(h + 1); plain.RemoveAt(h + 1); isHead.RemoveAt(h + 1); labeled.RemoveAt(h + 1); cells.RemoveAt(h + 1); carried.RemoveAt(h + 1);
            }
            int cols = grid.Max(r => r.Count);
            foreach (var r in grid) while (r.Count < cols) r.Add("");
            foreach (var r in plain) while (r.Count < cols) r.Add("");
            // colonne vuote in tutte le righe (celle unite, celle doppie tolte): via
            for (int c = cols - 1; c >= 0 && cols > 1; c--)
                if (grid.All(r => Ansi.Strip(r[c]).Trim().Length == 0)) { foreach (var r in grid) r.RemoveAt(c); foreach (var r in plain) r.RemoveAt(c); cols--; }
            Func<List<string>, int> filled = r => r.Count(x => Ansi.Strip(x).Trim().Length > 0);
            var title = Enumerable.Range(0, grid.Count).Select(i => cols > 1 && cells[i].Count == 1 && !carried[i]).ToList();
            int first = title.IndexOf(false);
            bool hasHead = first >= 0 && isHead[first] && !labeled[first] && grid.Count > first + 1;
            var data = Enumerable.Range(0, grid.Count).Where(i => !title[i]).ToList();
            // i dati: le righe senza i titoli e senza l'intestazione, che dà i nomi delle colonne
            var dataRows = data.Where(i => !(hasHead && i == first)).ToList();
            int tableNo = 0;
            if (dataRows.Count > 0)
            {
                page.Tables.Add(TableParse.FromCells(hasHead ? plain[first] : new List<string>(), dataRows.Select(i => plain[i].ToArray()).ToList(), "html"));
                string name = caption != null ? caption.InnerText() : "";
                if (name.Length == 0 && title.Count > 0 && title[0]) name = Ansi.Strip(grid[0].FirstOrDefault(x => Ansi.Strip(x).Trim().Length > 0) ?? "").Trim();
                if (name.Length == 0 && hasHead) name = string.Join(" · ", plain[first].Where(x => x.Trim().Length > 0));
                page.TableNames.Add(name.Length > 70 ? name.Substring(0, 69) + "…" : name);
                tableNo = page.Tables.Count;
            }
            var w = new int[cols];
            for (int c = 0; c < cols; c++) w[c] = data.Count == 0 ? 0 : data.Max(i => Ansi.Len(grid[i][c]));
            int total = w.Sum() + 2 * (cols - 1) + Ansi.Len(indent);
            if (total <= width)
            {
                for (int i = 0; i < grid.Count; i++)
                {
                    if (title[i]) { TitleRow(grid[i]); continue; }
                    Flush();
                    if (started) for (int k = 0; k < pendingBlank; k++) page.Lines.Add("");
                    pendingBlank = 0;
                    var sb = new StringBuilder(indent);
                    bool head = hasHead && i == first;
                    for (int c = 0; c < cols; c++)
                    {
                        string cell = grid[i][c];
                        if (head || (labeled[i] && c == 0)) cell = "\x1b[1m" + cell + Ansi.Reset;
                        sb.Append(cell);
                        if (c < cols - 1) sb.Append(' ', w[c] - Ansi.Len(grid[i][c]) + 2);
                    }
                    page.Lines.Add(sb.ToString().TrimEnd());
                    started = true;
                    if (head) page.Lines.Add(indent + "\x1b[2m" + string.Join("  ", w.Select(x => new string('-', Math.Max(1, x)))) + Ansi.Reset);
                }
            }
            else
            {
                // troppo larga. Con l'intestazione: «Intestazione: valore», una riga per cella, righe separate da una riga vuota.
                // Senza: «etichetta: valori» se la riga comincia con un <th>, altrimenti le celle separate da « · »
                var head = hasHead ? grid[first] : null;
                bool firstRow = true;
                for (int i = 0; i < grid.Count; i++)
                {
                    if (hasHead && i == first) continue;
                    if (title[i]) { Margin(1); TitleRow(grid[i]); continue; }
                    if (head != null)
                    {
                        if (!firstRow) Margin(1);
                        for (int c = 0; c < cols; c++)
                        {
                            string v = grid[i][c];
                            if (Ansi.Strip(v).Trim().Length == 0) continue;
                            string label = Ansi.Strip(head[c]).Trim();
                            Field(label.Length > 0 ? label : null, v);
                        }
                    }
                    else
                    {
                        var vals = grid[i].Where(x => Ansi.Strip(x).Trim().Length > 0).ToList();
                        if (labeled[i] && vals.Count > 1) Field(Ansi.Strip(vals[0]).Trim(), string.Join(" \x1b[2m·\x1b[0m ", vals.Skip(1)));
                        else Field(null, string.Join(" \x1b[2m·\x1b[0m ", vals));
                    }
                    firstRow = false;
                }
            }
            // sotto le tabelle con almeno 3 righe: come aprirla nella finestra della tabella
            if (tableNo > 0 && dataRows.Count >= 3)
            {
                Flush();
                pendingBlank = 0;
                page.Lines.Add(indent + "\x1b[2m⊞ " + L.F("tabella {0}, {1} righe: «tab {0}» la apre nella finestra della tabella", "table {0}, {1} rows: “tab {0}” opens it in the table window", tableNo, dataRows.Count) + Ansi.Reset);
            }
            Margin(1);
        }

        // Una riga di tabella con una sola cella piena: un titolo in grassetto
        void TitleRow(List<string> row)
        {
            string v = row.FirstOrDefault(x => Ansi.Strip(x).Trim().Length > 0);
            if (v == null) return;
            Flush();
            AppendStyled("\x1b[1m" + Ansi.Strip(v).Trim() + Ansi.Reset);
            Flush();
        }

        // «Etichetta: valore» (o solo il valore), con le righe successive rientrate
        void Field(string label, string value)
        {
            Flush();
            string old = indent;
            if (label != null)
            {
                firstIndent = indent + "\x1b[1m" + label + ":\x1b[0m ";
                indent += "  ";
            }
            AppendStyled(value);
            Flush();
            firstIndent = null;
            indent = old;
        }

        // Il testo colorato di una cella, su una riga sola (i link prendono il loro numero)
        string CellText(HNode cell)
        {
            var sub = new LincePage { Url = page.Url };
            sub.Links.AddRange(page.Links);
            var r = new Renderer(sub, baseUri, 100000) { SkipChrome = SkipChrome };
            r.Block(cell);
            r.Finish();
            foreach (var l in sub.Links.Skip(page.Links.Count).ToList()) page.Links.Add(l);
            return string.Join(" ", sub.Lines.Select(l => l.Trim()).Where(l => Ansi.Strip(l).Length > 0));
        }

        // Il testo di una cella senza colori né numeri dei link, su una riga sola
        string CellPlain(HNode cell)
        {
            var sub = new LincePage { Url = page.Url };
            var r = new Renderer(sub, baseUri, 100000) { SkipChrome = SkipChrome, NoNumbers = true };
            r.Block(cell);
            r.Finish();
            return HtmlDoc.Collapse(string.Join(" ", sub.Lines.Select(Ansi.Strip)));
        }

        // Aggiunge testo già colorato, spezzandolo sugli spazi (i colori di ogni parola restano)
        void AppendStyled(string s)
        {
            var parts = Regex.Split(s, "( )");
            string carry = "";   // colore aperto e non ancora chiuso
            foreach (var p in parts)
            {
                if (p == " ") { spacePending = true; continue; }
                if (p.Length == 0) continue;
                string word = carry + p;
                var opens = Regex.Matches(p, "\x1b\\[([0-9;]*)m");
                if (opens.Count > 0)
                {
                    var last = opens[opens.Count - 1];
                    carry = last.Groups[1].Value == "0" || last.Groups[1].Value == "" ? "" : last.Value;
                }
                RawWord(word + (carry.Length > 0 ? Ansi.Reset : ""));
            }
        }

        void RawWord(string w)
        {
            int len = Ansi.Len(w);
            StartLine();
            if (lineHasText && lineLen + (spacePending ? 1 : 0) + len > width) { EndLine(); StartLine(); }
            else if (spacePending && lineHasText) { line.Append(' '); lineLen++; }
            spacePending = false;
            line.Append(w);
            lineLen += len;
            lineHasText = true;
        }
    }
}

namespace CorbolPrompt
{
    // Un blocco di dati nascosto nella pagina: il JSON che le pagine fatte in JavaScript si portano dietro
    class PageData
    {
        public string Kind;    // "ld+json" (schema.org), "next" (__NEXT_DATA__), "json" (altro <script type=application/json>), "state" (window.__X__ = {...})
        public string Name;    // il tipo schema.org, l'id dello script o il nome della variabile; "" se non c'è
        public string Json;    // il testo JSON
        public object Value;   // letto con JavaScriptSerializer: Dictionary<string, object>, object[], string, numeri, bool, null
    }

    // I dati nascosti delle pagine fatte in JavaScript, senza eseguire niente: si leggono gli <script> che contengono JSON
    static class LinceData
    {
        static readonly JavaScriptSerializer Ser = new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 200 };
        const int MaxJson = 8 * 1024 * 1024;

        // window.__X__ = ..., self.__X = ..., window["__X__"] = ...
        static readonly Regex StateRx = new Regex(@"(?:\b(?:window|self|globalThis)\s*(?:\.\s*([A-Za-z_$][\w$]*)|\[\s*[""']([A-Za-z_$][\w$]*)[""']\s*\]))\s*=(?!=)\s*", RegexOptions.Compiled);

        public static List<PageData> Extract(HNode doc)
        {
            var list = new List<PageData>();
            foreach (var s in doc.Descendants().Where(x => x.Tag == "script"))
            {
                string raw = s.Kids.Count > 0 && s.Kids[0].IsText ? s.Kids[0].Text : "";
                if (raw.Length < 2 || raw.Length > MaxJson) continue;
                string type = (s.Get("type") ?? "").Trim().ToLowerInvariant();
                string id = s.Get("id") ?? "";
                if (type == "application/ld+json") Add(list, "ld+json", "", Unwrap(raw));
                else if (type == "application/json" || type.EndsWith("+json"))
                    Add(list, id == "__NEXT_DATA__" ? "next" : "json", id, Unwrap(raw));
                else if (type == "" || type.Contains("javascript") || type == "module")
                    foreach (Match m in StateRx.Matches(raw))
                    {
                        string name = m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value;
                        string json = Literal(raw, m.Index + m.Length);
                        if (json != null) Add(list, "state", name, json);
                    }
            }
            return list;
        }

        // I commenti <!-- --> e //<![CDATA[ attorno al JSON
        static string Unwrap(string raw)
        {
            string t = raw.Trim();
            if (t.StartsWith("<!--")) t = t.Substring(4);
            if (t.EndsWith("-->")) t = t.Substring(0, t.Length - 3);
            t = Regex.Replace(t, @"^\s*(?://\s*)?<!\[CDATA\[|(?://\s*)?\]\]>\s*$", "");
            return t.Trim();
        }

        static void Add(List<PageData> list, string kind, string name, string json)
        {
            if (list.Any(x => x.Json == json)) return;
            var d = Parse(json, kind, name);
            if (d != null) list.Add(d);
        }

        // Un blocco di dati da un testo JSON; null se non è JSON vero o è vuoto
        public static PageData Parse(string json, string kind, string name)
        {
            if (json.Length < 2 || json.Length > MaxJson || (json[0] != '{' && json[0] != '[')) return null;
            if (!Strict(json)) return null;
            object v;
            try { v = Ser.DeserializeObject(json); } catch { return null; }
            if (Empty(v)) return null;
            if (kind == "ld+json") name = SchemaType(v);
            return new PageData { Kind = kind, Name = name ?? "", Json = json, Value = v };
        }

        // JSON vero, come lo vuole json-parse del Lisp (JavaScriptSerializer accetta anche {a:1} e 'x')
        static bool Strict(string s)
        {
            int i = 0;
            if (!StrictValue(s, ref i, 0)) return false;
            StrictSpace(s, ref i);
            return i == s.Length;
        }

        static void StrictSpace(string s, ref int i) { while (i < s.Length && (s[i] == ' ' || s[i] == '\t' || s[i] == '\n' || s[i] == '\r' || s[i] == '\uFEFF')) i++; }

        static bool StrictValue(string s, ref int i, int depth)
        {
            StrictSpace(s, ref i);
            if (i >= s.Length || depth > 200) return false;
            char c = s[i];
            if (c == '{' || c == '[')
            {
                char end = c == '{' ? '}' : ']';
                i++;
                StrictSpace(s, ref i);
                if (i < s.Length && s[i] == end) { i++; return true; }
                while (true)
                {
                    if (c == '{')
                    {
                        StrictSpace(s, ref i);
                        if (i >= s.Length || s[i] != '"' || !StrictString(s, ref i)) return false;
                        StrictSpace(s, ref i);
                        if (i >= s.Length || s[i] != ':') return false;
                        i++;
                    }
                    if (!StrictValue(s, ref i, depth + 1)) return false;
                    StrictSpace(s, ref i);
                    if (i >= s.Length) return false;
                    if (s[i] == ',') { i++; continue; }
                    if (s[i] == end) { i++; return true; }
                    return false;
                }
            }
            if (c == '"') return StrictString(s, ref i);
            foreach (var w in new[] { "true", "false", "null" })
                if (string.CompareOrdinal(s, i, w, 0, w.Length) == 0) { i += w.Length; return true; }
            var m = NumRx.Match(s, i);
            if (!m.Success || m.Index != i) return false;
            i += m.Length;
            return true;
        }

        static readonly Regex NumRx = new Regex(@"\G-?(?:0|[1-9]\d*)(?:\.\d+)?(?:[eE][+-]?\d+)?", RegexOptions.Compiled);

        static bool StrictString(string s, ref int i)
        {
            for (i++; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '"') { i++; return true; }
                if (c < ' ') return false;
                if (c == '\\') i++;
            }
            return false;
        }

        static string SchemaType(object v)
        {
            var d = v as Dictionary<string, object>;
            if (d != null)
            {
                object t;
                if (d.TryGetValue("@type", out t)) return t is object[] ? string.Join(", ", ((object[])t).Select(x => Convert.ToString(x, CultureInfo.InvariantCulture))) : Convert.ToString(t, CultureInfo.InvariantCulture);
                if (d.TryGetValue("@graph", out t)) return SchemaType(t);
                return "";
            }
            var a = v as object[];
            if (a != null) return string.Join(", ", a.Select(SchemaType).Where(x => x.Length > 0).Distinct().Take(6));
            return "";
        }

        // Dopo "window.__X__ =": un oggetto o un array letterale, oppure JSON.parse("...") con una stringa.
        // Restituisce il testo JSON, o null se non è JSON (funzioni, undefined, chiavi senza virgolette...).
        static string Literal(string js, int i)
        {
            if (i >= js.Length) return null;
            if (js[i] == '{' || js[i] == '[')
            {
                int e = MatchEnd(js, i);
                return e < 0 ? null : js.Substring(i, e - i + 1);
            }
            var m = Regex.Match(js.Substring(i, Math.Min(40, js.Length - i)), @"^JSON\.parse\(\s*");
            if (!m.Success) return null;
            int q = i + m.Length;
            if (q >= js.Length || (js[q] != '"' && js[q] != '\'' && js[q] != '`')) return null;
            var sb = new StringBuilder();
            int k = JsString(js, q, sb);
            return k < 0 ? null : sb.ToString().Trim();
        }

        // La parentesi che chiude quella in js[i], saltando le stringhe; -1 se non c'è
        static int MatchEnd(string js, int i)
        {
            int depth = 0;
            for (int k = i; k < js.Length; k++)
            {
                char c = js[k];
                if (c == '"' || c == '\'' || c == '`')
                {
                    char q = c;
                    for (k++; k < js.Length && js[k] != q; k++) if (js[k] == '\\') k++;
                    continue;
                }
                if (c == '{' || c == '[') depth++;
                else if (c == '}' || c == ']') { if (--depth == 0) return k; }
            }
            return -1;
        }

        // Una stringa JavaScript che comincia in js[q]: il valore va in sb; restituisce la posizione dopo la virgoletta finale, -1 se non finisce
        static int JsString(string js, int q, StringBuilder sb)
        {
            char quote = js[q];
            for (int k = q + 1; k < js.Length; k++)
            {
                char c = js[k];
                if (c == quote) return k + 1;
                if (c != '\\') { sb.Append(c); continue; }
                if (++k >= js.Length) return -1;
                char e = js[k];
                switch (e)
                {
                    case 'n': sb.Append('\n'); break;
                    case 't': sb.Append('\t'); break;
                    case 'r': sb.Append('\r'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case '0': sb.Append('\0'); break;
                    case 'x':
                        if (k + 2 >= js.Length) return -1;
                        sb.Append((char)Convert.ToInt32(js.Substring(k + 1, 2), 16)); k += 2; break;
                    case 'u':
                        if (k + 4 >= js.Length) return -1;
                        sb.Append((char)Convert.ToInt32(js.Substring(k + 1, 4), 16)); k += 4; break;
                    case '\n': break;
                    default: sb.Append(e); break;
                }
            }
            return -1;
        }

        // Pagina fatta in JavaScript: il <body> ha pochissimo testo e ci sono degli script, oppure c'è il «contenitore» vuoto di React, Vue...
        public static bool LooksJs(HNode doc)
        {
            var body = doc.Find("body") ?? doc;
            int text = TextLength(body, 0);
            bool scripts = doc.Descendants().Any(x => x.Tag == "script" && (x.Get("src") != null || (x.Kids.Count > 0 && x.Kids[0].IsText && x.Kids[0].Text.Length > 200)));
            if (!scripts) return false;
            if (text < 200) return true;
            var mount = body.Descendants().FirstOrDefault(x => x.Tag == "div" && Mounts.Contains(x.Get("id") ?? ""));
            return mount != null && TextLength(mount, 0) < 50 && text < 1500;
        }

        static readonly HashSet<string> Mounts = new HashSet<string> { "root", "app", "__next", "__nuxt", "___gatsby", "svelte", "main-app", "application" };

        static int TextLength(HNode n, int depth)
        {
            int len = 0;
            foreach (var k in n.Kids)
            {
                if (k.IsText) { len += k.Text.Trim().Length; continue; }
                if (k.Tag == "script" || k.Tag == "style" || k.Tag == "noscript" || k.Tag == "template" || depth > 400) continue;
                len += TextLength(k, depth + 1);
            }
            return len;
        }

        static bool Empty(object v)
        {
            if (v == null) return true;
            var d = v as Dictionary<string, object>;
            if (d != null) return d.Count == 0;
            var a = v as object[];
            if (a != null) return a.Length == 0;
            return v is string && ((string)v).Length == 0;
        }

        // Per l'IA, in inglese: com'è fatta la pagina dal punto di vista dei dati (pagina JavaScript, blocchi di dati
        // con la loro forma e le chiavi come le dà il Lisp, sorgenti dei dati). Il campione del primo elemento è
        // contenuto del web: lo segna chi chiama, mettendolo tra i marcatori della pagina. "" se non c'è niente da dire.
        public static string Describe(LincePage p, IList<ApiRef> api, int room)
        {
            var sb = new StringBuilder();
            if (p.LooksJs) sb.Append("The page is built by JavaScript: its HTML has little or no text, the content comes from the data below.\n");
            if (p.Data.Count > 0)
            {
                sb.Append("Hidden data in the page's scripts: (web-data \"").Append(p.Url).Append("\") returns one (:kind :name :data) row per block, in this order; ")
                  .Append("for the page the user is reading also (getf (sent-page) :data). JSON keys become kebab-case keywords (pageProps -> :page-props, @type -> :type, price_EUR -> :price-eur); objects are plists, arrays are lists.\n");
                for (int i = 0; i < p.Data.Count && sb.Length < room; i++)
                {
                    var d = p.Data[i];
                    sb.Append("block ").Append(i + 1).Append(" (nth ").Append(i).Append("): kind ").Append(d.Kind).Append(d.Name.Length > 0 ? ", name " + d.Name : "")
                      .Append(", ").Append(d.Json.Length).Append(" characters\n");
                    var top = d.Value as Dictionary<string, object>;
                    if (top != null) sb.Append("  top keys: ").Append(string.Join(" ", top.Keys.Take(30).Select(k => ":" + Interp.KebabCase(k)))).Append('\n');
                    var paths = new List<string>();
                    Shapes(d.Value, "", paths, 0);
                    foreach (var line in paths.Take(25))
                    {
                        if (sb.Length > room) break;
                        sb.Append("  ").Append(line).Append('\n');
                    }
                }
            }
            if (api != null && api.Count > 0)
            {
                sb.Append("Data sources: addresses written in the page's JavaScript (found by (web-api \"").Append(p.Url).Append("\"); not checked, some want parameters or a login; read one with (http-json \"address\")):\n");
                foreach (var r in api.Take(30))
                {
                    if (sb.Length > room) break;
                    sb.Append("  ").Append(r.Url).Append(" — ").Append(r.Kind).Append(", in ").Append(r.From).Append('\n');
                }
            }
            else if (p.Scripts.Count > 0 && p.Api == null && (p.LooksJs || p.Data.Count == 0))
                sb.Append("Data sources: not searched yet; (web-api \"").Append(p.Url).Append("\") finds the addresses the page's JavaScript calls.\n");
            return sb.ToString();
        }

        // Le liste di oggetti dentro un dato: percorso (con le chiavi del Lisp), quanti elementi, chiavi del primo, un campione
        static void Shapes(object v, string path, List<string> into, int depth)
        {
            if (depth > 12 || into.Count >= 25) return;
            var d = v as Dictionary<string, object>;
            if (d != null)
            {
                foreach (var kv in d) Shapes(kv.Value, path + " :" + Interp.KebabCase(kv.Key), into, depth + 1);
                return;
            }
            var a = v as object[];
            if (a == null || a.Length == 0) return;
            var first = a.FirstOrDefault(x => x is Dictionary<string, object>) as Dictionary<string, object>;
            if (first != null)
            {
                string sample = Ser.Serialize(first);
                if (sample.Length > 300) sample = sample.Substring(0, 299) + "…";
                into.Add("path" + (path.Length > 0 ? path : " (the data itself)") + " -> list of " + a.Length + " objects with keys " + string.Join(" ", first.Keys.Take(20).Select(k => ":" + Interp.KebabCase(k)))
                    + "; first: " + sample);
                Shapes(first, path + " [each]", into, depth + 1);
            }
            else if (a[0] is object[]) Shapes(a[0], path + " [each]", into, depth + 1);
        }

        // Da dove cominciare a mostrare: di __NEXT_DATA__ interessa props.pageProps (il resto è il motore di Next.js)
        public static object ShownValue(PageData d, out string from)
        {
            from = null;
            if (d.Kind == "next")
            {
                var root = d.Value as Dictionary<string, object>;
                object props, pp;
                if (root != null && root.TryGetValue("props", out props) && props is Dictionary<string, object>
                    && ((Dictionary<string, object>)props).TryGetValue("pageProps", out pp) && !Empty(pp)) { from = "props.pageProps"; return pp; }
            }
            return d.Value;
        }

        public static string Title(PageData d)
        {
            string kind = d.Kind == "ld+json" ? "schema.org" : d.Kind == "next" ? "Next.js" : d.Kind == "state" ? L.T("variabile", "variable") : "JSON";
            return d.Name.Length > 0 ? kind + " · " + d.Name : kind;
        }

        // Il dato come righe leggibili, stile YAML: «chiave: valore», gli oggetti dentro rientrati, le liste con «- ».
        // Si saltano i valori vuoti e le chiavi tecniche; le stringhe lunghe si accorciano. Al massimo max righe.
        public static List<string> Show(object v, int width, int max, out bool cut)
        {
            var lines = new List<string>();
            bool full = false;
            Write(v, "", lines, Math.Max(30, width), max, ref full, 0);
            cut = full;
            return lines;
        }

        const string Dash = "\x1b[90m-\x1b[0m";
        static readonly HashSet<string> Noise = new HashSet<string> { "@context", "__typename" };

        static void Write(object v, string indent, List<string> lines, int width, int max, ref bool full, int depth)
        {
            var d = v as Dictionary<string, object>;
            var a = v as object[];
            if (d != null)
            {
                foreach (var kv in d)
                {
                    if (Noise.Contains(kv.Key) || Empty(kv.Value)) continue;
                    if (!Item(indent, "\x1b[36m" + HtmlDoc.Clean(kv.Key) + ":\x1b[0m", kv.Value, lines, width, max, ref full, depth)) return;
                }
                return;
            }
            if (a != null)
            {
                foreach (var x in a)
                {
                    if (Empty(x)) continue;
                    if (!Item(indent, Dash, x, lines, width, max, ref full, depth)) return;
                }
                return;
            }
            Line(indent + Scalar(v, width - indent.Length), lines, max, ref full);
        }

        // Una voce: «chiave: valore» sulla stessa riga se il valore è semplice, altrimenti il valore sotto, rientrato
        static bool Item(string indent, string label, object v, List<string> lines, int width, int max, ref bool full, int depth)
        {
            if (full) return false;
            int labelLen = Ansi.Strip(label).Length + 1;
            if (!(v is Dictionary<string, object>) && !(v is object[]))
                return Line(indent + label + " " + Scalar(v, width - indent.Length - labelLen), lines, max, ref full);
            var a = v as object[];
            if (a != null && a.All(x => x == null || (!(x is Dictionary<string, object>) && !(x is object[]))))
            {
                string joined = string.Join(", ", a.Where(x => !Empty(x)).Select(x => Scalar(x, 80)));
                if (indent.Length + labelLen + Ansi.Strip(joined).Length <= width) return Line(indent + label + " " + joined, lines, max, ref full);
            }
            if (depth >= 14) return Line(indent + label + " \x1b[90m…\x1b[0m", lines, max, ref full);
            if (label == Dash)
            {
                // voce di una lista: il primo campo sulla riga del trattino («- nome: Lampada»)
                int at = lines.Count;
                Write(v, indent + "  ", lines, width, max, ref full, depth + 1);
                if (lines.Count > at) lines[at] = indent + label + " " + lines[at].Substring(indent.Length + 2);
                return !full;
            }
            if (!Line(indent + label, lines, max, ref full)) return false;
            Write(v, indent + "  ", lines, width, max, ref full, depth + 1);
            return !full;
        }

        static bool Line(string s, List<string> lines, int max, ref bool full)
        {
            if (lines.Count >= max) { full = true; return false; }
            lines.Add(s);
            return true;
        }

        static string Scalar(object v, int room)
        {
            if (v == null) return "";
            if (v is bool) return (bool)v ? "true" : "false";
            if (v is string)
            {
                string s = Regex.Replace(HtmlDoc.Clean((string)v), @"\s+", " ").Trim();
                int lim = Math.Max(40, room);
                return s.Length > lim ? s.Substring(0, lim - 1) + "…" : s;
            }
            return Convert.ToString(v, CultureInfo.InvariantCulture);
        }
    }
}

namespace CorbolPrompt
{
    // Una sorgente dei dati: un indirizzo che il JavaScript della pagina chiama per avere i dati
    class ApiRef
    {
        public string Url;
        public string Kind;    // "api", "graphql", "json", "wp-json"
        public string From;    // dove si è trovato: "page" o il nome dello script
    }

    // Le sorgenti dei dati delle pagine fatte in JavaScript: gli indirizzi scritti negli script (fetch("/api/..."),
    // "/graphql", "...json") e nei <link> dell'HTML. Non si esegue niente: si leggono i testi degli script.
    static class LinceApi
    {
        public const int MaxScripts = 10;
        const int MaxRefs = 150;

        // una stringa tra virgolette che sembra un indirizzo
        static readonly Regex QuotedRx = new Regex(@"[""'`]((?:https?:)?//[^""'`\s<>]{3,300}|/[A-Za-z0-9_\-.~%]?[^""'`\s<>]{0,300}|[A-Za-z0-9_\-.]{1,60}/[^""'`\s<>]{1,300})[""'`]", RegexOptions.Compiled);
        static readonly Regex ApiRx = new Regex(@"(^|/)(api|apis|graphql|gql|wp-json|rest|ajax|v[1-9])(/|$|\?)|\.json($|\?)|[?&](format|output)=json", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        static readonly Regex StaticRx = new Regex(@"\.(js|mjs|css|png|jpe?g|gif|svg|webp|avif|ico|woff2?|ttf|eot|mp4|webm|mp3|map|html?)($|\?)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        static readonly string[] Trackers = { "google-analytics", "googletagmanager", "doubleclick", "facebook.", "sentry", "hotjar", "segment.", "newrelic", "nr-data", "datadoghq", "clarity.ms", "/collect", "amplitude", "mixpanel", "optimizely", "schema.", "w3.org", "example.com", "example.org", "example.net", "%s", "%25s", "%d" };

        // All'apertura della pagina: gli script esterni dello stesso sito e le sorgenti già scritte nella pagina
        public static void FromHtml(HNode doc, Uri baseUri, LincePage page)
        {
            if (baseUri == null) return;
            foreach (var n in doc.Descendants())
            {
                if (n.Tag == "script")
                {
                    string src = n.Get("src");
                    if (!string.IsNullOrEmpty(src))
                    {
                        Uri u;
                        if (Uri.TryCreate(baseUri, src.Trim(), out u) && SameSite(u, baseUri) && !page.Scripts.Contains(u.AbsoluteUri)) page.Scripts.Add(u.AbsoluteUri);
                    }
                    else if (n.Kids.Count > 0 && n.Kids[0].IsText) Scan(n.Kids[0].Text, baseUri, "page", page.InlineApi);
                }
                else if (n.Tag == "link")
                {
                    string type = (n.Get("type") ?? "").ToLowerInvariant(), rel = (n.Get("rel") ?? "").ToLowerInvariant(), href = n.Get("href");
                    if (string.IsNullOrEmpty(href)) continue;
                    if (type.Contains("json") || (rel.Contains("preload") && (n.Get("as") ?? "") == "fetch")) AddRef(href, baseUri, "page", page.InlineApi, true);
                }
            }
        }

        // Tutte le sorgenti: quelle della pagina più quelle degli script esterni (al massimo MaxScripts, scaricati con get).
        // progress riceve il nome di ogni script; stop dice se fermarsi. Il risultato resta in page.Api.
        public static List<ApiRef> Find(LincePage page, Func<string, LinceFetch> get, Action<string> progress, Func<bool> stop)
        {
            if (page.Api != null) return page.Api;
            var list = new List<ApiRef>(page.InlineApi);
            Uri baseUri;
            if (!Uri.TryCreate(page.Url, UriKind.Absolute, out baseUri)) return list;
            foreach (var src in page.Scripts.Take(MaxScripts))
            {
                if (stop != null && stop()) return list;
                string name = ScriptName(src);
                if (progress != null) progress(name);
                var f = get(src);
                if (f == null || f.Cancelled) return list;
                if (f.Text == null || f.Error != null) continue;
                Scan(f.Text, baseUri, name, list);
            }
            page.Api = list;
            return list;
        }

        public static string ScriptName(string src)
        {
            try { var u = new Uri(src); string n = u.Segments.Length > 0 ? Uri.UnescapeDataString(u.Segments[u.Segments.Length - 1]) : u.Host; return n.Length > 0 && n != "/" ? n : u.Host; }
            catch { return src; }
        }

        // Le stringhe di un testo JavaScript che sembrano sorgenti di dati
        public static void Scan(string js, Uri baseUri, string from, List<ApiRef> into)
        {
            foreach (Match m in QuotedRx.Matches(js))
            {
                if (into.Count >= MaxRefs) return;
                AddRef(m.Groups[1].Value, baseUri, from, into, false);
            }
        }

        static void AddRef(string s, Uri baseUri, string from, List<ApiRef> into, bool sure)
        {
            if (s.Contains("${") || s.Contains("{") || s.Contains("\\") || s.Contains("*") || s.StartsWith("//www.w3.org")) return;
            if (!sure && (!ApiRx.IsMatch(s) || StaticRx.IsMatch(s))) return;
            string low = s.ToLowerInvariant();
            if (Trackers.Any(t => low.Contains(t))) return;
            Uri u;
            if (!Uri.TryCreate(baseUri, s, out u) || (u.Scheme != "http" && u.Scheme != "https" && !(u.IsFile && baseUri.IsFile))) return;
            string url = u.AbsoluteUri;
            if (u.AbsolutePath.Length <= 1 && u.Query.Length == 0) return;
            if (into.Any(x => x.Url == url)) return;
            into.Add(new ApiRef { Url = url, Kind = KindOf(low), From = from });
        }

        static string KindOf(string low)
        {
            if (low.Contains("graphql") || Regex.IsMatch(low, @"(^|/)gql(/|$|\?)")) return "graphql";
            if (low.Contains("wp-json")) return "wp-json";
            if (Regex.IsMatch(low, @"\.json($|\?)|[?&](format|output)=json")) return "json";
            return "api";
        }

        // Stesso sito: lo stesso host o lo stesso dominio (www.esempio.it e static.esempio.it)
        public static bool SameSite(Uri u, Uri page)
        {
            if (u.Scheme != "http" && u.Scheme != "https" && !u.IsFile) return false;
            if (string.Equals(u.Host, page.Host, StringComparison.OrdinalIgnoreCase)) return true;
            return Domain(u.Host) == Domain(page.Host);
        }

        static string Domain(string host)
        {
            var p = host.ToLowerInvariant().Split('.');
            if (p.Length <= 2) return host.ToLowerInvariant();
            // co.uk, com.au...: tre parti
            int take = p[p.Length - 2].Length <= 3 && p[p.Length - 1].Length == 2 && (p[p.Length - 2] == "co" || p[p.Length - 2] == "com" || p[p.Length - 2] == "org" || p[p.Length - 2] == "net" || p[p.Length - 2] == "gov" || p[p.Length - 2] == "ac") ? 3 : 2;
            return string.Join(".", p.Skip(p.Length - take));
        }
    }
}
