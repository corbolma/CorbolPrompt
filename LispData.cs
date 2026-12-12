// Dati strutturati nel Lisp di CorbolPrompt: JSON, l'output di PowerShell come liste di plist (ps),
// le keyword usate come funzioni (:name riga), le funzioni per lavorare sulle righe
// (take, drop, sort-by, group-by, count-by, sum-by, select) e la stampa a tabella (table).
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Numerics;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace CorbolPrompt
{
    partial class Interp
    {
        // ---------- keyword come funzioni: (:name riga) = (getf riga :name) ----------

        readonly Dictionary<Sym, Builtin> keywordFns = new Dictionary<Sym, Builtin>();

        LispFn KeywordFn(Sym k)
        {
            Builtin b;
            lock (keywordFns)
            {
                if (keywordFns.TryGetValue(k, out b)) return b;
                b = new Builtin { Name = k.Name, Min = 1, Max = 2, F = a => GetField(a[0], k, a.Length > 1 ? a[1] : null) };
                keywordFns[k] = b;
            }
            return b;
        }

        // Il valore di un campo in una plist, una tabella hash o una struttura
        object GetField(object o, Sym key, object def)
        {
            if (o == null) return def;
            if (o is Cons)
            {
                for (object l = o; l is Cons && ((Cons)l).Cdr is Cons; l = ((Cons)((Cons)l).Cdr).Cdr)
                    if (((Cons)l).Car == key) return ((Cons)((Cons)l).Cdr).Car;
                return def;
            }
            var ht = o as Dictionary<object, object>;
            if (ht != null)
            {
                object v;
                if (ht.TryGetValue(key, out v)) return v;
                if (ht.TryGetValue(key.Name.Substring(1), out v)) return v;
                return def;
            }
            var st = o as LispStruct;
            if (st != null)
            {
                string n = key.Name.Substring(1);
                for (int i = 0; i < st.Type.Slots.Length; i++) if (st.Type.Slots[i].Name == n) return st.Slots[i];
                return def;
            }
            throw new LispError(key.Name + ": " + Printer.Print(o, true) + " non è una plist, una tabella hash o una struttura");
        }

        // Una plist: (:chiave valore :chiave valore ...)
        static bool IsPlist(object o)
        {
            var c = o as Cons;
            if (c == null) return false;
            for (object l = o; l != null; l = ((Cons)((Cons)l).Cdr).Cdr)
            {
                var lc = l as Cons;
                if (lc == null || !(lc.Car is Sym) || !((Sym)lc.Car).IsKeyword || !(lc.Cdr is Cons)) return false;
            }
            return true;
        }

        static List<KeyValuePair<Sym, object>> PlistPairs(object o)
        {
            var r = new List<KeyValuePair<Sym, object>>();
            for (object l = o; l is Cons && ((Cons)l).Cdr is Cons; l = ((Cons)((Cons)l).Cdr).Cdr)
                r.Add(new KeyValuePair<Sym, object>((Sym)((Cons)l).Car, ((Cons)((Cons)l).Cdr).Car));
            return r;
        }

        // Funzione di chiave: una keyword (campo) o una funzione
        Func<object, object> FieldFn(object key)
        {
            var k = key as Sym;
            if (k != null && k.IsKeyword) return x => GetField(x, k, null);
            return x => Call(key, x);
        }

        // Confronto "naturale" per sort-by: nil prima, poi numeri, poi testo (senza maiuscole/minuscole)
        static int NaturalCompare(object a, object b)
        {
            if (a == null || b == null) return a == null ? (b == null ? 0 : -1) : 1;
            bool na = Num.Is(a), nb = Num.Is(b);
            if (na && nb) return Num.Compare(a, b);
            if (na != nb) return na ? -1 : 1;
            return string.Compare(Printer.Print(a, false), Printer.Print(b, false), StringComparison.CurrentCultureIgnoreCase);
        }

        void DataBuiltins()
        {
            // ---- JSON ----
            Def("json-parse", 1, 1, a => new JsonReader(this, Str(a[0])).ReadAll());
            Def("json-encode", 1, -1, a =>
            {
                var sb = new StringBuilder();
                JsonWrite(sb, a[0], Truthy(KeyArg(a, 1, ":pretty", null)) ? 0 : -1);
                return sb.ToString();
            });
            Def("read-json", 1, 1, a => new JsonReader(this, System.IO.File.ReadAllText(FullPath(Str(a[0])), Encoding.UTF8)).ReadAll());

            // ---- PowerShell come dati: (ps "Get-Process | select Name, Id") ----
            // senza Select-Object prende le colonne che PowerShell mostrerebbe; :all t tutte le proprietà (può essere lento)
            Def("ps", 1, -1, a => RunPsData(Str(a[0]), Num.ToInt(KeyArg(a, 1, ":depth", 2L)), Truthy(KeyArg(a, 1, ":all", null))));

            // ---- testo a colonne come dati (TableParse, lo stesso riconoscimento della finestra Tabella) ----
            // (parse-table testo): una plist per riga; numeri, dimensioni (in byte) e percentuali diventano numeri
            Def("parse-table", 1, 1, a => TableToLisp(TableParse.Parse(Str(a[0]))));
            // (out), (out 2), (out :tab "pwsh"), (out :text t): l'output dell'ultimo (o del penultimo...) comando
            // delle schede della shell, come dati o com'è; lo legge dallo schermo, non rilancia il comando
            Def("out", 0, -1, a =>
            {
                int n = 1, from = 0;
                if (a.Length > 0 && Num.Is(a[0])) { n = Num.ToInt(a[0]); from = 1; }
                if (n < 1) throw new LispError("out: il numero va da 1 (l'ultimo comando) in su");
                var tab = KeyArg(a, from, ":tab", null);
                bool text = Truthy(KeyArg(a, from, ":text", null));
                if (OutHook == null) throw new LispError("out: funziona solo nelle schede di CorbolPrompt");
                string s = OutHook(n, tab == null ? null : Printer.Print(tab, false));
                if (s == null)
                    throw new LispError(tab == null ? "out: non c'è un " + (n == 1 ? "comando" : n + "° comando") + " con dell'output nelle schede della shell"
                                                    : "out: nessuna scheda della shell \"" + Printer.Print(tab, false) + "\" con un " + (n == 1 ? "comando" : n + "° comando") + " che ha scritto qualcosa");
                return text ? (object)s : TableToLisp(TableParse.Parse(s));
            });
            // (sent-table): la tabella mandata dal pulsante «Usa nel Lisp» della finestra Tabella (righe e colonne mostrate)
            Def("sent-table", 0, 0, a =>
            {
                var t = SentTableHook != null ? SentTableHook() : null;
                if (t == null) throw new LispError("sent-table: nessuna tabella; apri l'output di un comando come tabella (⊞) e premi «Usa nel Lisp»");
                return TableToLisp(t);
            });

            // ---- pagine web come dati (il lettore di Lince, il browser testuale) ----
            // (web-text url [:all t]): il testo della pagina, solo il contenuto principale (con :all t tutta)
            Def("web-text", 1, -1, a => WebLoad(Str(a[0]), Truthy(KeyArg(a, 1, ":all", null))).PlainText);
            // (web-links url): una plist per link, (:n 1 :text "..." :url "...")
            Def("web-links", 1, 1, a => WebLinks(WebLoad(Str(a[0]), true)));
            // (web-tables url): le tabelle di dati della pagina, ognuna come righe (plist) come parse-table
            Def("web-tables", 1, 1, a => ToList(WebLoad(Str(a[0]), true).Tables.Select(t => TableToLisp(t)).ToList(), null));
            // (web-table url [n]): la tabella n (1 = la prima) come righe
            Def("web-table", 1, 2, a =>
            {
                int n = a.Length > 1 ? Num.ToInt(a[1]) : 1;
                var p = WebLoad(Str(a[0]), true);
                if (p.Tables.Count == 0) throw new LispError("web-table: la pagina non ha tabelle di dati (" + p.Url + ")");
                if (n < 1 || n > p.Tables.Count) throw new LispError("web-table: non c'è la tabella " + n + ", la pagina ne ha da 1 a " + p.Tables.Count);
                return TableToLisp(p.Tables[n - 1]);
            });
            // (web-page url [:all t]): (:title :url :text :links :tables) in una volta sola
            Def("web-page", 1, -1, a => PagePlist(WebLoad(Str(a[0]), Truthy(KeyArg(a, 1, ":all", null))), false));
            // (sent-page [:brief t]): la pagina mandata con il comando «lisp» di WebLince, come web-page;
            // :brief t per vederla in breve (testo accorciato, quanti link, tabelle e risultati)
            Def("sent-page", 0, -1, a =>
            {
                var p = SentPageHook != null ? SentPageHook() : null;
                if (p == null) throw new LispError("sent-page: nessuna pagina; in una scheda WebLince scrivi «lisp»");
                return PagePlist(p, Truthy(KeyArg(a, 0, ":brief", null)));
            });
            // (web-data url): i dati nascosti nella pagina (il JSON delle pagine fatte in JavaScript), (:kind "..." :name "..." :data ...)
            Def("web-data", 1, 1, a => WebData(WebLoad(Str(a[0]), true)));
            // (web-api url): le sorgenti dei dati, cioè gli indirizzi che il JavaScript della pagina chiama, (:url "..." :kind "api" :from "app.js");
            // cercate nella pagina e in al massimo 10 script dello stesso sito, senza eseguirli
            Def("web-api", 1, 1, a =>
            {
                var p = WebLoad(Str(a[0]), true);
                var list = LinceApi.Find(p, u => WebFetch(u), null, () => Interrupt);
                if (Interrupt) throw new LispInterrupted();
                return ToList(list.Select(r => (object)ToList(new List<object> { Intern(":url"), r.Url, Intern(":kind"), r.Kind, Intern(":from"), r.From }, null)).ToList(), null);
            });
            // (web-search "parole"): i risultati di DuckDuckGo, (:title "..." :url "..." :snippet "...")
            Def("web-search", 1, 1, a =>
            {
                var p = WebRun("https://html.duckduckgo.com/html/?q=" + Uri.EscapeDataString(Str(a[0])), false);
                if (p.Notice != null) throw new LispError("web-search: DuckDuckGo chiede una verifica che si fa solo nel browser");
                return SearchResults(p);
            });

            // ---- righe di dati (il dato va per ultimo, così funziona con ->>) ----
            Def("take", 2, 2, a => { int n = Num.ToInt(a[0]); return SameSeq(a[1], Seq(a[1]).Take(Math.Max(0, n)).ToList()); });
            Def("drop", 2, 2, a => { int n = Num.ToInt(a[0]); return SameSeq(a[1], Seq(a[1]).Skip(Math.Max(0, n)).ToList()); });
            Def("sort-by", 2, -1, a =>
            {
                // (sort-by :cpu righe :desc t) oppure, comodo con ->>, (sort-by :cpu :desc t righe)
                var key = FieldFn(a[0]);
                bool optsFirst = a.Length == 4 && a[1] is Sym && ((Sym)a[1]).Name == ":desc";
                var data = optsFirst ? a[3] : a[1];
                bool desc = Truthy(optsFirst ? a[2] : KeyArg(a, 2, ":desc", null));
                var keyed = Seq(data).Select((x, i) => new { x, i, k = key(x) }).ToList();
                keyed.Sort((p, q) => { int c = NaturalCompare(p.k, q.k); if (desc) c = -c; return c != 0 ? c : p.i.CompareTo(q.i); });
                return SameSeq(data, keyed.Select(p => p.x).ToList());
            });
            Def("group-by", 2, 2, a =>
            {
                var key = FieldFn(a[0]);
                var groups = new List<KeyValuePair<object, List<object>>>();
                var index = new Dictionary<object, int>(EqualComparer.Instance);
                foreach (var x in Seq(a[1]))
                {
                    var k = key(x);
                    int i;
                    if (!index.TryGetValue(k ?? NilKey, out i)) { i = groups.Count; index[k ?? NilKey] = i; groups.Add(new KeyValuePair<object, List<object>>(k, new List<object>())); }
                    groups[i].Value.Add(x);
                }
                return ToList(groups.Select(g => (object)new Cons(g.Key, ToList(g.Value, null))).ToList(), null);
            });
            Def("count-by", 2, 2, a =>
            {
                var key = FieldFn(a[0]);
                var counts = new List<KeyValuePair<object, long>>();
                var index = new Dictionary<object, int>(EqualComparer.Instance);
                foreach (var x in Seq(a[1]))
                {
                    var k = key(x);
                    int i;
                    if (!index.TryGetValue(k ?? NilKey, out i)) { i = counts.Count; index[k ?? NilKey] = i; counts.Add(new KeyValuePair<object, long>(k, 0)); }
                    counts[i] = new KeyValuePair<object, long>(k, counts[i].Value + 1);
                }
                // dal più frequente; a parità, nell'ordine in cui sono comparsi
                return ToList(counts.Select((c, i) => new { c, i }).OrderByDescending(p => p.c.Value).ThenBy(p => p.i)
                    .Select(p => (object)new Cons(p.c.Key, p.c.Value)).ToList(), null);
            });
            Def("sum-by", 2, 2, a =>
            {
                var key = FieldFn(a[0]);
                object r = 0L;
                foreach (var x in Seq(a[1])) { var v = key(x); if (v != null) r = Num.Add(r, v); }
                return r;
            });
            // (select :name :id righe): tiene solo quei campi; funziona anche su una sola plist
            Def("select", 2, -1, a =>
            {
                var keys = a.Take(a.Length - 1).ToList();
                foreach (var k in keys) if (!(k is Sym) || !((Sym)k).IsKeyword) throw new LispError("select: i campi vanno indicati come keyword (:nome), non " + Printer.Print(k, true));
                var data = a[a.Length - 1];
                Func<object, object> pick = row =>
                {
                    var r = new List<object>();
                    foreach (Sym k in keys) { r.Add(k); r.Add(GetField(row, k, null)); }
                    return ToList(r, null);
                };
                if (IsPlist(data) || data is Dictionary<object, object> || data is LispStruct) return pick(data);
                return SameSeq(data, Seq(data).Select(pick).ToList());
            });
            // *1 *2 *3: gli ultimi tre risultati del REPL
            foreach (var n in new[] { "*1", "*2", "*3" }) Intern(n).Value = null;
            Def("plist-keys", 1, 1, a => ToList(PlistPairs(a[0]).Select(p => (object)p.Key).ToList(), null));
            Def("plistp", 1, 1, a => Bool(IsPlist(a[0])));

            // ---- tabella: (table righe) o (table :name :id righe) ----
            Def("table", 1, -1, a =>
            {
                var cols = a.Take(a.Length - 1).ToList();
                foreach (var k in cols) if (!(k is Sym) || !((Sym)k).IsKeyword) throw new LispError("table: le colonne vanno indicate come keyword (:nome), non " + Printer.Print(k, true));
                var data = a[a.Length - 1];
                if (IsPlist(data) || data is Dictionary<object, object> || data is LispStruct) data = new Cons(data, null);
                FreshLine();
                Write(RenderTable(Seq(data), cols.Cast<Sym>().ToList(), 0, TermCols - 1));
                QuietResult = true;
                return null;
            });

            // ---- grafici di testo ----
            // (bar dati): coppie (etichetta . n) come quelle di count-by, liste (etichetta n), una plist, una tabella hash
            // o una lista di numeri; (bar :cpu righe) solo i valori, (bar :name :cpu righe) con le etichette
            Def("bar", 1, 3, a =>
            {
                var items = new List<KeyValuePair<string, object>>();
                var data = a[a.Length - 1];
                if (a.Length == 1)
                {
                    var h = data as Dictionary<object, object>;
                    if (h != null) foreach (var kv in h) items.Add(new KeyValuePair<string, object>(Label(kv.Key), kv.Value));
                    else if (IsPlist(data)) foreach (var p in PlistPairs(data)) items.Add(new KeyValuePair<string, object>(Label(p.Key), p.Value));
                    else foreach (var x in Seq(data))
                    {
                        var c = x as Cons;
                        if (x == null || Num.Is(x)) items.Add(new KeyValuePair<string, object>(null, x));
                        else if (IsRecord(x)) throw new LispError("bar: per righe di dati indica i campi, per esempio (bar :name :cpu righe)");
                        else if (c != null && !(c.Cdr is Cons)) items.Add(new KeyValuePair<string, object>(Label(c.Car), c.Cdr));
                        else if (c != null && ((Cons)c.Cdr).Cdr == null) items.Add(new KeyValuePair<string, object>(Label(c.Car), ((Cons)c.Cdr).Car));
                        else throw new LispError("bar: non so disegnare " + Printer.Print(x, true) + "; servono numeri, coppie (etichetta . n) o liste (etichetta n)");
                    }
                }
                else
                {
                    var val = FieldFn(a[a.Length - 2]);
                    var lab = a.Length == 3 ? FieldFn(a[0]) : null;
                    foreach (var x in Seq(data)) items.Add(new KeyValuePair<string, object>(lab == null ? null : Label(lab(x)), val(x)));
                }
                foreach (var kv in items)
                    if (kv.Value != null && !Num.Is(kv.Value)) throw new LispError("bar: il valore " + Printer.Print(kv.Value, true) + " non è un numero");
                FreshLine();
                Write(RenderBars(items, false, TermCols - 1));
                QuietResult = true;
                return null;
            });
            // (hist numeri), (hist :cpu righe), :bins n: quanti valori cadono in ogni fascia
            Def("hist", 1, -1, a =>
            {
                var args = a.ToList();
                int bins = 0;
                for (int i = 0; i < args.Count - 1; i++)
                    if (args[i] is Sym && ((Sym)args[i]).Name == ":bins") { bins = Num.ToInt(args[i + 1]); args.RemoveRange(i, 2); break; }
                if (args.Count < 1 || args.Count > 2) throw new LispError("hist: si usa (hist numeri) o (hist :campo righe), con :bins n se vuoi");
                var values = Seq(args[args.Count - 1]);
                if (args.Count == 2) { var f = FieldFn(args[0]); values = values.Select(f).ToList(); }
                foreach (var v in values)
                    if (v != null && !Num.Is(v)) throw new LispError("hist: il valore " + Printer.Print(v, true) + " non è un numero");
                FreshLine();
                Write(RenderBars(HistBins(values.Where(v => v != null).ToList(), bins), true, TermCols - 1));
                QuietResult = true;
                return null;
            });
            // (sparkline numeri) o (sparkline :cpu righe) → una stringa come "▁▃▅█▂", da usare anche in format
            Def("sparkline", 1, 2, a =>
            {
                var values = Seq(a[a.Length - 1]);
                if (a.Length == 2) { var f = FieldFn(a[0]); values = values.Select(f).ToList(); }
                foreach (var v in values)
                    if (v != null && !Num.Is(v)) throw new LispError("sparkline: il valore " + Printer.Print(v, true) + " non è un numero");
                var nums = values.Where(v => v != null).Select(Num.Dbl).ToList();
                if (nums.Count == 0) return new string(' ', values.Count);
                double lo = nums.Min(), hi = nums.Max();
                const string ticks = "▁▂▃▄▅▆▇█";
                var sb = new StringBuilder();
                foreach (var v in values)
                {
                    if (v == null) { sb.Append(' '); continue; }
                    int i = hi == lo ? 3 : (int)Math.Round((Num.Dbl(v) - lo) / (hi - lo) * 7);
                    sb.Append(ticks[i]);
                }
                return sb.ToString();
            });

            EvalString(@"
(defmacro -> (x &rest forms)
  (dolist (f forms x)
    (setq x (if (consp f) (list* (car f) x (cdr f)) (list f x)))))
(defmacro ->> (x &rest forms)
  (dolist (f forms x)
    (setq x (if (consp f) (append f (list x)) (list f x)))))
");
        }

        // ---------- PowerShell ----------

        // Per gli oggetti "grezzi" (non passati da Select-Object) prende le colonne della vista a tabella
        // di PowerShell, cioè quelle che si vedono in console: leggere tutte le proprietà di oggetti come
        // i processi richiede anche un minuto. Senza vista usa DefaultDisplayPropertySet, se c'è.
        // Gli enum diventano testo; i valori calcolati dalla vista ("{0:N2}" -f ...) tornano numeri.
        const string PsColumns = @"
$__cache = @{}
function __cpValue($v, $calc) {
  if ($v -is [enum]) { return $v.ToString() }
  if ($v -is [datetime]) { return ([datetime]$v).ToString('o') }   # come PowerShell 7, anche in 5.1
  if ($v -is [string]) { $v = $v -replace ""\x1b\[[0-9;]*m"", ''; if ($v -eq '') { return $null } }
  if ($calc -and $v -is [string]) {
    $d = 0.0
    if ([double]::TryParse($v.Trim(), [Globalization.NumberStyles]::Number, [Globalization.CultureInfo]::CurrentCulture, [ref]$d)) {
      if ($v -notmatch '[\.,]' -and [math]::Abs($d) -lt 9e18) { return [long]$d }
      return $d
    }
  }
  return $v
}
function __cpProp($name, $p) { @{ n = [string]$name; e = [scriptblock]::Create('__cpValue $_.''' + $p.Replace(""'"", ""''"") + ''' $false') } }
function __cpColumns($o) {
  $t = $o.PSObject.TypeNames[0]
  if ($__cache.ContainsKey($t)) { return $__cache[$t] }
  $cols = $null
  foreach ($tn in $o.PSObject.TypeNames) {
    $fd = Get-FormatData -TypeName $tn -ErrorAction SilentlyContinue
    if (-not $fd) { continue }
    $view = @($fd.FormatViewDefinition | Where-Object { $_.Control -is [System.Management.Automation.TableControl] })[0]
    if (-not $view) { continue }
    $headers = $view.Control.Headers
    $row = $view.Control.Rows[0]
    $cols = @(for ($i = 0; $i -lt $row.Columns.Count; $i++) {
      $e = $row.Columns[$i].DisplayEntry
      $label = if ($i -lt $headers.Count -and $headers[$i].Label) { $headers[$i].Label } else { $e.Value }
      if ($o.PSObject.Properties[$label]) { __cpProp $label $label }   # il valore vero, non quello formattato
      elseif ($e.ValueType -eq 'Property') { __cpProp $label $e.Value }
      else { @{ n = [string]$label; e = [scriptblock]::Create('__cpValue (& {' + $e.Value + '}) $true') } }
    })
    break
  }
  if (-not $cols) {
    $dd = $o.PSStandardMembers.DefaultDisplayPropertySet.ReferencedPropertyNames
    if ($dd) { $cols = @($dd | ForEach-Object { __cpProp $_ $_ }) }
  }
  if (-not $cols) {
    # nessuna vista: tutte le proprietà, con gli oggetti annidati ridotti a testo
    $cols = @($o.PSObject.Properties | Where-Object { $_.MemberType -match 'Property' -and $_.Name -notmatch '^PS(Path|ParentPath|ChildName|Drive|Provider|IsContainer)$' } | ForEach-Object {
      $p = $_.Name.Replace(""'"", ""''"")
      @{ n = [string]$_.Name; e = [scriptblock]::Create('try { $v = $_.''' + $p + '''; if ($v -eq $null -or $v -is [string] -or $v -is [ValueType]) { __cpValue $v $false } else { ""$v"" } } catch { $null }') }
    })
  }
  $__cache[$t] = $cols
  return $cols
}
function __cpRaw($o) {
  return -not ($o -is [string] -or $o -is [ValueType] -or $o -is [System.Collections.IDictionary] -or
    $o.PSObject.TypeNames -contains 'System.Management.Automation.PSCustomObject')
}
$r = @($r | ForEach-Object { if ($null -eq $_) { return }; if (__cpRaw $_) { $c = __cpColumns $_; if ($c) { $_ | Select-Object -Property $c } else { $_ } } else { $_ } })
";

        object RunPsData(string command, int depth, bool all)
        {
            string script =
                "$ErrorActionPreference='Stop'; $ProgressPreference='SilentlyContinue'; [Console]::OutputEncoding=[Text.Encoding]::UTF8\n" +
                "if ($PSStyle) { $PSStyle.OutputRendering = 'PlainText' }\n" +
                "try {\n$r = @(\n" + command + "\n)\n" +
                (all ? "" : PsColumns) +
                "$__j = @{ InputObject = $r; Depth = " + Math.Max(0, depth) + "; Compress = $true; WarningAction = 'SilentlyContinue' }\n" +
                "if ($PSVersionTable.PSVersion.Major -ge 7) { $__j.EnumsAsStrings = $true }\n" +
                "if ($r.Count -eq 0) { '[]' } else { ConvertTo-Json @__j }\n" +
                "} catch { [Console]::Error.WriteLine($_.Exception.Message); exit 1 }";
            string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
            var output = new StringBuilder();
            var errors = new StringBuilder();
            int code = RunProcess(PowerShellExe(), "-NoLogo -NoProfile -NonInteractive -EncodedCommand " + encoded, false, output, errors);
            string err = errors.ToString().Trim();
            if (code != 0 || output.Length == 0) throw new LispError("ps: " + (err.Length > 0 ? err : "PowerShell è uscito con il codice " + code));
            object r = new JsonReader(this, output.ToString()).ReadAll();
            if (r != null && !(r is Cons && !IsPlist(r))) r = new Cons(r, null);   // un solo oggetto: sempre una lista di righe
            return r;
        }

        // ---------- JSON in uscita ----------

        // indent < 0: tutto su una riga
        void JsonWrite(StringBuilder sb, object o, int indent)
        {
            if (o == null) { sb.Append("null"); return; }
            if (o == T) { sb.Append("true"); return; }
            var sym = o as Sym;
            if (sym != null)
            {
                if (sym.Name == ":false") { sb.Append("false"); return; }
                if (sym.Name == ":null") { sb.Append("null"); return; }
                JsonString(sb, sym.IsKeyword ? sym.Name.Substring(1) : sym.Name);
                return;
            }
            if (o is string) { JsonString(sb, (string)o); return; }
            if (o is char) { JsonString(sb, o.ToString()); return; }
            if (o is long || o is BigInteger) { sb.Append(o.ToString()); return; }
            if (o is double)
            {
                double d = (double)o;
                if (double.IsNaN(d) || double.IsInfinity(d)) throw new LispError("json-encode: " + Printer.Float(d) + " non si può scrivere in JSON");
                sb.Append(d.ToString("R", CultureInfo.InvariantCulture));
                return;
            }
            var ht = o as Dictionary<object, object>;
            if (ht != null) { JsonObject(sb, ht.Select(kv => new KeyValuePair<string, object>(kv.Key == NilKey ? "nil" : Str(kv.Key), kv.Value)).ToList(), indent); return; }
            var st = o as LispStruct;
            if (st != null) { JsonObject(sb, st.Type.Slots.Select((s, i) => new KeyValuePair<string, object>(s.Name, st.Slots[i])).ToList(), indent); return; }
            if (IsPlist(o)) { JsonObject(sb, PlistPairs(o).Select(p => new KeyValuePair<string, object>(p.Key.Name.Substring(1), p.Value)).ToList(), indent); return; }
            if (o is Cons || o is object[])
            {
                var items = Seq(o);
                sb.Append('[');
                for (int i = 0; i < items.Count; i++)
                {
                    if (i > 0) sb.Append(',');
                    if (indent >= 0) NewLine(sb, indent + 1);
                    JsonWrite(sb, items[i], indent < 0 ? -1 : indent + 1);
                }
                if (indent >= 0 && items.Count > 0) NewLine(sb, indent);
                sb.Append(']');
                return;
            }
            JsonString(sb, Printer.Print(o, false));
        }

        void JsonObject(StringBuilder sb, List<KeyValuePair<string, object>> fields, int indent)
        {
            sb.Append('{');
            for (int i = 0; i < fields.Count; i++)
            {
                if (i > 0) sb.Append(',');
                if (indent >= 0) NewLine(sb, indent + 1);
                JsonString(sb, fields[i].Key);
                sb.Append(indent >= 0 ? ": " : ":");
                JsonWrite(sb, fields[i].Value, indent < 0 ? -1 : indent + 1);
            }
            if (indent >= 0 && fields.Count > 0) NewLine(sb, indent);
            sb.Append('}');
        }

        static void NewLine(StringBuilder sb, int indent) { sb.Append('\n').Append(' ', indent * 2); }

        static void JsonString(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < ' ') sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }

        // "WorkingSet64" -> working-set64, "PSComputerName" -> ps-computer-name, "user_name" -> user-name
        // Li imposta l'app: l'output dell'n-esimo comando dall'ultimo delle schede della shell (o di quella
        // con quel nome), null se non c'è; la tabella mandata con «Usa nel Lisp», null se nessuna
        public Func<int, string, string> OutHook;
        public Func<TableData> SentTableHook;
        // La pagina mandata con il comando «lisp» di WebLince, null se nessuna
        public Func<LincePage> SentPageHook;

        // Una tabella riconosciuta come dati: una plist per riga, con le chiavi come in ps ("Nome immagine" →
        // :nome-immagine); numeri, dimensioni (in byte) e percentuali → numeri, date e testo → stringhe,
        // celle vuote → nil. Il testo senza colonne diventa una lista di righe (stringhe).
        // ---------- pagine web (web-text, web-tables...) ----------

        readonly CookieContainer webCookies = new CookieContainer();

        // Un indirizzo come lo scriverebbe l'utente in Lince: con o senza https://, o un file .html
        // Nel recinto di ai-scrape: gli indirizzi che il codice può aprire (null = tutti)
        public Func<string, bool> WebAllow;
        // Nel recinto: i rimandi controllati a ogni passo e, se la pagina è su internet, niente indirizzi locali (vedi NetFence)
        public NetFence Fence;

        void CheckAllowed(string url)
        {
            if (WebAllow != null && !WebAllow(url))
                throw new LispError("ai-scrape: " + L.F("indirizzo fuori dal sito della pagina, non aperto: {0}", "address outside the page's site, not opened: {0}", url));
        }

        LincePage WebLoad(string input, bool whole)
        {
            string url = input.Trim();
            if (!Regex.IsMatch(url, @"^(https?|file)://", RegexOptions.IgnoreCase))
                url = Regex.IsMatch(url, @"^[a-zA-Z]:[\\/]|^\.{0,2}[\\/]") || (WebAllow == null && System.IO.File.Exists(FullPath(url))) ? new Uri(FullPath(url)).AbsoluteUri : "https://" + url;
            CheckAllowed(url);
            return WebRun(url, whole);
        }

        // Scarica in un altro thread, così Ctrl+C lo interrompe (null se interrotto)
        LinceFetch WebFetch(string url)
        {
            CheckAllowed(url);
            LinceFetch f = null;
            HttpWebRequest req = null;
            var lk = new object();
            var th = new Thread(() => { f = LinceFetch.Get(url, null, webCookies, r => { lock (lk) req = r; }, Fence); }) { IsBackground = true };
            th.Start();
            while (!th.Join(100))
                if (Interrupt)
                {
                    lock (lk) if (req != null) try { req.Abort(); } catch { }
                    th.Join(2000);
                    return null;
                }
            return f;
        }

        // Durante ai-scrape le pagine lette si tengono, così il codice scritto dall'IA non le riscarica a ogni chiamata
        Dictionary<string, LincePage> webCache;

        // Scarica e legge la pagina in un altro thread, così Ctrl+C la interrompe
        LincePage WebRun(string url, bool whole)
        {
            LincePage cached;
            if (webCache != null && webCache.TryGetValue(url + (whole ? "|all" : "|main"), out cached)) return cached;
            var page = WebRunFetch(url, whole);
            if (webCache != null) webCache[url + (whole ? "|all" : "|main")] = page;
            return page;
        }

        LincePage WebRunFetch(string url, bool whole)
        {
            LinceFetch f = null;
            HttpWebRequest req = null;
            var lk = new object();
            var th = new Thread(() => { f = LinceFetch.Get(url, null, webCookies, r => { lock (lk) req = r; }, Fence); }) { IsBackground = true };
            th.Start();
            while (!th.Join(100))
                if (Interrupt)
                {
                    lock (lk) if (req != null) try { req.Abort(); } catch { }
                    th.Join(2000);
                    throw new LispInterrupted();
                }
            if (f.Error != null) throw new LispError("web: " + f.Error + " (" + url + ")");
            if (f.Text == null) throw new LispError("web: " + f.Url + " non è una pagina di testo (" + f.ContentType.Split(';')[0] + ")");
            return f.IsHtml ? LincePage.Render(f.Text, f.Url, 100, whole, false) : LincePage.RenderText(f.Text, f.Url, 100);
        }

        // (:title :url :text :links :tables), più :results per i risultati di una ricerca.
        // brief: il testo accorciato e, al posto delle liste, quante sono (per mostrarla senza riempire lo schermo)
        object PagePlist(LincePage p, bool brief)
        {
            string text = p.PlainText;
            var items = new List<object> { Intern(":title"), p.Title, Intern(":url"), p.Url };
            if (brief)
            {
                items.AddRange(new object[] { Intern(":text"), text.Length > 200 ? text.Substring(0, 200).TrimEnd() + "…" : text,
                    Intern(":links"), (long)p.Links.Count, Intern(":tables"), (long)p.Tables.Count });
                if (p.IsSearch) items.AddRange(new object[] { Intern(":results"), (long)p.Results.Count });
                if (p.Data.Count > 0) items.AddRange(new object[] { Intern(":data"), (long)p.Data.Count });
                return ToList(items, null);
            }
            items.AddRange(new object[] { Intern(":text"), text, Intern(":links"), WebLinks(p), Intern(":tables"), ToList(p.Tables.Select(t => TableToLisp(t)).ToList(), null) });
            if (p.IsSearch) items.AddRange(new object[] { Intern(":results"), SearchResults(p) });
            if (p.Data.Count > 0) items.AddRange(new object[] { Intern(":data"), WebData(p) });
            return ToList(items, null);
        }

        // I blocchi di dati della pagina: (:kind "ld+json" :name "Product" :data <il JSON come dati Lisp>)
        object WebData(LincePage p)
        {
            return ToList(p.Data.Select(d => (object)ToList(new List<object> { Intern(":kind"), d.Kind, Intern(":name"), d.Name,
                Intern(":data"), CleanStrings(new JsonReader(this, d.Json).ReadAll()) }, null)).ToList(), null);
        }

        // Le stringhe di un dato letto dal web, senza i caratteri di controllo (vedi HtmlDoc.Clean); le liste si cambiano sul posto
        public static object CleanStrings(object o)
        {
            var s = o as string;
            if (s != null) return HtmlDoc.Clean(s);
            for (var c = o as Cons; c != null; c = c.Cdr as Cons)
            {
                c.Car = CleanStrings(c.Car);
                if (c.Cdr is string) c.Cdr = HtmlDoc.Clean((string)c.Cdr);
            }
            var arr = o as object[];
            if (arr != null) for (int i = 0; i < arr.Length; i++) arr[i] = CleanStrings(arr[i]);
            return o;
        }

        object SearchResults(LincePage p)
        {
            return ToList(p.Results.Select(r => (object)ToList(new List<object> { Intern(":title"), r[0], Intern(":url"), r[1], Intern(":snippet"), r[2] }, null)).ToList(), null);
        }

        object WebLinks(LincePage p)
        {
            return ToList(p.Links.Select(k => (object)ToList(new List<object> { Intern(":n"), (long)k.N, Intern(":text"), k.Text, Intern(":url"), k.Url }, null)).ToList(), null);
        }

        public object TableToLisp(TableData t)
        {
            if (t.Format == "lines") return ToList(t.Rows.Select(r => (object)r[0]).ToList(), null);
            var keys = TableKeys(t).Select(k => Intern(k)).ToList();
            var rows = new List<object>();
            for (int r = 0; r < t.Rows.Count; r++)
            {
                var items = new List<object>();
                for (int c = 0; c < keys.Count; c++)
                {
                    items.Add(keys[c]);
                    string s = t.Rows[r][c];
                    object v = t.Value(r, c);
                    if (v is double)
                    {
                        double d = (double)v;
                        v = d == Math.Floor(d) && Math.Abs(d) < 9e15 ? (object)(long)d : d;
                    }
                    else if (v is DateTime || v == null) v = string.IsNullOrWhiteSpace(s) ? null : s.Trim();
                    items.Add(v);
                }
                rows.Add(ToList(items, null));
            }
            return ToList(rows, null);
        }

        // Le chiavi delle righe di una tabella nel Lisp (":nome-immagine"); due colonne con lo stesso nome → :nome, :nome-2
        public static List<string> TableKeys(TableData t)
        {
            var keys = new List<string>();
            var used = new HashSet<string>();
            foreach (var c in t.Columns)
            {
                string k = KebabCase(c), u = k;
                for (int i = 2; !used.Add(u); i++) u = k + "-" + i;
                keys.Add(":" + u);
            }
            return keys;
        }

        public static string KebabCase(string name)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                if (!char.IsLetterOrDigit(c))   // "CPU(s)" -> cpu-s, "user_name" -> user-name
                {
                    if (sb.Length > 0 && sb[sb.Length - 1] != '-') sb.Append('-');
                    continue;
                }
                if (char.IsUpper(c) && sb.Length > 0 && sb[sb.Length - 1] != '-')
                {
                    char p = name[i - 1];
                    if (char.IsLower(p) || char.IsDigit(p) || (char.IsUpper(p) && i + 1 < name.Length && char.IsLower(name[i + 1]))) sb.Append('-');
                }
                sb.Append(char.ToLowerInvariant(c));
            }
            string r = sb.ToString().TrimEnd('-');
            return r.Length > 0 ? r : "_";
        }

        // ---------- tabella ----------

        // Larghezza del terminale (la imposta il REPL; 0 = senza limite) e "il risultato non va stampato":
        // table e cat hanno già scritto quello che serviva, il nil che restituiscono non dice niente.
        public int TermCols;
        public bool QuietResult;

        static bool IsRecord(object r) { return IsPlist(r) || r is Dictionary<object, object> || r is LispStruct; }

        // Il REPL mostra come tabella una lista di plist, tabelle hash o strutture
        public string AutoTable(object result)
        {
            var c = result as Cons;
            if (c == null) return null;
            var rows = new List<object>();
            for (object l = c; l != null; l = ((Cons)l).Cdr)
            {
                var lc = l as Cons;
                if (lc == null || !IsRecord(lc.Car)) return null;
                rows.Add(lc.Car);
            }
            return RenderTable(rows, new List<Sym>(), 30, TermCols - 1);
        }

        // maxRows, maxWidth: 0 o meno = senza limite
        string RenderTable(List<object> rows, List<Sym> cols, int maxRows, int maxWidth)
        {
            const int maxCell = 48, minCell = 6;
            if (rows.Count == 0) return "\x1b[2m(" + L.T("nessuna riga", "no rows") + ")\x1b[0m\n";
            bool keyed = rows.All(r => r == null || IsRecord(r));
            var headers = new List<string>();
            var cells = new List<List<object>>();
            var shown = maxRows > 0 && rows.Count > maxRows ? rows.Take(maxRows).ToList() : rows;
            if (keyed)
            {
                if (cols.Count == 0)
                {
                    var seen = new HashSet<Sym>();
                    foreach (var r in rows)
                    {
                        if (r == null) continue;
                        IEnumerable<Sym> ks = r is Dictionary<object, object> ? ((Dictionary<object, object>)r).Keys.Select(k => k as Sym ?? Intern(":" + Str(k)))
                            : r is LispStruct ? ((LispStruct)r).Type.Slots.Select(s => Intern(":" + s.Name))
                            : PlistPairs(r).Select(p => p.Key);
                        foreach (var k in ks) if (seen.Add(k)) cols.Add(k);
                    }
                }
                headers = cols.Select(c => c.Name.TrimStart(':')).ToList();
                foreach (var r in shown) cells.Add(cols.Select(c => GetField(r, c, null)).ToList());
            }
            else
            {
                foreach (var r in shown) cells.Add(r is Cons || r is object[] ? Seq(r) : new List<object> { r });
                int n = cells.Max(c => c.Count);
                for (int i = 0; i < n; i++) headers.Add("");
            }
            int ncol = headers.Count;
            var text = cells.Select(row => Enumerable.Range(0, ncol).Select(i => Cell(i < row.Count ? row[i] : null, maxCell)).ToList()).ToList();
            var right = Enumerable.Range(0, ncol).Select(i => cells.All(row => i >= row.Count || row[i] == null || Num.Is(row[i]))).ToList();
            var width = Enumerable.Range(0, ncol).Select(i => Math.Max(headers[i].Length, text.Count == 0 ? 0 : text.Max(row => row[i].Length))).ToList();

            // stare nella larghezza del terminale: prima si stringono le colonne più larghe, poi si nascondono le ultime
            int visible = ncol;
            if (maxWidth > 0)
            {
                Func<int> total = () => width.Take(visible).Sum() + 2 * (visible - 1);
                while (total() > maxWidth)
                {
                    int widest = 0;
                    for (int i = 1; i < visible; i++) if (width[i] > width[widest]) widest = i;
                    if (width[widest] <= minCell) break;
                    width[widest]--;
                }
                while (visible > 1 && total() > maxWidth) visible--;
            }

            var sb = new StringBuilder();
            Func<string, int, bool, string> pad = (s, w, r) =>
            {
                if (s.Length > w) s = w > 1 ? s.Substring(0, w - 1) + "…" : s.Substring(0, w);
                return r ? s.PadLeft(w) : s.PadRight(w);
            };
            if (headers.Any(h => h.Length > 0))
            {
                sb.Append("\x1b[1m").Append(string.Join("  ", Enumerable.Range(0, visible).Select(i => pad(headers[i], width[i], right[i]))).TrimEnd()).Append("\x1b[0m\n");
                sb.Append("\x1b[2m").Append(string.Join("  ", width.Take(visible).Select(w => new string('─', w)))).Append("\x1b[0m\n");
            }
            foreach (var row in text)
                sb.Append(string.Join("  ", Enumerable.Range(0, visible).Select(i => pad(row[i], width[i], right[i]))).TrimEnd()).Append('\n');

            var notes = new List<string>();
            if (shown.Count < rows.Count) notes.Add(L.F("mostrate {0} di {1} righe, tutte: (table *1)", "showing {0} of {1} rows, all of them: (table *1)", shown.Count, rows.Count));
            else if (rows.Count > 1) notes.Add(L.F("{0} righe", "{0} rows", rows.Count));
            if (visible < ncol)
            {
                var hidden = headers.Skip(visible).ToList();
                string names = string.Join(" ", hidden.Take(6)) + (hidden.Count > 6 ? " …" : "");
                notes.Add(L.F("{0} colonne nascoste: {1}", "{0} hidden columns: {1}", hidden.Count, names));
            }
            if (notes.Count > 0) sb.Append("\x1b[2m(" + string.Join("; ", notes) + ")\x1b[0m\n");
            return sb.ToString();
        }

        // ---------- grafici ----------

        static string Label(object v)
        {
            var s = v as Sym;
            if (s != null && s.IsKeyword) return s.Name.Substring(1);
            return Cell(v, 1000);
        }

        static string FmtNum(object v)
        {
            if (!(v is double)) return Printer.Print(v, false);
            double d = (double)v;
            if (d == Math.Floor(d) && Math.Abs(d) < 1e15) return ((long)d).ToString(CultureInfo.InvariantCulture);
            return d.ToString(Math.Abs(d) >= 1 ? "0.##" : "0.####", CultureInfo.InvariantCulture);
        }

        // Bordi delle fasce in breve: 12000 → 12k, 2500000 → 2.5M, 1500000000 → 1.5G
        static string Short(double d)
        {
            double a = Math.Abs(d);
            if (a >= 1e9) return FmtNum(d / 1e9) + "G";
            if (a >= 1e6) return FmtNum(d / 1e6) + "M";
            if (a >= 1e4) return FmtNum(d / 1e3) + "k";
            return FmtNum(d);
        }

        // Una riga per elemento: etichetta, barra lunga in proporzione al valore più grande, valore.
        // Le barre usano gli ottavi di carattere (▏▎▍▌▋▊▉█); i valori negativi sono rossi.
        static string RenderBars(List<KeyValuePair<string, object>> items, bool labelsRight, int maxWidth)
        {
            if (items.Count == 0) return "\x1b[2m(" + L.T("nessun dato", "no data") + ")\x1b[0m\n";
            if (maxWidth <= 0) maxWidth = 80;
            bool labels = items.Any(kv => !string.IsNullOrEmpty(kv.Key));
            int labelW = labels ? Math.Min(24, items.Max(kv => (kv.Key ?? "").Length)) : 0;
            var valText = items.Select(kv => kv.Value == null ? "" : FmtNum(kv.Value)).ToList();
            int valW = valText.Max(s => s.Length);
            int barW = Math.Max(10, Math.Min(50, maxWidth - (labels ? labelW + 2 : 0) - valW - 1));
            double max = items.Where(kv => kv.Value != null).Select(kv => Math.Abs(Num.Dbl(kv.Value))).DefaultIfEmpty(0).Max();
            const string parts = "▏▎▍▌▋▊▉";
            var sb = new StringBuilder();
            for (int i = 0; i < items.Count; i++)
            {
                if (labels)
                {
                    string l = items[i].Key ?? "";
                    if (l.Length > labelW) l = l.Substring(0, labelW - 1) + "…";
                    sb.Append(labelsRight ? l.PadLeft(labelW) : l.PadRight(labelW)).Append("  ");
                }
                string bar = "";
                if (items[i].Value != null && max > 0)
                {
                    double v = Num.Dbl(items[i].Value);
                    int eighths = (int)Math.Round(Math.Abs(v) / max * barW * 8);
                    if (eighths == 0 && v != 0) eighths = 1;
                    bar = new string('█', eighths / 8) + (eighths % 8 > 0 ? parts[eighths % 8 - 1].ToString() : "");
                    if (bar.Length > 0) bar = (v < 0 ? "\x1b[31m" : "\x1b[36m") + bar + "\x1b[0m" + " ";
                }
                sb.Append(bar).Append(valText[i]);
                while (sb.Length > 0 && sb[sb.Length - 1] == ' ') sb.Length--;
                sb.Append('\n');
            }
            return sb.ToString();
        }

        // Fasce dell'istogramma: con :bins n esattamente n fasce uguali; senza, una larghezza "tonda" (1, 2, 5 × 10^k)
        // per circa ceil(log2 n) + 1 fasce. Interi con poche cifre diverse: una fascia per valore.
        static List<KeyValuePair<string, object>> HistBins(List<object> values, int bins)
        {
            var r = new List<KeyValuePair<string, object>>();
            if (values.Count == 0) return r;
            var nums = values.Select(Num.Dbl).ToList();
            double lo = nums.Min(), hi = nums.Max();
            bool ints = values.All(v => !(v is double) || (double)v == Math.Floor((double)v));
            if (hi == lo) { r.Add(new KeyValuePair<string, object>(FmtNum(lo), (long)nums.Count)); return r; }
            int target = bins > 0 ? bins : Math.Min(20, (int)Math.Ceiling(Math.Log(nums.Count, 2)) + 1);
            if (bins <= 0 && ints && hi - lo + 1 <= target)
            {
                for (double x = lo; x <= hi; x++)
                {
                    double xx = x;
                    r.Add(new KeyValuePair<string, object>(FmtNum(xx), (long)nums.Count(n => n == xx)));
                }
                return r;
            }
            double width, start;
            int count;
            if (bins > 0) { width = (hi - lo) / bins; start = lo; count = bins; }
            else
            {
                double raw = (hi - lo) / target, mag = Math.Pow(10, Math.Floor(Math.Log10(raw))), f = raw / mag;
                width = (f <= 1 ? 1 : f <= 2 ? 2 : f <= 5 ? 5 : 10) * mag;
                if (ints && width < 1) width = 1;
                start = Math.Floor(lo / width) * width;
                count = Math.Max(1, (int)Math.Ceiling((hi - start) / width - 1e-9));
            }
            var counts = new long[count];
            foreach (var n in nums) counts[Math.Min(count - 1, Math.Max(0, (int)Math.Floor((n - start) / width + 1e-9)))]++;
            for (int i = 0; i < count; i++)
            {
                double a = start + i * width, b = start + (i + 1) * width;
                r.Add(new KeyValuePair<string, object>(Short(Math.Round(a, 10)) + "–" + Short(Math.Round(b, 10)), counts[i]));
            }
            return r;
        }

        static string Cell(object v, int max)
        {
            if (v == null) return "";
            // date ISO ("2026-11-24T09:04:21.757+01:00") in breve: 2026-11-24 09:04
            var iso = v as string;
            if (iso != null && iso.Length >= 16 && iso[4] == '-' && iso[7] == '-' && iso[10] == 'T' && iso[13] == ':' && char.IsDigit(iso[0]) && char.IsDigit(iso[15]))
                return iso.Substring(0, 10) + " " + iso.Substring(11, 5);
            string s = Printer.Print(v, false).Replace("\r\n", " ").Replace('\n', ' ').Replace('\t', ' ');
            return s.Length > max ? s.Substring(0, max - 1) + "…" : s;
        }
    }

    // Lettore JSON: oggetti -> plist con chiavi keyword in kebab-case, array -> liste,
    // true -> t, false e null -> nil, numeri interi -> interi (anche grandi), gli altri -> double.
    // Le date "/Date(ms)/" di PowerShell 5 diventano testo "aaaa-mm-ggThh:mm:ss" (ora locale).
    sealed class JsonReader
    {
        readonly Interp it;
        readonly string s;
        int pos;

        int depth;
        // Più livelli di così non li ha nessun JSON vero: un testo fatto apposta farebbe cadere l'app (stack esaurito)
        public const int MaxDepth = 1000;

        public JsonReader(Interp it, string s) { this.it = it; this.s = s; }

        public object ReadAll()
        {
            var v = Value();
            Space();
            if (pos < s.Length) throw Error("testo in più dopo la fine");
            return v;
        }

        LispError Error(string what) { return new LispError("JSON non valido (" + what + ", al carattere " + (pos + 1) + ")"); }

        void Space() { while (pos < s.Length && (s[pos] == ' ' || s[pos] == '\t' || s[pos] == '\n' || s[pos] == '\r' || s[pos] == '﻿')) pos++; }

        object Value()
        {
            bool room = true;
            try { System.Runtime.CompilerServices.RuntimeHelpers.EnsureSufficientExecutionStack(); }
            catch (InsufficientExecutionStackException) { room = false; }
            if (++depth > MaxDepth || !room) throw Error("più di " + (room ? MaxDepth : depth - 1) + " livelli uno dentro l'altro");
            try { return ValueAt(); }
            finally { depth--; }
        }

        object ValueAt()
        {
            Space();
            if (pos >= s.Length) throw Error("finisce troppo presto");
            char c = s[pos];
            if (c == '{')
            {
                pos++;
                var items = new List<object>();
                Space();
                if (pos < s.Length && s[pos] == '}') { pos++; return null; }
                while (true)
                {
                    Space();
                    if (pos >= s.Length || s[pos] != '"') throw Error("serve il nome di un campo");
                    pos++;
                    string key = StringBody();
                    Space();
                    if (pos >= s.Length || s[pos] != ':') throw Error("manca ':'");
                    pos++;
                    items.Add(it.Intern(":" + Interp.KebabCase(key)));
                    items.Add(Value());
                    Space();
                    if (pos < s.Length && s[pos] == ',') { pos++; continue; }
                    if (pos < s.Length && s[pos] == '}') { pos++; break; }
                    throw Error("manca ',' o '}'");
                }
                return Interp.ToList(items, null);
            }
            if (c == '[')
            {
                pos++;
                var items = new List<object>();
                Space();
                if (pos < s.Length && s[pos] == ']') { pos++; return null; }
                while (true)
                {
                    items.Add(Value());
                    Space();
                    if (pos < s.Length && s[pos] == ',') { pos++; continue; }
                    if (pos < s.Length && s[pos] == ']') { pos++; break; }
                    throw Error("manca ',' o ']'");
                }
                return Interp.ToList(items, null);
            }
            if (c == '"') { pos++; return DateOrString(StringBody()); }
            if (Word("true")) return it.T;
            if (Word("false") || Word("null")) return null;
            if (c == '-' || char.IsDigit(c)) return Number();
            throw Error("carattere inatteso '" + c + "'");
        }

        bool Word(string w)
        {
            if (string.CompareOrdinal(s, pos, w, 0, w.Length) != 0) return false;
            pos += w.Length;
            return true;
        }

        object Number()
        {
            int start = pos;
            if (s[pos] == '-') pos++;
            while (pos < s.Length && char.IsDigit(s[pos])) pos++;
            bool frac = false;
            if (pos < s.Length && s[pos] == '.') { frac = true; pos++; while (pos < s.Length && char.IsDigit(s[pos])) pos++; }
            if (pos < s.Length && (s[pos] == 'e' || s[pos] == 'E'))
            {
                frac = true; pos++;
                if (pos < s.Length && (s[pos] == '+' || s[pos] == '-')) pos++;
                while (pos < s.Length && char.IsDigit(s[pos])) pos++;
            }
            string tok = s.Substring(start, pos - start);
            if (tok == "-" || tok.Length == 0) throw Error("numero non valido");
            if (frac)
            {
                double d;
                if (!double.TryParse(tok, NumberStyles.Float, CultureInfo.InvariantCulture, out d)) throw Error("numero non valido");
                return d;
            }
            long l;
            if (long.TryParse(tok, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out l)) return l;
            return Num.Norm(BigInteger.Parse(tok, CultureInfo.InvariantCulture));
        }

        string StringBody()
        {
            var sb = new StringBuilder();
            while (true)
            {
                if (pos >= s.Length) throw Error("stringa non chiusa");
                char c = s[pos++];
                if (c == '"') return sb.ToString();
                if (c != '\\') { sb.Append(c); continue; }
                if (pos >= s.Length) throw Error("stringa non chiusa");
                char e = s[pos++];
                switch (e)
                {
                    case 'n': sb.Append('\n'); break;
                    case 't': sb.Append('\t'); break;
                    case 'r': sb.Append('\r'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'u':
                        int code;
                        if (pos + 4 > s.Length || !int.TryParse(s.Substring(pos, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out code)) throw Error("\\u non valido");
                        sb.Append((char)code);
                        pos += 4;
                        break;
                    default: sb.Append(e); break;
                }
            }
        }

        static object DateOrString(string v)
        {
            if (v.StartsWith("/Date(") && v.EndsWith(")/"))
            {
                string inner = v.Substring(6, v.Length - 8);
                int cut = inner.IndexOfAny(new[] { '+', '-' }, 1);
                long ms;
                if (long.TryParse(cut > 0 ? inner.Substring(0, cut) : inner, out ms))
                    return new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddMilliseconds(ms).ToLocalTime().ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);
            }
            return v;
        }
    }
}
