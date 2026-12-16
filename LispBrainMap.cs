// (brain-map): la memoria del Lisp disegnata in 3D, da esplorare in CorbolZ.
// Due viste, con i pulsanti in CorbolZ: un cervello in 3D e una mappa piatta con i cerchi di nucleo, vicine e lontane.
// Il centro è il nucleo: più una conoscenza pesa, più è vicina. Celeste = risposta, arancione = funzione; il punto è più grande se la si usa di più. Il clic su un punto
// scrive domanda e risposta nel riquadro dell'assistente di CorbolZ, solo da leggere: l'assistente non le riceve. La direzione è l'argomento: le conoscenze che parlano della stessa cosa stanno dalla stessa parte.
// Gli argomenti vengono dai vettori delle domande (Qwen3-Embedding, sul PC, in topics.bin); senza il modello la direzione dipende solo dalla domanda.
// Il cursore dei giorni mostra dove finiscono le conoscenze se non si usano più: si dimezzano ogni 30 giorni.
// La scena è "private": CorbolZ non la manda al suo assistente né alle altre app, e non la salva da sola.
// Niente IA e niente token. Si disegna anche a memoria spenta, come (brain).
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Corbol;

namespace CorbolPrompt
{
    static class BrainMap
    {
        public const int MaxLabels = 30, MaxPoints = 4000, MaxAnswer = 6000, MaxText = 3000000;
        const double Side = 3.1;

        public sealed class Point
        {
            public string Id, Question, Answer, Note;
            public bool IsFn;
            public double Weight;
            public int Uses;
            public string Learned;
            public float[] Vector;          // l'argomento della domanda, o null
            public double[] Dir;            // la direzione nel cervello (lunga 1)
            public double Turn;             // e il giro nella vista piatta
        }

        // Stesso argomento: somiglianza media con le conoscenze che ci sono già, tolto il centro. Scelta il 16/12/2026 su 60 domande di 12 temi:
        // più bassa mescola i temi, più alta li spezza. Non è mai precisa: serve a disegnare, non a decidere.
        public const double SameTopic = 0.28;

        // Quello che i vettori di tutte le domande hanno in comune: la media di altre 60 domande di temi diversi, con Qwen3-Embedding 0.6B
        // e l'istruzione di topics.bin. Fisso: se venisse dalla memoria, ogni conoscenza nuova sposterebbe le altre. Se cambiano
        // modello o istruzione va rifatto.
        const double CenterScale = 0.0007184694;
        const string Center8 =
            "+/H1wiIJGRnWCOi6ZPTPe/hSPbsXDt56GAq6QyCuM/zL7OrvJfPyKxX0BQMPvSEYE+zg5P/n7ugS+STx3nuyJAAzD+Gd3wXi9QUEFAzHJu8HVA4T4Csw8QAB7DrG7hTpC/Hp++D8+h/wU53g/uEQHvEm/v3N7/cJ" +
            "Ef3p9xYfzu4w0ur+9sAhAf0bNfn4+uvbFw4A/xc7DAPw9ucQ9vgLEQ8R/O7uGfzkAuL2JQ/gFdPm8fPjHwXq+PzwAAnW6f3g6/Ha3jjhDPbwDPQl6v0lCuzVIBbqKPcU5xYGGTkZBxz43Sn8JgsC7w0NR+kDYiXa" +
            "+Aj8AsYj+QDTBSeo2h4mE/z96BYK0+EDGhLpENP+1jD16xEXC/cjPdTv/eEBLhQfEgMD/uD79fTxYeb/C/Lp+PvyLNv3uVcl/foR4wFH8/QLEtve9/4kCf/04ehD/Ps6ORA/MhcT6OjQ+vUYHBfs9PrquAgYKur6" +
            "AusR+c0g7NA6/IHcCh1BFiT/DAUZGPga+PsM+gEFFfMg7yYXsv/h/REPsRQI7e/1/w5L9+Dt7vQk6wgf2xvP2+D0zOfncAP23CDm7y4HAvj6Nfq1A+v18AvvLfwOJ9rjBQ8OGuEsAeH2+wX+FgURIPr6HRLp7fMP" +
            "4+ozwTzsIvjC7/8X+tUL8vLiog34B/AKDBb/ERgD/9/ZDvD2HhP3KBIjOecEUBztAysKGAMc9hMm+CIR7+rP7Bry5w71GO7rYM8M4hn/SvPx/Q0AABUADTf8PeIFAhO8AzEG0RD24gbgDAYoLPQQ4gYgP/zJ6Bfy" +
            "ARwR/usl4f/nAPIf4xID3O8u56kP+QZBGB/+5ugS5Bvn/RP87RAz+efoDvcTOtwKMdhTChwY+SHjHDbD+NTqz9HPLCso+//j8wAB1ND47dP07/3aEtnEDyXw2OAP4eUT+O7B5fvmzi4i7rHl6fsCBBPzEe7uAuXz" +
            "HRVHKwH5LCYZ9SvcFuvx+DYQ/gcW9+/o7BL56TcbNfP2QeT59CoUJuUS/Cg69he+4voQAvM/HPEV9f7pGf0S2/IfBfYMNvoD8yHhJ+kr9REFSe76Jg7sJ+HVIUb1CfsbBiraAgD8RyXs/yoFzv0H90IGLRT45hoj" +
            "AuoBGu8XEPsbAhk0B/7rF/YM4Bj+9d0GDy30Me/0AfYLL9oUARMZI/QBDtvwDCbD5uEM5hoNlQAMEfrhGugQ3uruHvoJGegf7tUEANP2CN0mCQsK9O0HAusUBvkKPvHmJM8P+R77FQgD5BjzCQHzARcmDN3lBf0e" +
            "/+oqI0QM9iYa7e8Q+goOCtEN6/Hm/BUVCgnoMATJJBQGCQfw7OoRExLiESTyIgYG+g8Q/Qf04P7s+/f3ARrq9Q==";

        public static float[] Centered(float[] v)
        {
            var c = Convert.FromBase64String(Center8);
            if (v == null || v.Length != c.Length) return v;
            return DocIndex.Normalize(v.Select((x, j) => (float)(x - (sbyte)c[j] * CenterScale)).ToArray());
        }

        sealed class Topic { public double[] Sum, Dir; public double Turn; public int Count; }

        // Dalla più vecchia alla più nuova: ognuna entra nell'argomento più simile o ne apre uno. Così una conoscenza nuova si mette
        // accanto alle altre senza spostarle. Restituisce quanti argomenti ci sono.
        public static int Place(List<Point> points)
        {
            var topics = new List<Topic>();
            foreach (var p in points.OrderBy(p => p.Learned ?? "", StringComparer.Ordinal).ThenBy(p => p.Id, StringComparer.Ordinal))
            {
                p.Dir = Direction(p.Id);
                p.Turn = Math.Atan2(p.Dir[1], p.Dir[0]);
                if (p.Vector == null) continue;
                Topic best = null;
                double top = SameTopic;
                foreach (var t in topics)
                {
                    if (t.Sum.Length != p.Vector.Length) continue;
                    double s = 0;
                    for (int j = 0; j < t.Sum.Length; j++) s += t.Sum[j] * p.Vector[j];
                    s /= t.Count;
                    if (s >= top) { top = s; best = t; }
                }
                if (best == null)
                {
                    // un argomento nuovo: fra 24 direzioni fisse, la più lontana dagli argomenti che ci sono
                    var dirs = Enumerable.Range(0, 24).Select(i => i == 0 ? p.Dir : Direction(p.Id + "#" + i)).ToList();
                    best = new Topic
                    {
                        Sum = new double[p.Vector.Length],
                        Dir = dirs.OrderBy(d => topics.Select(t => d[0] * t.Dir[0] + d[1] * t.Dir[1] + d[2] * t.Dir[2]).DefaultIfEmpty(-1).Max()).First(),
                        Turn = dirs.Select(d => Math.Atan2(d[1], d[0])).OrderBy(a => topics.Select(t => Math.Cos(a - t.Turn)).DefaultIfEmpty(-1).Max()).First()
                    };
                    topics.Add(best);
                }
                // attorno al centro dell'argomento, a spirale: chi arriva dopo non sposta chi c'è
                p.Dir = Around(best.Dir, Math.Min(0.9, 0.13 * Math.Sqrt(best.Count)), best.Count * 2.399963);
                p.Turn = best.Turn + (best.Count % 2 == 0 ? 1 : -1) * Math.Min(0.8, 0.1 * Math.Sqrt(best.Count));
                for (int j = 0; j < best.Sum.Length; j++) best.Sum[j] += p.Vector[j];
                best.Count++;
            }
            return topics.Count;
        }

        // La direzione a un certo angolo da d, girando attorno a d
        static double[] Around(double[] d, double angle, double turn)
        {
            var h = Math.Abs(d[2]) < 0.9 ? new double[] { 0, 0, 1 } : new double[] { 1, 0, 0 };
            Func<double[], double[], double[]> cross = (a, b) => new[] { a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0] };
            var u = cross(d, h);
            double len = Math.Sqrt(u.Sum(x => x * x));
            u = u.Select(x => x / len).ToArray();
            var v = cross(d, u);
            return Enumerable.Range(0, 3).Select(i => d[i] * Math.Cos(angle) + Math.Sin(angle) * (u[i] * Math.Cos(turn) + v[i] * Math.Sin(turn))).ToArray();
        }

        // Distanza dal centro: 0,15-1 nel nucleo, 1-2 fra le vicine, 2-3 fra le lontane (3 non si raggiunge mai).
        // Continua, e cresce sempre quando il peso cala.
        public static double Radius(double w)
        {
            if (w >= BrainWeight.Core) return 0.15 + 0.85 * Math.Log(BrainWeight.Max / Math.Min(BrainWeight.Max, w)) / Math.Log(BrainWeight.Max / BrainWeight.Core);
            if (w >= BrainWeight.Near) return 1 + Math.Log(BrainWeight.Core / w) / Math.Log(BrainWeight.Core / BrainWeight.Near);
            if (w <= 1e-12) return 2.999;
            return Math.Min(2.999, 3 - Math.Exp(-Math.Log(BrainWeight.Near / w, 2) / 4));   // un quarto di strada circa ogni dimezzamento
        }

        // La stessa distanza come formula di CorbolZ, dopo "giorni" senza usi: c4 è il logaritmo in base 2 del peso di oggi,
        // e ogni dimezzamento lo cala di 1. I tre pezzi sono nucleo, vicine e lontane.
        public const string Days = "giorni";
        public const int MaxDays = 180;
        static string Grow()
        {
            Func<double, string> n = v => v.ToString("0.######", CultureInfo.InvariantCulture);
            string log = "(c4-" + Days + "/" + n(BrainWeight.HalfLifeDays) + ")";
            double top = Math.Log(BrainWeight.Max, 2), core = Math.Log(BrainWeight.Core, 2), near = Math.Log(BrainWeight.Near, 2);
            return "(0.15+0.85*clamp((" + n(top) + "-" + log + ")/" + n(top - core) + ",0,1)+clamp((" + n(core) + "-" + log + ")/" + n(core - near) + ",0,1)+1-exp(-max(0,(" + n(near) + ")-" + log + ")/4))";
        }

        // Una direzione fissa per ogni conoscenza, distribuita su tutta la sfera
        public static double[] Direction(string id)
        {
            byte[] h;
            using (var sha = SHA256.Create()) h = sha.ComputeHash(Encoding.UTF8.GetBytes(id));
            double z = 1 - 2 * (BitConverter.ToUInt32(h, 0) / 4294967296.0), a = 2 * Math.PI * (BitConverter.ToUInt32(h, 4) / 4294967296.0);
            double r = Math.Sqrt(Math.Max(0, 1 - z * z));
            return new[] { r * Math.Cos(a), r * Math.Sin(a), z };
        }

        public static string Short(string s, int max)
        {
            s = Regex.Replace(s ?? "", @"\s+", " ").Trim();
            return s.Length <= max ? s : s.Substring(0, char.IsHighSurrogate(s[max - 2]) ? max - 2 : max - 1) + "…";
        }

        static Dictionary<string, object> D(params object[] kv)
        {
            var d = new Dictionary<string, object>();
            for (int i = 0; i < kv.Length; i += 2) d[(string)kv[i]] = kv[i + 1];
            return d;
        }

        // --- il cervello: formule in u (giro) e v (da sopra a sotto), con x a destra, y in avanti, z in su ---
        const double Wide = 2.25, Long = 2.95, High = 2.25;
        const string X = "(sin(v)*cos(u))", Y = "(sin(v)*sin(u))", Z = "cos(v)", A = "abs(sin(v)*cos(u))";
        const string Fissure = "0.34*exp(-(" + X + "/0.085)^2)*clamp((" + Z + "+0.45)*2.5,0,1)";   // fra i due emisferi
        const string Folds = "0.085*exp(-7*min(abs(sin(7.5*" + Y + "+2.1*sin(5.2*" + Z + "+3.1*" + A + ")+1.3*sin(8.3*" + A + "-2*" + Y + "))),abs(sin(8.2*" + Z + "+2.3*sin(5.7*" + Y + "-2.2*" + A + ")+0.7))))";
        const string Lateral = "0.1*exp(-((" + Z + "+0.12-0.35*" + Y + ")/0.07)^2)*clamp((" + A + "-0.45)*4,0,1)*clamp((" + Y + "+0.45)*3,0,1)";   // il solco laterale
        const string Skin = "(1-" + Fissure + "-" + Folds + "-" + Lateral + ")";
        const string Base = "(0.86+0.14*tanh(6*" + Z + "+1.5))";   // sotto è più piatto
        const string Grooves = "(1-0.05*abs(sin(16*v)))";

        // Dove sta nel cervello una conoscenza: il nucleo al centro, le più lontane appena sotto la corteccia.
        // La stessa forma delle formule qui sopra, senza le pieghe.
        public static double[] InBrain(double[] d, double radius)
        {
            double skin = 1 - 0.34 * Math.Exp(-Math.Pow(d[0] / 0.085, 2)) * Math.Max(0, Math.Min(1, (d[2] + 0.45) * 2.5));
            double k = 0.84 * radius / 3 * skin;
            return new[] { Wide * d[0] * k, Long * d[1] * k * (1 - 0.1 * d[1] * Math.Abs(d[0])), High * d[2] * k * (0.86 + 0.14 * Math.Tanh(6 * d[2] + 1.5)) };
        }

        // Nella vista piatta conta solo il giro
        public static double[] OnPlane(double a, double radius)
        {
            return new[] { radius * Math.Cos(a), radius * Math.Sin(a), 0 };
        }

        static Dictionary<string, object> Shell(string name, string x, string y, string z, int nu, int nv, object v1, string color, double opacity)
        {
            return D("type", "surface", "name", name, "u", new object[] { "2*pi", 0, nu }, "v", new object[] { 0, v1, nv }, "x", x, "y", y, "z", z, "color", color, "opacity", opacity, "back", false);
        }

        public static string Scene(string title, List<Point> points)
        {
            var inv = CultureInfo.InvariantCulture;
            var all = points.OrderByDescending(p => p.Weight).ThenBy(p => p.Id, StringComparer.Ordinal).Take(MaxPoints).ToList();
            bool grouped = Place(all) > 0;
            string[] names = { L.T("nucleo", "core"), L.T("vicine", "near"), L.T("lontane", "far") }, colors = { "#FFD84A", "#7CDB5A", "#8090B0" };

            // domanda, risposta e nota di ogni punto, una volta sola per le due viste
            int room = MaxText;
            var cards = new List<object>();
            foreach (var p in all)
            {
                string answer = Cut(p.Answer, room > 0 ? MaxAnswer : 200);
                room -= answer.Length;
                cards.Add(new object[] { Cut(p.Question, 1000), answer, p.Note });
            }

            // c1-c3: il posto a distanza 1 dal centro; la distanza la mette la formula, con il cursore dei giorni
            string grow = Grow();
            Func<Func<Point, double[]>, int, List<object>> dots = (place, labels) =>
            {
                var list = new List<object>();
                var named = new HashSet<Point>(all.Take(labels));
                foreach (bool fn in new[] { false, true })
                    for (int size = 0; size < 3; size++)
                    {
                        var g = Enumerable.Range(0, all.Count).Where(i => all[i].IsFn == fn && (all[i].Uses >= 10 ? 2 : all[i].Uses >= 3 ? 1 : 0) == size).ToList();
                        if (g.Count == 0) continue;
                        list.Add(D("type", "points", "name", fn ? L.T("Funzione", "Function") : L.T("Risposta", "Answer"),
                            "data", D("rows", g.Select(i => (object)place(all[i]).Concat(new[] { Math.Log(Math.Max(1e-12, all[i].Weight), 2) }).Select(x => (object)Math.Round(x, 5)).ToArray()).ToArray(),
                                      "labels", g.Select(i => named.Contains(all[i]) ? Short(all[i].Question, 30) : "").ToArray(), "cards", g.Select(i => (object)i).ToArray()),
                            "x", "c1*" + grow, "y", "c2*" + grow, "z", "c3*" + grow, "size", new[] { 0.9, 1.3, 1.8 }[size], "color", fn ? "#FF8C28" : "#4FB3FF"));
                    }
                return list;
            };

            // prima le parti piene, poi le trasparenti da dentro a fuori
            var brain = dots(p => InBrain(p.Dir, 1), MaxLabels / 2);
            brain.Add(Shell(L.T("tronco", "brainstem"), "(0.42-0.14*v)*cos(u)", "-0.75-0.45*v+(0.4-0.12*v)*sin(u)", "-1.2-1.75*v", 41, 21, 1, "#D9AE94", 1));
            brain.Add(Shell(L.T("cervelletto", "cerebellum"), "1.35*" + X + "*(1-0.12*exp(-(" + X + "/0.12)^2))*" + Grooves, "-1.75+0.85*" + Y + "*" + Grooves, "-1.72+0.62*" + Z + "*" + Grooves, 61, 121, "pi", "#C98080", 1));
            Func<double, string> n = v => v.ToString("0.####", inv);
            brain.Add(Shell(names[0], n(Wide * 0.28) + "*" + X, n(Long * 0.28) + "*" + Y, n(High * 0.28) + "*" + Z + "*" + Base, 41, 21, "pi", colors[0], 0.25));
            brain.Add(Shell(L.T("corteccia", "cortex"), n(Wide) + "*" + X + "*" + Skin, n(Long) + "*" + Y + "*" + Skin + "*(1-0.1*" + Y + "*" + A + ")", n(High) + "*" + Z + "*" + Skin + "*" + Base, 281, 161, "pi", "#FFC6BE", 0.48));

            // i nomi dei cerchi per primi: se due scritte si coprono resta la prima
            var flat = new List<object>();
            for (int i = 0; i < 3; i++) flat.Add(D("type", "text", "at", new object[] { 0, i + 0.9, 0 }, "text", names[i], "color", colors[i]));
            flat.AddRange(dots(p => OnPlane(p.Turn, 1), MaxLabels));
            for (int i = 2; i >= 0; i--)
            {
                string r = (i + 1).ToString(inv);
                flat.Add(D("type", "curve", "name", names[i], "t", new object[] { 0, "2*pi", 181 }, "x", r + "*cos(t)", "y", r + "*sin(t)", "z", "-0.1", "width", 0.5, "color", colors[i]));
                flat.Add(D("type", "surface", "name", names[i], "u", new object[] { 0, "2*pi", 91 }, "v", new object[] { 0, i + 1, 2 }, "x", "v*cos(u)", "y", "v*sin(u)", "z", n(-0.2 - 0.1 * i), "color", colors[i], "opacity", new[] { 0.16, 0.1, 0.07 }[i]));
            }

            Func<object> axis = () => D("label", "", "range", new object[] { -Side, Side }, "length", 100);
            string legend = L.T("Celeste: risposte; arancione: funzioni. Un clic su un punto scrive domanda e risposta nella scheda Assistente. Il cursore sotto mostra dove finiranno se non le usi più.",
                                "Blue: answers; orange: functions. Click a point to write its question and answer in the Assistant tab. The slider below shows where they will end up if you stop using them.");
            if (grouped) legend = L.T("Dalla stessa parte stanno quelle sullo stesso argomento.", "Knowledge on the same topic is on the same side.") + " " + legend;
            return AiJson.Json.Serialize(D("title", title, "private", true, "frame", false, "axes", D("x", axis(), "y", axis(), "z", axis()), "show", 0,
                "params", new object[] { D("name", Days, "label", L.T("Giorni senza usarle", "Days without using them"), "min", 0, "max", MaxDays, "step", 1, "value", 0) }, "cards", cards,
                "views", new object[]
                {
                    D("name", L.T("Cervello 3D", "3D brain"), "note", L.T("Nel nucleo, al centro, le conoscenze più usate; verso la corteccia quelle che si allontanano.", "The most used knowledge is in the core, at the centre; what is drifting away is near the cortex.") + " " + legend,
                        "view", D("yaw", -20, "pitch", 22), "objects", brain),
                    D("name", L.T("Piatta", "Flat"), "note", L.T("Al centro le conoscenze più usate.", "The most used knowledge is at the centre.") + " " + legend, "flat", true, "objects", flat)
                }));
        }

        static string Cut(string s, int max)
        {
            s = (s ?? "").Trim();
            return s.Length <= max ? s : s.Substring(0, char.IsHighSurrogate(s[max - 1]) ? max - 1 : max) + "…";
        }
    }

    partial class Interp
    {
        bool brainMapHintShown;

        // Il vettore dell'argomento di ogni domanda. Quelli che mancano si calcolano sul PC, al massimo per un minuto: gli altri la
        // volta dopo. Su un altro thread, così Ctrl+C funziona. Se qualcosa non va la mappa si apre lo stesso, senza argomenti.
        void BrainTopics(List<BrainMap.Point> points)
        {
            var embed = BrainEmbedder();
            if (embed == null)
            {
                if (!brainMapHintShown && AiHook == null)
                    BrainNote(L.T("senza il modello degli embeddings la mappa non raggruppa per argomento: (docs-download) lo scarica, 640 MB", "without the embeddings model the map does not group by topic: (docs-download) downloads it, 640 MB"));
                brainMapHintShown = true;
                return;
            }
            string dir = Brain().Dir, name = BrainEmbedderName;
            var norms = points.OrderByDescending(p => p.Weight).Take(BrainMap.MaxPoints).Select(p => BrainStore.Normalize(p.Question)).ToList();
            var alive = points.Select(p => BrainStore.Normalize(p.Question)).ToList();
            var v = new BrainVectors(dir, name, embed, BrainVectors.TopicFile);
            var todo = v.Missing(norms);
            int done = 0;
            if (todo.Count > 0)
            {
                if (todo.Count > 16) BrainNote(L.F("cerco gli argomenti di {0} domande, sul PC...", "finding the topics of {0} questions, on this PC...", todo.Count));
                bool stop = false;
                object gate = new object();
                var ready = new List<KeyValuePair<string, float[]>>();
                var th = new Thread(() =>
                {
                    try
                    {
                        var mine = new BrainVectors(dir, name, embed, BrainVectors.TopicFile);
                        for (int i = 0; i < todo.Count && !stop; i += 16)
                        {
                            var part = todo.Skip(i).Take(16).ToList();
                            mine.Add(part);
                            lock (gate) ready.AddRange(part.Select(t => new KeyValuePair<string, float[]>(t, mine.Get(t))));
                        }
                        if (ready.Count > 0) BrainStore.Locked(() => mine.Save(alive));
                    }
                    catch (Exception) { }   // motore non partito, disco: si disegna con quello che c'è
                }) { IsBackground = true };
                th.Start();
                for (int i = 0; i < 600 && !th.Join(100); i++)
                    if (Interrupt) { stop = true; throw new LispInterrupted(); }
                stop = true;
                th.Join(5000);      // il tempo di finire il gruppo in corso e di salvare
                var got = new Dictionary<string, float[]>();
                lock (gate) foreach (var kv in ready) got[kv.Key] = kv.Value;
                done = got.Count;
                foreach (var p in points) got.TryGetValue(BrainStore.Normalize(p.Question), out p.Vector);
            }
            foreach (var p in points) if (p.Vector == null) p.Vector = v.Get(BrainStore.Normalize(p.Question));
            if (name == AiCatalog.Embedding.Id) foreach (var p in points) p.Vector = BrainMap.Centered(p.Vector);
            if (done < todo.Count)
                BrainNote(L.F("{0} domande sono ancora senza argomento: rilancia (brain-map) per continuare", "{0} questions still have no topic: run (brain-map) again to continue", todo.Count - done));
        }

        void BrainMapBuiltins()
        {
            Def("brain-map", 0, 0, a =>
            {
                var points = new List<BrainMap.Point>();
                BrainIo("brain-map", () =>
                {
                    var b = Brain();
                    var weights = b.Weights();
                    foreach (var k in BrainAll(b))
                    {
                        var w = b.Find(weights, k.Id);
                        points.Add(new BrainMap.Point
                        {
                            Id = k.Id, IsFn = k.IsFn, Learned = k.Learned, Weight = w.At(b.Now()), Uses = w.Uses, Question = k.Question,
                            Answer = k.IsFn ? k.Code : Printer.Print(k.Answer, false),
                            Note = L.F("peso oggi {0:0.00}, usata {1} volte", "weight today {0:0.00}, used {1} times", w.At(b.Now()), w.Uses) +
                                   (BrainExpired(k, b.Now()) ? ", " + L.T("scaduta", "expired") : "") + " · " +
                                   L.T("resta qui: l'assistente non la riceve", "it stays here: the assistant does not receive it")
                        });
                    }
                });
                if (points.Count == 0)
                {
                    BrainNote(L.T("la memoria è vuota: non c'è niente da disegnare", "the memory is empty: nothing to draw"));
                    return null;
                }
                BrainIo("brain-map", () => BrainTopics(points));
                string title = L.T("Memoria del Lisp", "Lisp memory");
                try { CallApp("CorbolZ", "scene", new List<string> { title, BrainMap.Scene(title, points) }); }
                catch (LispError e)
                {
                    // una CorbolZ di prima non conosce il comando
                    if (Regex.IsMatch(e.Message, "(comando sconosciuto|unknown command) \"scene\""))
                        throw new LispError("brain-map: " + L.T("serve una CorbolZ più nuova: aggiornala", "a newer CorbolZ is needed: update it"));
                    throw;
                }
                BrainNote(points.Count > BrainMap.MaxPoints
                    ? L.F("mappa aperta in CorbolZ: le {0} conoscenze più vicine su {1}", "map opened in CorbolZ: the nearest {0} pieces of knowledge out of {1}", BrainMap.MaxPoints, points.Count)
                    : L.F("mappa aperta in CorbolZ: {0} conoscenze", "map opened in CorbolZ: {0} pieces of knowledge", points.Count));
                return true;
            });
        }
    }
}
