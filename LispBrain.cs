// La memoria (il "cervello") del Lisp: le risposte già avute non si chiedono di nuovo all'IA.
//   (know "domanda" :days 30 :fresh t)     la risposta dalla memoria; se non c'è la chiede all'IA e la impara
//   (learn "domanda" risposta :days 30)     insegna una risposta (testo o dati semplici), o corregge quella che c'è
//   (forget "domanda")                      la dimentica: cancella il suo file
//   (brain)                                 le conoscenze, dalla più vicina al nucleo alla più lontana
// Ogni conoscenza è un piccolo file .lisp leggibile in %LOCALAPPDATA%\Corbol\brain, comune a tutte le app Corbol.
// I pesi stanno a parte, in weights.txt: ogni uso aggiunge 1, senza usi il peso si dimezza ogni 30 giorni. Il peso
// decide il cerchio (nucleo, vicina, lontana); una conoscenza lontana non si cancella mai da sola.
// Si accende e si spegne nelle impostazioni dell'assistente (AiStore.Brain, uguale in tutte le app): da spenta
// (know) chiede sempre all'IA e non si impara niente; (brain) e (forget) restano, per vedere e cancellare.
// I file si leggono come dati: non si valutano mai. Password e chiavi non si imparano.
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Corbol;

namespace CorbolPrompt
{
    sealed class BrainWeight
    {
        public const double HalfLifeDays = 30, Max = 16;     // il massimo: anche la più usata, se non serve più, si allontana in pochi mesi
        public const double Core = 1.5, Near = 0.25;

        public double Weight;       // al momento dell'ultimo uso
        public DateTime Last;       // UTC
        public int Uses;

        public double At(DateTime now)
        {
            double days = Math.Max(0, (now - Last).TotalDays);   // orologio spostato indietro: niente pesi gonfiati
            return Weight * Math.Pow(0.5, days / HalfLifeDays);
        }

        public static string Ring(double w) { return w >= Core ? ":core" : w >= Near ? ":near" : ":far"; }
    }

    // I file della memoria: uno per conoscenza, più i pesi. Più app possono usarli insieme (mutex con nome).
    sealed class BrainStore
    {
        public readonly string Dir;
        public Func<DateTime> Now = () => DateTime.UtcNow;

        public BrainStore(string dir) { Dir = dir; }

        public static string DefaultDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Corbol", "brain"); }
        }

        string WeightsPath { get { return Path.Combine(Dir, "weights.txt"); } }

        // La stessa domanda scritta in un altro modo: maiuscole, spazi e punteggiatura di fine parola non contano.
        // Restano gli accenti e i segni dentro le parole (3.5, C++, c'è), che cambiano il significato.
        public static string Normalize(string q)
        {
            q = q.Replace('’', '\'').Normalize(NormalizationForm.FormC).ToLowerInvariant();
            q = Regex.Replace(q, "[\"«»“”¿¡]", " ");
            q = Regex.Replace(q, @"[?!.,;:…]+(?=\s|$)", " ");
            return Regex.Replace(q, @"\s+", " ").Trim();
        }

        // Nome del file: l'inizio della domanda, leggibile, e l'impronta di tutta la domanda
        public static string Id(string norm)
        {
            string slug = Regex.Replace(norm.Normalize(NormalizationForm.FormD), @"\p{M}", "");
            slug = Regex.Replace(slug, "[^a-z0-9]+", "-").Trim('-');
            if (slug.Length > 40) slug = slug.Substring(0, 40).Trim('-');
            using (var sha = SHA1.Create())
            {
                string hash = string.Concat(sha.ComputeHash(Encoding.UTF8.GetBytes(norm)).Take(6).Select(b => b.ToString("x2")));
                return slug.Length > 0 ? slug + "-" + hash : hash;
            }
        }

        public string FileOf(string id) { return Path.Combine(Dir, id + ".lisp"); }

        public string ReadText(string id)
        {
            string f = FileOf(id);
            return File.Exists(f) ? File.ReadAllText(f, Encoding.UTF8) : null;
        }

        public List<string> Ids()
        {
            return Directory.Exists(Dir) ? Directory.GetFiles(Dir, "*.lisp").Select(f => Path.GetFileNameWithoutExtension(f)).ToList() : new List<string>();
        }

        // Una conoscenza nuova parte da 1: vicina al nucleo, ci entra al primo uso. Riscritta, tiene il peso che ha.
        public void Write(string id, string text)
        {
            Locked(() =>
            {
                Directory.CreateDirectory(Dir);
                Replace(FileOf(id), text);
                var all = LoadWeights();
                if (!all.ContainsKey(id)) { all[id] = new BrainWeight { Weight = 1, Last = Now() }; SaveWeights(all); }
            });
        }

        public void Touch(string id)
        {
            Locked(() =>
            {
                var all = LoadWeights();
                var now = Now();
                var w = Find(all, id);
                all[id] = new BrainWeight { Weight = Math.Min(BrainWeight.Max, w.At(now) + 1), Last = now, Uses = w.Uses + 1 };
                SaveWeights(all);
            });
        }

        public bool Delete(string id)
        {
            if (!Directory.Exists(Dir)) return false;
            bool there = false;
            Locked(() =>
            {
                there = File.Exists(FileOf(id));
                if (there) File.Delete(FileOf(id));
                var all = LoadWeights();
                if (all.Remove(id)) SaveWeights(all);
            });
            return there;
        }

        public Dictionary<string, BrainWeight> Weights()
        {
            Dictionary<string, BrainWeight> all = null;
            Locked(() => all = LoadWeights());
            return all;
        }

        // Un file senza peso (messo a mano, o weights.txt perso) conta come imparato alla data del file
        public BrainWeight Find(Dictionary<string, BrainWeight> all, string id)
        {
            BrainWeight w;
            return all.TryGetValue(id, out w) ? w : new BrainWeight { Weight = 1, Last = File.GetLastWriteTimeUtc(FileOf(id)) };
        }

        Dictionary<string, BrainWeight> LoadWeights()
        {
            var all = new Dictionary<string, BrainWeight>(StringComparer.OrdinalIgnoreCase);
            if (!File.Exists(WeightsPath)) return all;
            var inv = CultureInfo.InvariantCulture;
            foreach (var line in File.ReadAllLines(WeightsPath, Encoding.UTF8))
            {
                var p = line.Split('\t');
                double w; DateTime t; int n;
                if (p.Length < 4 || !double.TryParse(p[1], NumberStyles.Float, inv, out w) || double.IsNaN(w) || !int.TryParse(p[3], out n)
                    || !DateTime.TryParse(p[2], inv, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out t)) continue;
                all[p[0]] = new BrainWeight { Weight = Math.Max(0, Math.Min(BrainWeight.Max, w)), Last = t, Uses = n };
            }
            return all;
        }

        void SaveWeights(Dictionary<string, BrainWeight> all)
        {
            var inv = CultureInfo.InvariantCulture;
            Replace(WeightsPath, string.Concat(all.OrderBy(kv => kv.Key, StringComparer.Ordinal).Select(kv =>
                kv.Key + "\t" + kv.Value.Weight.ToString("0.####", inv) + "\t" + kv.Value.Last.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", inv) + "\t" + kv.Value.Uses.ToString(inv) + "\n")));
        }

        // Mai un file scritto a metà: prima uno provvisorio, poi lo scambio
        static void Replace(string path, string text)
        {
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, text, new UTF8Encoding(false));
            if (File.Exists(path)) File.Replace(tmp, path, null); else File.Move(tmp, path);
        }

        static void Locked(Action a)
        {
            using (var m = new Mutex(false, @"Local\Corbol.brain"))
            {
                bool mine;
                try { mine = m.WaitOne(5000); }
                catch (AbandonedMutexException) { mine = true; }   // un'app chiusa a metà: i file sono comunque interi
                if (!mine) throw new IOException(L.T("la memoria è occupata da un'altra app Corbol", "the memory is in use by another Corbol app"));
                try { a(); } finally { m.ReleaseMutex(); }
            }
        }
    }

    partial class Interp
    {
        // Per i test: cartella, data e accensione della memoria
        public string BrainDir;
        public Func<DateTime> BrainClock;
        public Func<bool> BrainOnHook;

        bool brainHintShown;

        bool BrainOn { get { return BrainOnHook != null ? BrainOnHook() : AiStore.Brain; } }

        BrainStore Brain()
        {
            var b = new BrainStore(BrainDir ?? BrainStore.DefaultDir);
            if (BrainClock != null) b.Now = BrainClock;
            return b;
        }

        // Domande con una risposta che cambia nel tempo: si impara solo se si dice per quanti giorni vale (:days)
        static readonly Regex BrainVolatileRx = new Regex(
            @"(?<!\p{L})(oggi|ieri|domani|adesso|in questo momento|attual\p{L}*|che or[ae]|ultimissim\p{L}*|notizi[ae]|meteo|prezz[oi]|quotazion[ei]|" +
            @"today|yesterday|tomorrow|now|current(ly)?|latest|news|weather|prices?|what time)(?!\p{L})", RegexOptions.IgnoreCase);
        // Segnaposti dei segreti: valgono solo per questa sessione e non tornano mai in chiaro
        static readonly Regex BrainHiddenRx = new Regex(@"\[(SEGRETO|PASSWORD|CHIAVE_PRIVATA)_\d+\]");
        const string BrainUnsure = "[?]";

        void BrainBuiltins()
        {
            Def("know", 1, -1, a => Know(Str(a[0]), KeyArg(a, 1, ":days", null), KeyArg(a, 1, ":fresh", null) != null));

            Def("learn", 2, -1, a =>
            {
                string q = BrainQuestion("learn", Str(a[0]));
                string expires = BrainExpires("learn", KeyArg(a, 2, ":days", null));
                if (!BrainOn) throw new LispError("learn: " + L.T("la memoria è spenta (impostazioni dell'assistente)", "the memory is off (assistant settings)"));
                if (BrainSecret(q) || BrainSecret(Printer.Print(a[1], false)))
                    throw new LispError("learn: " + L.T("contiene una password o una chiave: non si impara", "it contains a password or a key: not learned"));
                BrainIo("learn", () => BrainLearn(q, a[1], expires, "user"));
                return a[1];
            });

            Def("forget", 1, 1, a =>
            {
                string q = BrainQuestion("forget", Str(a[0]));
                bool gone = false;
                BrainIo("forget", () => gone = Brain().Delete(BrainStore.Id(BrainStore.Normalize(q))));
                return gone ? (object)true : null;
            });

            Def("brain", 0, 0, a =>
            {
                var rows = new List<KeyValuePair<double, object>>();
                BrainIo("brain", () =>
                {
                    var b = Brain();
                    var weights = b.Weights();
                    foreach (var id in b.Ids())
                    {
                        var k = BrainRead(b, id);
                        if (k == null) continue;   // file rovinato o altro
                        var w = b.Find(weights, id);
                        double now = w.At(b.Now());
                        rows.Add(new KeyValuePair<double, object>(now, ToList(new List<object>
                        {
                            Intern(":question"), k.Question, Intern(":ring"), Intern(BrainWeight.Ring(now)), Intern(":weight"), Math.Round(now, 2),
                            Intern(":uses"), (long)w.Uses, Intern(":last"), w.Last.ToLocalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                            Intern(":expires"), k.Expires, Intern(":file"), b.FileOf(id)
                        }, null)));
                    }
                });
                return ToList(rows.OrderByDescending(r => r.Key).Select(r => r.Value).ToList(), null);
            });
        }

        object Know(string question, object days, bool fresh)
        {
            string q = BrainQuestion("know", question), expires = BrainExpires("know", days);
            bool on = BrainOn;
            if (on && !fresh)
            {
                BrainItem k = null;
                string ring = null;
                try
                {
                    var b = Brain();
                    string norm = BrainStore.Normalize(q), id = BrainStore.Id(norm);
                    k = BrainRead(b, id);
                    if (k != null && (BrainStore.Normalize(k.Question) != norm || BrainExpired(k, b.Now()))) k = null;
                    if (k != null)
                    {
                        ring = BrainWeight.Ring(b.Find(b.Weights(), id).At(b.Now()));
                        b.Touch(id);
                    }
                }
                catch (IOException) { }                     // la memoria non si legge o il peso non si scrive: si va avanti lo stesso
                catch (UnauthorizedAccessException) { }
                if (k != null)
                {
                    BrainNote(ring == ":core" ? L.T("dalla memoria (nucleo)", "from memory (core)")
                            : ring == ":far" ? L.T("dalla memoria (lontana: si riavvicina)", "from memory (far: it moves closer)")
                            : L.T("dalla memoria (vicina)", "from memory (near)"));
                    return k.Answer;
                }
            }

            var req = new AiRequest
            {
                System = "You are called from a CorbolPrompt Lisp program running on Windows; the answer goes back to the program as a string. Answer briefly, in plain text without markdown, in the language of the question. " +
                         "The answer is saved and reused whenever the same question is asked again, so it must stand on its own. If you are not sure of it, or if it depends on the current date, on recent events or on this " +
                         "computer, start the reply with " + BrainUnsure + " and then answer as well as you can: it will not be saved."
            };
            req.Messages.Add(new AiMessage("user", q));
            // senza ricerca su internet: un testo trovato in rete non deve restare nella memoria
            string answer = AiText(req, false).Trim();
            bool unsure = answer.StartsWith(BrainUnsure, StringComparison.Ordinal);
            if (unsure) answer = answer.Substring(BrainUnsure.Length).Trim();

            if (!on)
            {
                if (!brainHintShown) BrainNote(L.T("la memoria è spenta: chiesto all'IA, non imparato (si accende nelle impostazioni dell'assistente)", "the memory is off: asked the AI, not learned (turn it on in the assistant settings)"));
                brainHintShown = true;
            }
            else if (answer.Length == 0) { }
            else if (BrainSecret(q) || BrainSecret(answer)) BrainNote(L.T("non imparato: contiene una password o una chiave", "not learned: it contains a password or a key"));
            else if (expires == null && unsure) BrainNote(L.T("non imparato: l'IA non è sicura, o la risposta può cambiare", "not learned: the AI is not sure, or the answer may change"));
            else if (expires == null && BrainVolatileRx.IsMatch(q)) BrainNote(L.T("non imparato: la risposta cambia nel tempo (con :days 7 vale 7 giorni)", "not learned: the answer changes over time (with :days 7 it lasts 7 days)"));
            else
            {
                // la risposta c'è già: se non si riesce a salvarla lo si dice e basta
                string problem = null;
                try { BrainLearn(q, answer, expires, AiHook != null ? "test" : AiSettings.Provider); }
                catch (IOException e) { problem = e.Message; }
                catch (UnauthorizedAccessException e) { problem = e.Message; }
                BrainNote(problem == null ? L.T("chiesto all'IA e imparato", "asked the AI and learned") : L.F("non imparato: {0}", "not learned: {0}", problem));
            }
            return answer;
        }

        sealed class BrainItem { public string Question, Expires; public object Answer; }

        // Il file come dati (mai valutato); null se non c'è o non è una conoscenza
        BrainItem BrainRead(BrainStore b, string id)
        {
            string text = b.ReadText(id);
            if (text == null) return null;
            object form;
            try { form = new Reader(this, text).Read(); }
            catch (LispIncomplete) { return null; }
            catch (LispError) { return null; }
            var k = new BrainItem();
            bool answered = false;
            for (var c = form as Cons; c != null && c.Cdr is Cons; c = ((Cons)c.Cdr).Cdr as Cons)
            {
                var key = c.Car as Sym;
                object v = ((Cons)c.Cdr).Car;
                if (key == null) return null;
                if (key.Name == ":question") k.Question = v as string;
                else if (key.Name == ":expires") k.Expires = v as string;
                else if (key.Name == ":answer") { k.Answer = v; answered = true; }
            }
            return k.Question != null && answered ? k : null;
        }

        void BrainLearn(string q, object answer, string expires, string source)
        {
            // deve tornare uguale quando si rilegge: niente funzioni, tabelle hash, stream
            string printed = Printer.Print(answer, true);
            bool same;
            try { same = IsEqual(new Reader(this, printed).Read(), answer); }
            catch (LispIncomplete) { same = false; }
            catch (LispError) { same = false; }
            if (!same) throw new LispError("learn: " + L.T("si imparano solo testi, numeri e liste", "only text, numbers and lists can be learned"));
            var b = Brain();
            var sb = new StringBuilder("; Corbol brain: one piece of knowledge, read as data\n");
            sb.Append("(:question ").Append(Printer.Print(q, true));
            sb.Append("\n :answer ").Append(printed);
            sb.Append("\n :source ").Append(Printer.Print(source, true));
            sb.Append("\n :learned ").Append(Printer.Print(b.Now().ToLocalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), true));
            if (expires != null) sb.Append("\n :expires ").Append(Printer.Print(expires, true));
            b.Write(BrainStore.Id(BrainStore.Normalize(q)), sb.Append(")\n").ToString());
        }

        static string BrainQuestion(string fn, string q)
        {
            q = q.Trim();
            if (BrainStore.Normalize(q).Length == 0) throw new LispError(fn + ": " + L.T("la domanda è vuota", "the question is empty"));
            return q;
        }

        // :days n → l'ultimo giorno in cui vale
        string BrainExpires(string fn, object days)
        {
            if (days == null) return null;
            int n = Num.Is(days) ? Num.ToInt(days) : 0;
            if (n < 1 || n > 36500) throw new LispError(fn + ": " + L.T(":days vuole un numero di giorni, da 1 in su", ":days takes a number of days, 1 or more"));
            return Brain().Now().ToLocalTime().AddDays(n).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        static bool BrainExpired(BrainItem k, DateTime now)
        {
            return k.Expires != null && string.CompareOrdinal(now.ToLocalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), k.Expires) > 0;
        }

        // Gli stessi schemi che nascondono password e chiavi ai servizi in rete
        static bool BrainSecret(string text)
        {
            if (BrainHiddenRx.IsMatch(text)) return true;
            var a = new Anonymizer(Anonymizer.Standard);
            a.Apply(text);
            return a.Entries().Any(e => e.Secret);
        }

        static void BrainIo(string fn, Action a)
        {
            try { a(); }
            catch (IOException e) { throw new LispError(fn + ": " + e.Message); }
            catch (UnauthorizedAccessException e) { throw new LispError(fn + ": " + e.Message); }
        }

        void BrainNote(string text)
        {
            FreshLine();
            Write("\x1b[2m; " + text + "\x1b[0m\n");
            AtLineStart = true;
        }
    }
}
