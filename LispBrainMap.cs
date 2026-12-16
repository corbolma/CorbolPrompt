// (brain-map): la memoria del Lisp disegnata in 3D, da esplorare in CorbolZ.
// Il centro è il nucleo: più una conoscenza pesa, più è vicina. Le tre sfere trasparenti sono i confini di nucleo,
// vicine e lontane. Celeste = risposta, arancione = funzione; il punto è più grande se la si usa di più. Il clic su un punto
// mostra la domanda e la risposta. La direzione dipende solo dalla domanda: una conoscenza resta sempre dalla stessa parte.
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
        public const int MaxLabels = 30, MaxPoints = 4000;
        const double Side = 3.1;

        public sealed class Point
        {
            public string Id, Label, Detail;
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

        public static string Scene(string title, List<Point> points)
        {
            var inv = CultureInfo.InvariantCulture;
            var all = points.OrderByDescending(p => p.Weight).ThenBy(p => p.Id, StringComparer.Ordinal).Take(MaxPoints).ToList();
            var named = new HashSet<Point>(all.Take(MaxLabels));
            var objects = new List<object>();
            string[] names = { L.T("nucleo", "core"), L.T("vicine", "near"), L.T("lontane", "far") }, colors = { "#FFD84A", "#7CDB5A", "#8090B0" };
            // i nomi dei cerchi per primi: se due scritte si coprono resta la prima
            for (int i = 0; i < 3; i++)
                objects.Add(D("type", "text", "at", new object[] { 0, 0, i + 1 }, "text", names[i], "color", colors[i]));
            foreach (bool fn in new[] { false, true })
                for (int size = 0; size < 3; size++)
                {
                    var g = all.Where(p => p.IsFn == fn && (p.Uses >= 10 ? 2 : p.Uses >= 3 ? 1 : 0) == size).ToList();
                    if (g.Count == 0) continue;
                    objects.Add(D("type", "points", "name", fn ? L.T("Funzione", "Function") : L.T("Risposta", "Answer"),
                        "data", D("rows", g.Select(p => (object)Direction(p.Id).Select(x => (object)Math.Round(x * Radius(p.Weight), 4)).ToArray()).ToArray(),
                                  "labels", g.Select(p => named.Contains(p) ? p.Label : "").ToArray(), "details", g.Select(p => p.Detail).ToArray()),
                        "x", "c1", "y", "c2", "z", "c3", "size", new[] { 1.1, 1.7, 2.4 }[size], "color", fn ? "#FF8C28" : "#4FB3FF"));
                }
            // dalla più piccola: le trasparenti si disegnano in ordine e quella di fuori non deve coprire le altre
            for (int i = 0; i < 3; i++)
            {
                string r = (i + 1).ToString(inv);
                objects.Add(D("type", "surface", "name", names[i], "u", new object[] { 0, "2*pi", 49 }, "v", new object[] { 0, "pi", 25 },
                    "x", r + "*sin(v)*cos(u)", "y", r + "*sin(v)*sin(u)", "z", r + "*cos(v)", "color", colors[i], "opacity", new[] { 0.16, 0.1, 0.07 }[i]));
            }
            Func<object> axis = () => D("label", "", "range", new object[] { -Side, Side }, "length", 100);
            return AiJson.Json.Serialize(D("title", title, "private", true, "frame", false,
                "note", L.T("Al centro le conoscenze più usate. Celeste: risposte; arancione: funzioni. Un clic su un punto ne mostra la domanda e la risposta.",
                            "The most used knowledge is at the centre. Blue: answers; orange: functions. Click a point to see its question and answer."),
                "axes", D("x", axis(), "y", axis(), "z", axis()), "view", D("yaw", -60, "pitch", 20), "objects", objects));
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
                            Id = k.Id, IsFn = k.IsFn, Weight = w.At(b.Now()), Uses = w.Uses, Label = BrainMap.Short(k.Question, 30),
                            Detail = BrainMap.Short(k.Question, 120) + "  →  " + BrainMap.Short(k.IsFn ? "(" + k.Signature + ")" : Printer.Print(k.Answer, false), 160) +
                                     "   (" + L.F("peso {0:0.00}, usata {1} volte", "weight {0:0.00}, used {1} times", w.At(b.Now()), w.Uses) +
                                     (BrainExpired(k, b.Now()) ? ", " + L.T("scaduta", "expired") : "") + ")"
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
