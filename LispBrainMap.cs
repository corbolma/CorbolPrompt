// (brain-map): la memoria del Lisp disegnata in 3D, da esplorare in CorbolZ.
// Due viste, con i pulsanti in CorbolZ: un cervello in 3D e una mappa piatta con i cerchi di nucleo, vicine e lontane.
// Il centro è il nucleo: più una conoscenza pesa, più è vicina. Celeste = risposta, arancione = funzione; il punto è più grande se la si usa di più. Il clic su un punto
// scrive domanda e risposta nel riquadro dell'assistente di CorbolZ, solo da leggere: l'assistente non le riceve. La direzione dipende solo dalla domanda: una conoscenza resta sempre dalla stessa parte.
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
        public static double[] OnPlane(string id, double radius)
        {
            var d = Direction(id);
            double a = Math.Atan2(d[1], d[0]);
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
            var brain = dots(p => InBrain(Direction(p.Id), 1), MaxLabels / 2);
            brain.Add(Shell(L.T("tronco", "brainstem"), "(0.42-0.14*v)*cos(u)", "-0.75-0.45*v+(0.4-0.12*v)*sin(u)", "-1.2-1.75*v", 41, 21, 1, "#D9AE94", 1));
            brain.Add(Shell(L.T("cervelletto", "cerebellum"), "1.35*" + X + "*(1-0.12*exp(-(" + X + "/0.12)^2))*" + Grooves, "-1.75+0.85*" + Y + "*" + Grooves, "-1.72+0.62*" + Z + "*" + Grooves, 61, 121, "pi", "#C98080", 1));
            Func<double, string> n = v => v.ToString("0.####", inv);
            brain.Add(Shell(names[0], n(Wide * 0.28) + "*" + X, n(Long * 0.28) + "*" + Y, n(High * 0.28) + "*" + Z + "*" + Base, 41, 21, "pi", colors[0], 0.25));
            brain.Add(Shell(L.T("corteccia", "cortex"), n(Wide) + "*" + X + "*" + Skin, n(Long) + "*" + Y + "*" + Skin + "*(1-0.1*" + Y + "*" + A + ")", n(High) + "*" + Z + "*" + Skin + "*" + Base, 281, 161, "pi", "#FFC6BE", 0.48));

            // i nomi dei cerchi per primi: se due scritte si coprono resta la prima
            var flat = new List<object>();
            for (int i = 0; i < 3; i++) flat.Add(D("type", "text", "at", new object[] { 0, i + 0.9, 0 }, "text", names[i], "color", colors[i]));
            flat.AddRange(dots(p => OnPlane(p.Id, 1), MaxLabels));
            for (int i = 2; i >= 0; i--)
            {
                string r = (i + 1).ToString(inv);
                flat.Add(D("type", "curve", "name", names[i], "t", new object[] { 0, "2*pi", 181 }, "x", r + "*cos(t)", "y", r + "*sin(t)", "z", "-0.1", "width", 0.5, "color", colors[i]));
                flat.Add(D("type", "surface", "name", names[i], "u", new object[] { 0, "2*pi", 91 }, "v", new object[] { 0, i + 1, 2 }, "x", "v*cos(u)", "y", "v*sin(u)", "z", n(-0.2 - 0.1 * i), "color", colors[i], "opacity", new[] { 0.16, 0.1, 0.07 }[i]));
            }

            Func<object> axis = () => D("label", "", "range", new object[] { -Side, Side }, "length", 100);
            string legend = L.T("Celeste: risposte; arancione: funzioni. Un clic su un punto scrive domanda e risposta nella scheda Assistente. Il cursore sotto mostra dove finiranno se non le usi più.",
                                "Blue: answers; orange: functions. Click a point to write its question and answer in the Assistant tab. The slider below shows where they will end up if you stop using them.");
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
                            Id = k.Id, IsFn = k.IsFn, Weight = w.At(b.Now()), Uses = w.Uses, Question = k.Question,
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
