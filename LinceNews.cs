// Il giornale di WebLince: le notizie dai feed (RSS e Atom) delle testate scelte dall'utente, divise per sezione.
// - NewsList: l'elenco delle testate, un file di testo che si può modificare a mano (giornale.txt);
// - NewsFeed: legge un feed e ne fa notizie (titolo, indirizzo, sommario, ora);
// - LinceSession: i comandi «giornale tutto», «giornale solo <sezione>», «testate», «testate aggiungi», «testate togli».
// La scelta delle notizie con l'IA («giornale» da solo) è in LinceEdition.cs.
// Quello che arriva dai feed è testo del web: si pulisce (HtmlDoc.Clean) e si mostra sempre come testo, mai come HTML.
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Xml;

namespace CorbolPrompt
{
    class NewsSource
    {
        public string Section, Name, Url;
        public int Days = 1;       // quanto indietro guardare: chi pubblica poco ha bisogno di più giorni
    }

    class NewsItem
    {
        public string Title = "", Url = "", Summary = "";
        public DateTime When = DateTime.MinValue;               // ora locale; MinValue = il feed non la dice
        public NewsSource Source;
        public readonly List<string> Also = new List<string>();   // altre testate con la stessa notizia
    }

    // ---------- l'elenco delle testate ----------

    static class NewsList
    {
        // [Sezione], poi una testata per riga: nome | indirizzo del feed | giorni
        public static List<NewsSource> Parse(string text)
        {
            var list = new List<NewsSource>();
            string section = L.T("Altre notizie", "Other news");
            foreach (var raw in (text ?? "").Replace("\r\n", "\n").Split('\n'))
            {
                string s = HtmlDoc.Clean(raw).Trim('\uFEFF', ' ', '\t');
                if (s.Length == 0 || s[0] == '#') continue;
                if (s[0] == '[' && s.EndsWith("]")) { section = s.Substring(1, s.Length - 2).Trim(); continue; }
                var src = ParseLine(s);
                if (src != null) { src.Section = section; list.Add(src); }
            }
            return list;
        }

        static NewsSource ParseLine(string s)
        {
            var p = s.Split('|').Select(x => x.Trim()).ToArray();
            if (p.Length < 2 || p[0].StartsWith("#") || !IsWeb(p[1])) return null;
            int days;
            if (p.Length < 3 || !int.TryParse(p[2], out days)) days = 1;
            return new NewsSource { Name = p[0], Url = p[1], Days = Math.Max(1, Math.Min(60, days)) };
        }

        public static bool IsWeb(string url)
        {
            Uri u;
            return Uri.TryCreate(url, UriKind.Absolute, out u) && (u.Scheme == "http" || u.Scheme == "https");
        }

        static string Line(NewsSource s) { return s.Name + " | " + s.Url + " | " + s.Days; }

        // Aggiunge una testata in fondo alla sua sezione (creandola se manca); il resto del file, commenti compresi, non cambia
        public static string Add(string text, NewsSource s)
        {
            var lines = text.Replace("\r\n", "\n").TrimEnd('\n').Split('\n').ToList();
            int at = -1;
            bool inside = false;
            for (int i = 0; i < lines.Count; i++)
            {
                string t = lines[i].Trim();
                if (t.StartsWith("[") && t.EndsWith("]")) inside = t.Substring(1, t.Length - 2).Trim().Equals(s.Section, StringComparison.CurrentCultureIgnoreCase);
                if (inside && t.Length > 0) at = i + 1;
            }
            if (at >= 0) lines.Insert(at, Line(s));
            else lines.AddRange(new[] { "", "[" + s.Section + "]", Line(s) });
            return string.Join("\r\n", lines) + "\r\n";
        }

        public static string Remove(string text, string url)
        {
            return string.Join("\r\n", text.Replace("\r\n", "\n").TrimEnd('\n').Split('\n').Where(x => { var s = ParseLine(x.Trim()); return s == null || s.Url != url; })) + "\r\n";
        }

        public static string Defaults()
        {
            bool it = L.Code == "it";
            var sb = new StringBuilder();
            sb.Append(L.T("# Le testate del giornale di WebLince. Una per riga: nome | indirizzo del feed RSS o Atom | giorni da guardare\n# Le sezioni sono fra parentesi quadre, nell'ordine del giornale. Le righe con # davanti non contano.\n",
                          "# The sources of WebLince's newspaper. One per line: name | address of the RSS or Atom feed | days to look back\n# Sections are in square brackets, in the newspaper's order. Lines starting with # are ignored.\n"));
            sb.Append("\n[" + L.T("Informatica e programmazione", "Computing and programming") + "]\n")
              .Append("Hacker News | https://hnrss.org/best | 1\n")
              .Append("Lobsters | https://lobste.rs/rss | 1\n")
              .Append("The Register | https://www.theregister.com/headlines.atom | 1\n")
              .Append("InfoQ | https://feed.infoq.com/ | 1\n")
              .Append("Ars Technica | https://feeds.arstechnica.com/arstechnica/index | 1\n");
            if (it) sb.Append("Punto Informatico | https://www.punto-informatico.it/feed/ | 1\n");
            sb.Append("\n[Hardware]\n");
            if (it) sb.Append("Hardware Upgrade | https://feeds.hwupgrade.it/rss_hwup.xml | 1\n");
            sb.Append("Tom's Hardware | https://www.tomshardware.com/feeds/all | 1\n");
            sb.Append("\n[" + L.T("Astronomia", "Astronomy") + "]\n");
            if (it) sb.Append("Media INAF | https://www.media.inaf.it/feed/ | 3\n");
            sb.Append("Phys.org Astronomy | https://phys.org/rss-feed/space-news/astronomy/ | 3\n")
              .Append("NASA | https://www.nasa.gov/feed/ | 3\n");
            sb.Append("\n[" + L.T("Matematica", "Mathematics") + "]\n");
            if (it) sb.Append("MaddMaths! | https://maddmaths.simai.eu/feed/ | 7\n");
            sb.Append("Quanta Magazine | https://www.quantamagazine.org/mathematics/feed/ | 7\n")
              .Append("Phys.org Mathematics | https://phys.org/rss-feed/science-news/mathematics/ | 7\n")
              .Append("Terence Tao | https://terrytao.wordpress.com/feed/ | 7\n");
            sb.Append("\n[" + L.T("Attualità", "World news") + "]\n");
            if (it) sb.Append("ANSA | https://www.ansa.it/sito/ansait_rss.xml | 1\nIl Sole 24 Ore | https://www.ilsole24ore.com/rss/italia.xml | 1\n");
            sb.Append("BBC | https://feeds.bbci.co.uk/news/world/rss.xml | 1\n");
            return sb.ToString().Replace("\n", "\r\n");
        }
    }

    // ---------- i feed ----------

    static class NewsFeed
    {
        const string Atom = "http://www.w3.org/2005/Atom", Dc = "http://purl.org/dc/elements/1.1/", Content = "http://purl.org/rss/1.0/modules/content/", Rss1 = "http://purl.org/rss/1.0/";

        // Le notizie di un feed RSS (0.9x, 1.0, 2.0) o Atom; null se il testo non è un feed. title = il nome che il feed si dà.
        // Si legge un pezzo per volta (niente DTD, niente file esterni); se l'XML si rompe a metà restano le notizie già lette.
        public static List<NewsItem> Parse(string xml, string baseUrl, out string title)
        {
            title = "";
            if (string.IsNullOrEmpty(xml)) return null;
            // le entità dell'HTML (&nbsp; &egrave;) non esistono nell'XML ma nei feed si trovano: diventano caratteri
            xml = Regex.Replace(HtmlDoc.Clean(xml).TrimStart('\uFEFF', ' ', '\r', '\n', '\t'), @"&([a-zA-Z][a-zA-Z0-9]{0,30});", m =>
            {
                string n = m.Groups[1].Value;
                if (n == "lt" || n == "gt" || n == "amp" || n == "quot" || n == "apos") return m.Value;
                string d = WebUtility.HtmlDecode(m.Value);
                return d == m.Value ? "" : d;
            });
            var items = new List<NewsItem>();
            bool feed = false;
            Uri baseUri;
            Uri.TryCreate(baseUrl, UriKind.Absolute, out baseUri);
            try
            {
                using (var r = XmlReader.Create(new StringReader(xml), new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore, XmlResolver = null, CheckCharacters = false }))
                {
                    bool more = r.Read();
                    while (more)
                    {
                        if (r.NodeType == XmlNodeType.Element)
                        {
                            string n = r.LocalName;
                            if (!feed)
                            {
                                if (n != "rss" && n != "feed" && n != "RDF") return null;
                                feed = true;
                            }
                            else if ((n == "item" || n == "entry") && Known(r.NamespaceURI))
                            {
                                var it = Item(r, baseUri);
                                if (it != null) items.Add(it);
                                if (items.Count >= 500) break;
                            }
                            else if (n == "title" && title.Length == 0 && r.Depth <= 2 && Known(r.NamespaceURI))
                            {
                                title = Title(InnerText(r));
                                more = !r.EOF;
                                continue;   // InnerText è già sul nodo dopo
                            }
                        }
                        more = r.Read();
                    }
                }
            }
            catch (XmlException) { }
            return feed ? items : null;
        }

        static bool Known(string ns) { return ns.Length == 0 || ns == Atom || ns == Rss1 || ns.StartsWith("http://my.netscape.com/rdf/") || ns.StartsWith("http://purl.org/atom/"); }

        // Il testo dell'elemento, anche con altri elementi dentro; il lettore resta sul nodo dopo
        static string InnerText(XmlReader r)
        {
            var sb = new StringBuilder();
            int depth = r.Depth;
            bool empty = r.IsEmptyElement;
            r.Read();
            if (empty) return "";
            while (!r.EOF && r.Depth > depth)
            {
                if (r.NodeType == XmlNodeType.Text || r.NodeType == XmlNodeType.CDATA || r.NodeType == XmlNodeType.SignificantWhitespace || r.NodeType == XmlNodeType.Whitespace) sb.Append(r.Value);
                r.Read();
            }
            if (!r.EOF) r.Read();   // la chiusura
            return sb.ToString();
        }

        static NewsItem Item(XmlReader r, Uri baseUri)
        {
            var it = new NewsItem();
            string link = null, guid = null, brief = "", full = "", date = null, updated = null;
            int depth = r.Depth;
            if (r.IsEmptyElement) return null;
            r.Read();
            while (!r.EOF && r.Depth > depth)
            {
                if (r.NodeType != XmlNodeType.Element) { r.Read(); continue; }
                string n = r.LocalName, ns = r.NamespaceURI;
                if (n == "link" && Known(ns))
                {
                    string href = r.GetAttribute("href"), rel = r.GetAttribute("rel"), text = InnerText(r).Trim();
                    if (href == null) { if (text.Length > 0 && link == null) link = text; }
                    else if (link == null && (string.IsNullOrEmpty(rel) || rel == "alternate")) link = href;
                    continue;
                }
                if (n == "guid" && r.GetAttribute("isPermaLink") != "false") { guid = InnerText(r).Trim(); continue; }
                string v = InnerText(r);
                if (ns == Dc && n == "date") date = date ?? v;
                else if (ns == Content && n == "encoded") full = v;
                else if (!Known(ns)) continue;
                else if (n == "title") it.Title = Title(v);
                else if (n == "description" || n == "summary") brief = v;
                else if (n == "content") full = v;
                else if (n == "pubDate" || n == "published" || n == "issued") date = v;
                else if (n == "updated" || n == "modified") updated = v;
            }
            it.Url = Address(link, baseUri) ?? Address(guid, baseUri);
            if (it.Url == null || it.Title.Length == 0) return null;
            it.Summary = Summary(brief);
            if (it.Summary.Length == 0) it.Summary = Summary(full);
            if (it.Summary == it.Title) it.Summary = "";
            it.When = Date(date ?? updated);
            return it;
        }

        // Solo indirizzi web, senza i parametri che servono a contare i lettori
        static string Address(string s, Uri baseUri)
        {
            Uri u;
            if (string.IsNullOrWhiteSpace(s) || !(baseUri != null ? Uri.TryCreate(baseUri, s.Trim(), out u) : Uri.TryCreate(s.Trim(), UriKind.Absolute, out u))) return null;
            if (u.Scheme != "http" && u.Scheme != "https") return null;
            string a = u.AbsoluteUri;
            int q = a.IndexOf('?');
            if (q < 0) return a;
            int h = a.IndexOf('#', q);
            string frag = h >= 0 ? a.Substring(h) : "", query = h >= 0 ? a.Substring(q + 1, h - q - 1) : a.Substring(q + 1);
            var keep = query.Split('&').Where(p => !Regex.IsMatch(p, @"^(utm_\w+|at_medium|at_campaign|fbclid|gclid)=", RegexOptions.IgnoreCase)).ToArray();
            return a.Substring(0, q) + (keep.Length > 0 ? "?" + string.Join("&", keep) : "") + frag;
        }

        // Nei titoli si tolgono solo i tag di stile: in «vector<int>» le parentesi fanno parte del titolo
        static string Title(string s)
        {
            s = Regex.Replace(HtmlDoc.Decode(s ?? ""), @"</?(em|i|b|strong|code|sup|sub|span|u|br)\b[^<>]*>", "", RegexOptions.IgnoreCase);
            return HtmlDoc.Collapse(HtmlDoc.Decode(s));
        }

        public static string Summary(string html, int max = 280)
        {
            if (string.IsNullOrWhiteSpace(html)) return "";
            if (html.Length > 20000) html = html.Substring(0, 20000);
            // uno spazio fra i blocchi, se no le parole si attaccano
            string s = HtmlDoc.Collapse(HtmlDoc.Clean(HtmlDoc.Parse(Regex.Replace(html, @"<(/p|br|/div|/li|/h\d)\b", " $0", RegexOptions.IgnoreCase)).InnerText()));
            if (s.StartsWith("Article URL:") || s == "Comments") return "";   // Hacker News, Lobsters: solo indirizzi
            s = Regex.Replace(s, @"\s*(The post .{1,300} appeared first on .{1,100}|L['’]articolo .{1,300} proviene da .{1,100}|\[?(Read more|Continue reading|Leggi tutto|Continua a leggere)\b.{0,200}|\bComments)$", "", RegexOptions.IgnoreCase);
            if (s.Length <= max) return s;
            int cut = s.LastIndexOf(' ', max - 1);
            return s.Substring(0, cut > max / 2 ? cut : max - 1).TrimEnd(' ', ',', ';', ':', '.') + "…";
        }

        static readonly Regex MailDate = new Regex(@"(\d{1,2})\s+([A-Za-z]{3})[a-z]*\.?\s+(\d{2,4})\s+(\d{1,2}):(\d{2})(?::(\d{2}))?\s*([+-]\d{2}:?\d{2}|[A-Za-z]{1,5})?");
        const string Months = "janfebmaraprmayjunjulaugsepoctnovdec";

        // Le date dei feed: «Mon, 21 Dec 2026 07:40:02 EST» oppure 2026-12-21T12:32:00Z. In ora locale; MinValue se non si capisce.
        public static DateTime Date(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return DateTime.MinValue;
            try
            {
                var m = MailDate.Match(s);
                if (m.Success)
                {
                    int mon = Months.IndexOf(m.Groups[2].Value.ToLowerInvariant(), StringComparison.Ordinal), y = int.Parse(m.Groups[3].Value);
                    if (mon < 0 || mon % 3 != 0) return DateTime.MinValue;
                    if (y < 100) y += 2000;
                    var t = new DateTime(y, mon / 3 + 1, int.Parse(m.Groups[1].Value), int.Parse(m.Groups[4].Value), int.Parse(m.Groups[5].Value),
                                         m.Groups[6].Success ? Math.Min(59, int.Parse(m.Groups[6].Value)) : 0, DateTimeKind.Utc);
                    return t.AddMinutes(-Zone(m.Groups[7].Value)).ToLocalTime();
                }
                DateTimeOffset o;
                if (DateTimeOffset.TryParse(s.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out o)) return o.LocalDateTime;
            }
            catch (ArgumentException) { }
            return DateTime.MinValue;
        }

        static int Zone(string z)
        {
            if (z.Length > 0 && (z[0] == '+' || z[0] == '-'))
            {
                string d = z.Substring(1).Replace(":", "");
                return (z[0] == '-' ? -1 : 1) * (int.Parse(d.Substring(0, 2)) * 60 + int.Parse(d.Substring(2)));
            }
            switch (z.ToUpperInvariant())
            {
                case "EDT": return -4 * 60;
                case "EST": case "CDT": return -5 * 60;
                case "CST": case "MDT": return -6 * 60;
                case "MST": case "PDT": return -7 * 60;
                case "PST": return -8 * 60;
                case "BST": case "CET": return 60;
                case "CEST": return 120;
            }
            return 0;   // GMT, UTC, Z
        }

        // Le notizie abbastanza recenti di una testata, dalla più nuova. Senza data: le prime 10, l'ordine è quello del feed.
        public static List<NewsItem> Recent(List<NewsItem> all, NewsSource src, DateTime now)
        {
            var dated = all.Where(i => i.When != DateTime.MinValue && i.When > now.AddDays(-src.Days) && i.When < now.AddDays(1)).OrderByDescending(i => i.When);
            var list = dated.Concat(all.Where(i => i.When == DateTime.MinValue).Take(10)).ToList();
            foreach (var i in list) { i.Source = src; if (i.When > now) i.When = now; }   // qualche testata sbaglia il fuso
            return list;
        }

        // La stessa notizia (stesso indirizzo o stesso titolo) in più testate compare una volta, nella prima
        public static List<NewsItem> Merge(IEnumerable<NewsItem> items)
        {
            var seen = new Dictionary<string, NewsItem>();
            var list = new List<NewsItem>();
            foreach (var i in items)
            {
                string u = "u" + Regex.Replace(i.Url, @"^https?://(www\.)?|#.*$", "").TrimEnd('/'), t = "t" + Regex.Replace(i.Title.ToLowerInvariant(), @"[\W_]+", " ").Trim();
                NewsItem first;
                if (seen.TryGetValue(u, out first) || (t.Length > 20 && seen.TryGetValue(t, out first)))
                {
                    if (first.Source != i.Source && !first.Also.Contains(i.Source.Name)) first.Also.Add(i.Source.Name);
                    if (first.Summary.Length == 0) first.Summary = i.Summary;
                    continue;
                }
                seen[u] = i;
                seen[t] = i;
                list.Add(i);
            }
            return list;
        }

        // Il feed dichiarato da una pagina (<link rel="alternate" type="application/rss+xml" href="...">), o null
        public static string FindIn(string html, string url)
        {
            foreach (var n in HtmlDoc.Parse(html).Descendants())
            {
                if (n.Tag != "link") continue;
                string type = (n.Get("type") ?? "").ToLowerInvariant();
                if ((type.Contains("rss") || type.Contains("atom")) && (n.Get("rel") ?? "").ToLowerInvariant().Contains("alternate")) return Address(n.Get("href"), new Uri(url));
            }
            return null;
        }
    }

    // ---------- i comandi ----------

    partial class LinceSession
    {
        // per i test: un altro elenco delle testate
        public string NewsFile = Path.Combine(Settings.Dir, "giornale.txt");

        const string NewsUrl = "weblince:giornale";
        const int PerSource = 6;   // in «giornale tutto»; «giornale solo sezione» le mostra tutte

        class NewsCatch
        {
            public DateTime When;
            public string List;                      // l'elenco con cui è stata fatta: se cambia si riscarica
            public List<NewsItem> Items;
            public List<NewsSource> Sources;
            public List<string> Failed = new List<string>();
        }
        NewsCatch lastNews;
        const int NewsStack = 16 * 1024 * 1024;   // come il thread di WebLince: leggere e disegnare l'HTML è ricorsivo
        readonly List<HttpWebRequest> newsRequests = new List<HttpWebRequest>();

        string NewsText()
        {
            if (!File.Exists(NewsFile)) SaveNews(NewsList.Defaults());
            return File.ReadAllText(NewsFile, Encoding.UTF8);
        }

        void SaveNews(string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(NewsFile));
            File.WriteAllText(NewsFile, text, new UTF8Encoding(true));
        }

        static string FindSection(IEnumerable<NewsSource> sources, string what)
        {
            var names = sources.Select(s => s.Section).Distinct().ToList();
            var cmp = StringComparison.CurrentCultureIgnoreCase;
            return names.FirstOrDefault(n => n.Equals(what, cmp)) ?? names.FirstOrDefault(n => n.StartsWith(what, cmp)) ?? names.FirstOrDefault(n => n.IndexOf(what, cmp) >= 0);
        }

        // «giornale [tutto | solo sezione o argomento]»: una pagina come le altre, con i link numerati
        int News(string only, out long pageStart)
        {
            pageStart = -1;
            // se non è una sezione è un argomento: lo cerca l'IA fra tutte le notizie
            string what = only.Length == 0 || only == NewsAll ? only : FindSection(NewsList.Parse(NewsText()), only) ?? "?" + only;
            return Navigate(new Visit { Url = NewsUrl, News = what, Whole = true, Html = true }, true, out pageStart);
        }

        // Il contenuto della pagina del giornale; null se interrotto o se non c'è niente da mostrare (già detto)
        string NewsBody(Visit v)
        {
            string what = v.News;
            if (what.Length > 0 && what[0] == '@') return SavedEdition(v, Path.Combine(NewsDir, what.Substring(1)));
            if (what.Length == 0 || what[0] == '?') return EditionBody(v, what.TrimStart('?'));
            var c = Catch();
            return c == null ? null : NewsHtml(c.Items, c.Sources, what == NewsAll ? "" : what, c.Failed, c.When);
        }

        // Le notizie di tutte le testate, lette al massimo 10 minuti fa; null come sopra
        NewsCatch Catch()
        {
            string text = NewsText();
            var c = lastNews;
            if (c == null || c.List != text || DateTime.Now - c.When > TimeSpan.FromMinutes(10))
            {
                c = Collect(text);
                if (cancel) { Dim(L.T("Interrotto.", "Stopped.")); return null; }
                if (c.Items.Count == 0)
                {
                    Fail(c.Sources.Count == 0 ? L.F("Non ci sono testate: «testate aggiungi indirizzo sezione», oppure scrivile in {0}", "There are no sources: “feeds add address section”, or write them in {0}", NewsFile)
                                              : L.T("Nessuna notizia: ", "No news: ") + (c.Failed.Count > 0 ? string.Join("; ", c.Failed) : L.T("le testate non hanno pubblicato niente di recente.", "the sources have published nothing recently.")));
                    return null;
                }
                lastNews = c;
            }
            return c;
        }

        NewsCatch Collect(string text)
        {
            var c = new NewsCatch { When = DateTime.Now, List = text, Sources = NewsList.Parse(text) };
            Dim(L.F("Leggo {0} testate…", "Reading {0} sources…", c.Sources.Count));
            var got = new List<NewsItem>[c.Sources.Count];
            var errors = new string[c.Sources.Count];
            int next = -1;
            var threads = new List<Thread>();
            for (int k = 0; k < Math.Min(8, c.Sources.Count); k++)
            {
                var th = new Thread(() =>
                {
                    int i;
                    while (!cancel && (i = Interlocked.Increment(ref next)) < c.Sources.Count)
                        try { got[i] = ReadSource(c.Sources[i], c.When, out errors[i]); }
                        catch (Exception ex) { errors[i] = ex.Message; }
                }, NewsStack) { IsBackground = true, Name = "giornale" };
                th.Start();
                threads.Add(th);
            }
            foreach (var th in threads) th.Join();
            for (int i = 0; i < got.Length; i++) if (errors[i] != null) c.Failed.Add(c.Sources[i].Name + " (" + errors[i] + ")");
            c.Items = NewsFeed.Merge(got.Where(g => g != null).SelectMany(g => g));
            return c;
        }

        List<NewsItem> ReadSource(NewsSource src, DateTime now, out string error)
        {
            string title;
            var f = FetchNews(src.Url, src.Url);
            error = f.Error ?? (f.Status >= 400 ? f.Status + " " + HtmlDoc.Clean(f.StatusText) : null);
            if (error != null) return null;
            var all = NewsFeed.Parse(f.Text, f.Url, out title);
            if (all == null) { error = L.T("non è un feed", "not a feed"); return null; }
            return NewsFeed.Recent(all, src, now);
        }

        // Feed e articoli si aprono da soli, e i rimandi e i collegamenti li decide il sito: da una testata di internet
        // niente indirizzi del computer o della rete locale. Una testata che è già nella rete locale l'ha scelta l'utente
        internal static NetFence NewsFence(string sourceUrl)
        {
            return new NetFence { NoPrivate = !NetFence.IsLocalHost(new Uri(sourceUrl).Host) };
        }

        // Come Fetch, ma in più thread insieme, senza i cookie della navigazione e con il recinto della testata sourceUrl
        LinceFetch FetchNews(string url, string sourceUrl)
        {
            var fence = NewsFence(sourceUrl);
            HttpWebRequest mine = null;
            var f = LinceFetch.Get(url, null, new CookieContainer(), r => { lock (newsRequests) { mine = r; newsRequests.Add(r); } if (cancel) r.Abort(); }, fence);
            lock (newsRequests) newsRequests.Remove(mine);
            return f;
        }

        void StopNews()
        {
            HttpWebRequest[] all;
            lock (newsRequests) all = newsRequests.ToArray();
            foreach (var r in all) try { r.Abort(); } catch { }
        }

        static string NewsTime(DateTime w, DateTime now)
        {
            if (w == DateTime.MinValue) return "";
            if (w.Date == now.Date) return " · " + w.ToString("HH:mm", CultureInfo.InvariantCulture);
            if (w.Date == now.Date.AddDays(-1)) return " · " + L.T("ieri", "yesterday") + " " + w.ToString("HH:mm", CultureInfo.InvariantCulture);
            return " · " + w.ToString("d MMM", CultureInfo.GetCultureInfo(L.T("it", "en")));
        }

        // La pagina, in HTML come una pagina qualunque: la disegna LinceHtml (<s> = in grigio). section "" = tutte
        internal static string NewsHtml(List<NewsItem> items, List<NewsSource> sources, string section, List<string> failed, DateTime now)
        {
            Func<string, string> e = WebUtility.HtmlEncode;
            var sb = new StringBuilder(NewsHead(now, ""));
            foreach (var name in sources.Select(s => s.Section).Distinct())
            {
                if (section.Length > 0 && name != section) continue;
                var of = items.Where(i => i.Source.Section == name).ToList();
                if (of.Count == 0) continue;
                var show = section.Length > 0 ? of : of.GroupBy(i => i.Source).SelectMany(g => g.Take(PerSource)).ToList();
                sb.Append("<h2>").Append(e(name)).Append("</h2>");
                foreach (var i in show.OrderByDescending(x => x.When))
                {
                    sb.Append("<p><a href=\"").Append(e(i.Url)).Append("\">").Append(e(i.Title)).Append("</a><br><s>")
                      .Append(e(string.Join(", ", new[] { i.Source.Name }.Concat(i.Also)) + NewsTime(i.When, now))).Append("</s>");
                    if (i.Summary.Length > 0) sb.Append("<br>").Append(e(i.Summary));
                    sb.Append("</p>");
                }
                if (show.Count < of.Count) sb.Append("<p><s>").Append(e(L.F("… altre {0}: «giornale solo {1}»", "… {0} more: “newspaper only {1}”", of.Count - show.Count, name.ToLower()))).Append("</s></p>");
            }
            return sb.Append(NewsTail(failed)).ToString();
        }

        static string NewsHead(DateTime now, string topic)
        {
            return "<html><head><title>" + WebUtility.HtmlEncode(L.T("Il mio giornale", "My newspaper") + (topic.Length > 0 ? ": " + topic : "") + " · "
                + now.ToString(L.T("dddd d MMMM yyyy", "dddd, MMMM d, yyyy"), CultureInfo.GetCultureInfo(L.T("it", "en")))) + "</title></head><body>";
        }

        static string NewsTail(List<string> failed)
        {
            return (failed.Count > 0 ? "<hr><p><s>" + WebUtility.HtmlEncode(L.T("Testate non lette: ", "Sources not read: ") + string.Join("; ", failed)) + "</s></p>" : "") + "</body></html>";
        }

        // «testate», «testate aggiungi indirizzo [sezione]», «testate togli n»
        int Sources(string arg)
        {
            string text = NewsText();
            var list = NewsList.Parse(text);
            var p = arg.Split(new[] { ' ' }, 3, StringSplitOptions.RemoveEmptyEntries);
            string verb = p.Length > 0 ? p[0].ToLowerInvariant() : "";
            if (verb == "togli" || verb == "remove")
            {
                int n;
                if (p.Length != 2 || !int.TryParse(p[1], out n) || n < 1 || n > list.Count)
                {
                    Fail(L.F("Scrivi il numero della testata da togliere, da 1 a {0}: «testate» le elenca.", "Write the number of the source to remove, from 1 to {0}: “feeds” lists them.", list.Count));
                    return 1;
                }
                SaveNews(NewsList.Remove(text, list[n - 1].Url));
                Say(L.F("Tolta: {0}", "Removed: {0}", list[n - 1].Name));
                return 0;
            }
            if (verb == "aggiungi" || verb == "add") return AddSource(text, list, p.Length > 1 ? p[1] : "", p.Length > 2 ? p[2].Trim() : "");
            var sb = new StringBuilder();
            string sec = null;
            for (int i = 0; i < list.Count; i++)
            {
                var s = list[i];
                if (s.Section != sec) sb.Append("\x1b[1m").Append(sec = s.Section).Append("\x1b[0m\n");
                sb.Append("  \x1b[33m").Append((i + 1).ToString().PadLeft(2)).Append("\x1b[0m  ").Append(s.Name).Append("  \x1b[90m").Append(s.Url).Append(" · ")
                  .Append(s.Days == 1 ? L.T("1 giorno", "1 day") : L.F("{0} giorni", "{0} days", s.Days)).Append("\x1b[0m\n");
            }
            sb.Append("\x1b[90m── ").Append(L.F("«testate aggiungi indirizzo sezione», «testate togli n»; oppure modifica il file {0}", "“feeds add address section”, “feeds remove n”; or edit the file {0}", NewsFile)).Append("\x1b[0m\n");
            Emit(sb.ToString());
            return 0;
        }

        // Basta l'indirizzo del sito: il feed di solito è dichiarato nella pagina
        int AddSource(string text, List<NewsSource> list, string url, string section)
        {
            if (url.Length > 0 && url.IndexOf("://", StringComparison.Ordinal) < 0) url = "https://" + url;
            if (!NewsList.IsWeb(url))
            {
                Fail(L.T("Scrivi l'indirizzo del sito o del feed, per esempio: testate aggiungi www.media.inaf.it Astronomia", "Write the address of the site or of the feed, for example: feeds add www.nasa.gov Astronomy"));
                return 1;
            }
            string title = "", feedUrl = url;
            List<NewsItem> items = null;
            for (int step = 0; step < 2 && feedUrl != null; step++)
            {
                Dim(L.F("Apro {0}…", "Opening {0}…", feedUrl));
                var f = FetchNews(feedUrl, url);
                if (cancel) { Dim(L.T("Interrotto.", "Stopped.")); return 130; }
                string err = f.Error ?? (f.Status >= 400 ? f.Status + " " + HtmlDoc.Clean(f.StatusText) : null);
                if (err != null) { Fail(L.T("Errore: ", "Error: ") + err); return 1; }
                items = NewsFeed.Parse(f.Text, f.Url, out title);
                if (items != null) break;
                feedUrl = f.Text != null ? NewsFeed.FindIn(f.Text, f.Url) : null;
            }
            if (items == null) { Fail(L.T("Qui non c'è un feed: il sito non lo dichiara. Se ne conosci l'indirizzo, scrivi quello.", "There is no feed here: the site does not declare one. If you know its address, write that.")); return 1; }
            if (list.Any(s => s.Url == feedUrl)) { Fail(L.T("Questa testata c'è già.", "This source is already in the list.")); return 1; }
            var now = DateTime.Now;
            // quanti giorni servono perché ci sia qualcosa da leggere
            int days = new[] { 1, 3 }.FirstOrDefault(d => items.Count(i => i.When > now.AddDays(-d)) >= 2);
            string name = title.Replace("|", "-").Trim(' ', '[', ']', '#');
            var src = new NewsSource
            {
                Name = name.Length == 0 ? new Uri(feedUrl).Host : name.Length > 60 ? name.Substring(0, 59) + "…" : name,
                Url = feedUrl,
                Section = section.Length == 0 ? L.T("Altre notizie", "Other news") : FindSection(list, section) ?? section.Trim('[', ']', ' '),
                Days = days == 0 ? 7 : days
            };
            SaveNews(NewsList.Add(text, src));
            Say(L.F("Aggiunta: {0}, nella sezione {1} (giorni da guardare: {2})", "Added: {0}, in the section {1} (days to look back: {2})", src.Name, src.Section, src.Days));
            return 0;
        }
    }
}
