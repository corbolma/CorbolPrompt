// Le funzioni nella memoria del Lisp (LispBrain.cs): (know "quanto fa l'IVA al 22% su 100?") insegna a calcolarla per
// qualsiasi importo, senza più chiederla all'IA.
//   - I valori scritti nella domanda (numeri, testi tra virgolette) sono i posti da riempire: la stessa domanda con altri
//     valori si riconosce sul PC e chiama la funzione salvata.
//   - Se l'IA dice che la risposta è un calcolo ([fn]), una seconda richiesta le fa scrivere la funzione, la chiamata e tre
//     esempi. Si impara solo se il codice è puro, gli esempi tornano e il risultato va d'accordo con la prima risposta.
//   - Il codice gira sempre in un Lisp nuovo e chiuso: niente file, rete, programmi, ora, caso, variabili della sessione;
//     al massimo 5 secondi. Vale anche se qualcuno cambia il file a mano.
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Corbol;

namespace CorbolPrompt
{
    // Un valore scritto nella domanda
    sealed class BrainSlot
    {
        public int Start, Len;
        public bool IsText;
        public object Value;        // null = numero ambiguo (1.000: mille o uno?) o codice (0039)

        // Testi tra virgolette, o numeri non attaccati a lettere (H2O e 5km no); il meno solo se non è una sottrazione
        static readonly Regex Rx = new Regex(
            "(?<q>«[^»]+»|“[^”]+”|\"[^\"]+\"|(?<![\\p{L}\\p{N}])'[^']+'(?![\\p{L}\\p{N}]))" +
            "|(?<![\\p{L}\\p{N}.,])(?<n>(?:(?<=^|[\\s(])-)?\\d+(?:[.,]\\d+)*)(?![\\p{L}\\p{N}])");

        public static List<BrainSlot> Find(string text)
        {
            return Rx.Matches(text).Cast<Match>().Select(m => new BrainSlot
            {
                Start = m.Index, Len = m.Length, IsText = m.Groups["q"].Success,
                Value = m.Groups["q"].Success ? m.Value.Substring(1, m.Length - 2) : Number(m.Value)
            }).ToList();
        }

        // I numeri come si scrivono in italiano e in inglese; null se non è chiaro quale dei due
        public static object Number(string s)
        {
            bool neg = s.StartsWith("-");
            if (neg) s = s.Substring(1);
            var inv = CultureInfo.InvariantCulture;
            object v;
            if (Regex.IsMatch(s, @"^\d+$"))
            {
                if (s.Length > 1 && s[0] == '0') return null;
                v = Num.Norm(BigInteger.Parse(s, inv));
            }
            else if (Regex.IsMatch(s, @"^\d{1,3}(\.\d{3}){2,}$|^\d{1,3}(,\d{3}){2,}$")) v = Num.Norm(BigInteger.Parse(s.Replace(".", "").Replace(",", ""), inv));
            else if (Regex.IsMatch(s, @"^\d{1,3}(\.\d{3})+,\d+$")) v = double.Parse(s.Replace(".", "").Replace(',', '.'), inv);
            else if (Regex.IsMatch(s, @"^\d{1,3}(,\d{3})+\.\d+$")) v = double.Parse(s.Replace(",", ""), inv);
            else if (Regex.IsMatch(s, @"^\d+[.,]\d+$") && !Regex.IsMatch(s, @"^[1-9]\d{0,2}[.,]\d{3}$")) v = double.Parse(s.Replace(',', '.'), inv);
            else return null;
            if (!neg) return v;
            return v is double ? (object)(-(double)v) : Num.Norm(-(v is long ? new BigInteger((long)v) : (BigInteger)v));
        }

        public static bool SameValue(object a, object b)
        {
            if (a == null || b == null) return false;
            if (a is string || b is string) return a is string && b is string && (string)a == (string)b;
            return Num.Is(a) && Num.Is(b) && Num.Compare(a, b) == 0;
        }

        // La domanda con i posti al posto dei valori usati; gli altri numeri restano scritti (contano)
        public static string Template(string text, List<BrainSlot> slots, IEnumerable<int> used)
        {
            var sb = new StringBuilder();
            int pos = 0;
            for (int i = 0; i < slots.Count; i++)
            {
                if (!used.Contains(i)) continue;
                sb.Append(text, pos, slots[i].Start - pos).Append(slots[i].IsText ? "¶" : "§");
                pos = slots[i].Start + slots[i].Len;
            }
            sb.Append(text, pos, text.Length - pos);
            return BrainStore.Canonical(BrainStore.Normalize(sb.ToString()));
        }

        // È la stessa domanda con altri valori? values = i valori nell'ordine dei parametri (null dentro = ambiguo)
        public static bool SameTask(string known, int[] args, string q, out object[] values)
        {
            values = null;
            if (args == null) return false;
            var ks = Find(known);
            var qs = Find(q);
            if (ks.Count != qs.Count || args.Any(i => i < 0 || i >= ks.Count || ks[i].IsText != qs[i].IsText)) return false;
            if (Template(known, ks, args) != Template(q, qs, args)) return false;
            values = args.Select(i => qs[i].Value).ToArray();
            return true;
        }

        // A quale posto della domanda corrisponde ogni argomento; null se uno non c'è, o c'è due volte (22% di 22)
        public static int[] Map(List<BrainSlot> slots, IEnumerable<object> args)
        {
            var map = new List<int>();
            foreach (var a in args)
            {
                var at = Enumerable.Range(0, slots.Count).Where(i => SameValue(slots[i].Value, a)).ToList();
                if (at.Count != 1 || map.Contains(at[0])) return null;
                map.Add(at[0]);
            }
            return map.Count > 0 ? map.ToArray() : null;
        }
    }

    partial class Interp
    {
        const string BrainFnMark = "[fn]";
        const int BrainFnAttempts = 2, BrainFnSeconds = 5, BrainFnMaxCode = 6000;

        // Oltre a systemFns e scrapeDenied: quello che non dà sempre lo stesso risultato, o non serve a un calcolo
        static readonly HashSet<string> impureFns = new HashSet<string>
        {
            "now", "random", "get-universal-time", "get-internal-real-time", "sleep", "time", "every-fn", "hist", "help", "apropos", "read-line", "read-char", "peek-char", "listen"
        };

        static bool BrainForbidden(string name) { return systemFns.Contains(name) || scrapeDenied.Contains(name) || impureFns.Contains(name); }

        // Esegue la definizione e le chiamate in un Lisp nuovo e chiuso. LispError (in inglese, può leggerlo il modello) se non va.
        List<object> BrainRun(string code, string name, IEnumerable<string> calls)
        {
            var sub = new Interp();
            if (sub.Intern(name).Function != null) throw new LispError("the name " + name + " already exists, choose another one");
            foreach (var f in systemFns.Concat(scrapeDenied).Concat(impureFns)) sub.Intern(f).Function = null;
            sub.WebAllow = u => false;
            sub.Out = s => { };
            bool done = false;
            var clock = Stopwatch.StartNew();
            var watcher = new Thread(() => { while (!done) { if (Interrupt || clock.Elapsed.TotalSeconds > BrainFnSeconds) sub.Interrupt = true; Thread.Sleep(20); } }) { IsBackground = true };
            watcher.Start();
            var results = new List<object>();
            try
            {
                sub.Eval(new Reader(sub, code).Read(), sub.Global);
                foreach (var call in calls)
                {
                    string printed = Printer.Print(sub.Eval(new Reader(sub, call).Read(), sub.Global), true);
                    // il risultato passa da un Lisp all'altro come testo: solo dati semplici
                    results.Add(CleanStrings(new Reader(this, printed).Read()));
                }
            }
            catch (LispInterrupted) { if (Interrupt) throw; throw new LispError("it takes more than " + BrainFnSeconds + " seconds"); }
            catch (LispIncomplete) { throw new LispError("the code or its result is incomplete"); }
            catch (LispError) { throw; }
            catch (Exception e) { throw new LispError("wrong kind of value (" + e.GetType().Name + ")"); }
            finally { done = true; }
            return results;
        }

        static string BrainCall(string name, IEnumerable<object> values) { return "(" + name + string.Concat(values.Select(v => " " + Printer.Print(v, true))) + ")"; }

        // Il risultato della funzione salvata, o false se non sa rispondere per questi valori
        bool BrainCompute(BrainItem k, object[] values, out object result)
        {
            result = null;
            if (values == null || values.Length == 0 || values.Any(v => v == null)) return false;
            try
            {
                if (BrainCheckCode(new Reader(this, k.Code).Read(), k.Code) != null) return false;
                result = BrainRun(k.Code, k.FnName, new[] { BrainCall(k.FnName, values) })[0];
                return result != null;
            }
            catch (LispIncomplete) { return false; }
            catch (LispError) { return false; }
        }

        // null se la definizione va bene, altrimenti il problema (in inglese, per il modello)
        string BrainCheckCode(object form, string code)
        {
            var c = form as Cons;
            if (c == null || c.Car != Intern("defun") || ListItems(c).Count < 4 || !(ListItems(c)[1] is Sym)) return "The first form must be (defun name (parameters) ...).";
            if (code.Length > BrainFnMaxCode) return "The function is too long.";
            var bad = UsedSymbols(form).Select(s => s.Name).Where(BrainForbidden).Distinct().ToList();
            if (RepeatingEvery(form)) bad.Add("every");
            return bad.Count > 0 ? "The function must be pure: do not use " + string.Join(", ", bad) + "." : null;
        }

        // Dal nome e dai parametri della defun: "iva aliquota importo"
        static string BrainSignature(object form)
        {
            var l = ListItems(form);
            return l.Count > 2 ? Printer.Print(l[1], true) + string.Concat(ListItems(l[2]).Select(p => " " + Printer.Print(p, true))) : null;
        }

        // La funzione scritta dall'IA per questa domanda, provata; null se non si può imparare. result = la risposta a questa domanda
        BrainItem BrainWriteFn(string q, string answer, out object result)
        {
            result = null;
            var slots = BrainSlot.Find(q);
            var req = new AiRequest
            {
                System = LispDialect() + "\n\nYou turn one question into a small reusable function. Reply with only one ```lisp block that contains, in this order:\n" +
                         "1. one (defun name (parameters) ...) that gives the answer for any values. It is pure: no input or output, no date or time, no random, no system functions; helper functions go inside it with labels or flet. " +
                         "It returns the answer itself, a number or a short string in the language of the question, never t or nil; round away floating point noise. It calls (error \"...\") for values it cannot handle. " +
                         "No data that may change in the code (exchange rates, prices, tax rates that are not in the question).\n" +
                         "2. the call for this question, with literal values exactly as listed.\n" +
                         "3. three more calls with different values, also unusual ones, each followed by its expected result, worked out by hand and not from the code. For example: (vat 10 50) 5 (vat 4 200) 8 (vat 22 0) 0\n" +
                         "If the question cannot become such a function, reply NO."
            };
            req.Messages.Add(new AiMessage("user", "Question: " + q + "\nValues: " + string.Join(" ", slots.Where(s => s.Value != null).Select(s => Printer.Print(s.Value, true))) + "\nAnswer given: " + answer));
            for (int attempt = 1; attempt <= BrainFnAttempts; attempt++)
            {
                string reply = AiText(req, false), problem;
                if (reply.Trim().StartsWith("NO", StringComparison.Ordinal) && reply.IndexOf('(') < 0) return null;
                var k = BrainTryFn(LispBlock(reply), q, slots, answer, out result, out problem);
                if (k != null) return k;
                req.Messages.Add(new AiMessage("assistant", reply));
                req.Messages.Add(new AiMessage("user", problem + "\nReply again with the whole corrected ```lisp block."));
            }
            result = null;
            return null;
        }

        BrainItem BrainTryFn(string block, string q, List<BrainSlot> slots, string answer, out object result, out string problem)
        {
            result = null;
            var forms = new List<object>();
            string code = null;
            try
            {
                var rd = new Reader(this, block);
                for (var f = rd.Read(); f != Reader.Eof; f = rd.Read()) { forms.Add(f); if (code == null) code = block.Substring(0, rd.Pos).Trim(); }
            }
            catch (LispIncomplete) { problem = "The block is incomplete: the parentheses are not balanced."; return null; }
            catch (LispError e) { problem = "The block cannot be read: " + e.Message; return null; }
            if (forms.Count < 6 || forms.Count % 2 != 0) { problem = "The block must contain the defun, the call for this question, and at least two more calls, each followed by its expected result."; return null; }
            problem = BrainCheckCode(forms[0], code);
            if (problem != null) return null;
            var name = (Sym)ListItems(forms[0])[1];

            Func<object, bool> isCall = f => f is Cons && ((Cons)f).Car == name && ListItems(f).Skip(1).All(x => x is string || Num.Is(x));
            for (int i = 1; i < forms.Count; i = i == 1 ? 2 : i + 2)
                if (!isCall(forms[i])) { problem = Printer.Print(forms[i], true) + " must be a call of " + name.Name + " with literal numbers or strings."; return null; }
            var map = BrainSlot.Map(slots, ListItems(forms[1]).Skip(1));
            if (map == null) { problem = "Every argument of the first call must be one of the values listed, each used once, as written."; return null; }

            List<object> got;
            var calls = new List<string> { Printer.Print(forms[1], true) };
            for (int i = 2; i < forms.Count; i += 2) calls.Add(Printer.Print(forms[i], true));
            try { got = BrainRun(code, name.Name, calls); }
            catch (LispError e) { problem = "Running it signals an error: " + e.Message; return null; }
            for (int i = 1; i < calls.Count; i++)
            {
                var expected = forms[2 * i + 1];
                if (!BrainNearly(got[i], expected)) { problem = calls[i] + " returns " + Printer.Print(got[i], true) + ", but the expected result is " + Printer.Print(expected, true) + ". Work out which one is right."; return null; }
            }
            if (!(got[0] is string) && !Num.Is(got[0])) { problem = calls[0] + " returns " + Printer.Print(got[0], true) + ", not a number or a string."; return null; }
            if (!BrainAgrees(got[0], answer)) { problem = calls[0] + " returns " + Printer.Print(got[0], true) + ", but the answer given was: " + Shorten(answer, 300) + "\nWork out which one is right. If the function is right, reply NO."; return null; }
            result = got[0];
            return new BrainItem { Question = Regex.Replace(q, @"\s+", " "), Code = code, Signature = BrainSignature(forms[0]), Args = map };
        }

        static bool BrainNearly(object a, object b)
        {
            if (!Num.Is(a) || !Num.Is(b)) return a is string && b is string && (string)a == (string)b;
            double x = Num.Dbl(a), y = Num.Dbl(b);
            return Num.Compare(a, b) == 0 || Math.Abs(x - y) <= 1e-6 * Math.Max(Math.Abs(x), Math.Abs(y));
        }

        // Il risultato compare nella prima risposta? Un numero anche arrotondato, o scritto all'italiana
        static bool BrainAgrees(object r, string answer)
        {
            if (r is string)
            {
                string a = BrainStore.Normalize(answer), b = BrainStore.Normalize((string)r);
                return b.Length > 0 && (a.Contains(b) || b.Contains(a));
            }
            double x = Math.Abs(Num.Dbl(r));
            foreach (Match m in Regex.Matches(answer, @"\d+(?:[.,]\d+)*"))
            {
                // tutte le letture possibili: 1.234 = milleduecentotrentaquattro o uno virgola...
                foreach (var t in new[] { m.Value.Replace(",", ""), m.Value.Replace(".", "").Replace(',', '.') })
                {
                    double v;
                    if (!double.TryParse(t, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out v)) continue;
                    int dot = t.IndexOf('.');
                    double half = dot < 0 ? 1e-9 * Math.Max(1, v) : 0.5 * Math.Pow(10, -(t.Length - dot - 1)) * 1.0001;
                    if (Math.Abs(v - x) <= half) return true;
                }
            }
            return false;
        }

        void BrainLearnFn(BrainItem k, string q, string expires, string source)
        {
            var b = Brain();
            bool alias;
            var old = BrainFind(BrainAll(b), q, b.Now(), out alias, true);
            if (old != null && alias) { BrainDropAlias(b, old, q); old = null; }
            k.Id = old != null ? old.Id : "fn-" + BrainStore.Id(BrainSlot.Template(k.Question, BrainSlot.Find(k.Question), k.Args));
            k.Expires = expires; k.Source = source;
            k.Learned = b.Now().ToLocalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            BrainSave(b, k);
        }
    }
}
