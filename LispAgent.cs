// L'agente del Lisp: il modello usa gli strumenti (quelli pronti e quelli scritti con deftool) per arrivare a un obiettivo.
//   (deftool nome ((param :string "cosa è") ...) "cosa fa" [:level :read|:change|:external] [:private t] [:untrusted t]
//            [:url param] [:path param] corpo...)
//   (tools)                                   gli strumenti: nome, livello, dati privati, descrizione
//   (agent "obiettivo" [:tools '(read-file web-search)] [:steps 8])   la risposta in testo
// Ogni chiamata passa dal guardiano (AiGuard in CorbolAi.cs): conferme, siti permessi, percorsi vietati, limiti, registro.
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using Corbol;

namespace CorbolPrompt
{
    partial class Interp
    {
        // La domanda sì/no del guardiano, nella finestra dell'app; null = sempre no
        public Func<string, bool> ConfirmHook;
        // Per i test: il motore dell'agente e la cartella del registro
        public Func<IAiEngine> AgentEngineHook;
        public string AgentLogDir;
        // Dati privati solo al modello locale (impostazione dell'assistente); i test lo cambiano
        public Func<bool> PrivateLocalHook;

        sealed class LispTool
        {
            public AgentTool Tool;
            public bool Builtin;
        }

        readonly List<LispTool> lispTools = new List<LispTool>();
        AiGuard currentGuard;
        System.Net.CookieContainer agentCookies;

        static readonly string[] ParamTypes = { "string", "number", "integer", "boolean", "array", "object" };

        void AgentBuiltins()
        {
            BuiltinTools();
            DocsTools();
            BrainTools();
            DocsBuiltins();
            BrainBuiltins();
            BrainMapBuiltins();

            // (deftool nome (parametri) "descrizione" opzioni... corpo...): macro, il corpo diventa una lambda
            Def("deftool-fn", 4, 4, a => DefTool(a[0] as Sym, a[1], Str(a[2]), a[3]));
            EvalString("(defmacro deftool (name params description &rest rest) `(deftool-fn ',name ',params ,description ',rest))");

            Def("tools", 0, 0, a => ToList(lispTools.Select(t => (object)ToList(new List<object>
            {
                Intern(":name"), t.Tool.Def.Name, Intern(":level"), Intern(":" + t.Tool.Def.Level.ToString().ToLowerInvariant()),
                Intern(":private"), Bool(t.Tool.Def.Private), Intern(":untrusted"), Bool(t.Tool.Def.Untrusted),
                Intern(":builtin"), Bool(t.Builtin), Intern(":description"), t.Tool.Def.Description
            }, null)).ToList(), null));

            Def("agent", 1, -1, a =>
            {
                var names = KeyArg(a, 1, ":tools", null);
                int steps = Num.ToInt(KeyArg(a, 1, ":steps", 8L));
                List<AgentTool> chosen;
                if (names == null) chosen = lispTools.Select(t => t.Tool).ToList();
                else
                {
                    chosen = new List<AgentTool>();
                    foreach (var n in ListItems(names))
                    {
                        string name = n is Sym ? ((Sym)n).Name.TrimStart(':').ToLowerInvariant() : Str(n);
                        var t = lispTools.FirstOrDefault(x => x.Tool.Def.Name == name);
                        if (t == null) throw new LispError("agent: " + L.F("strumento sconosciuto: {0} (vedi (tools))", "unknown tool: {0} (see (tools))", name));
                        chosen.Add(t.Tool);
                    }
                }
                return RunAgent(Str(a[0]), chosen, Math.Max(1, Math.Min(30, steps)));
            });
        }

        object DefTool(Sym name, object pars, string description, object rest)
        {
            if (name == null) throw new LispError("deftool: " + L.T("il nome deve essere un simbolo", "the name must be a symbol"));
            string tname = name.Name.ToLowerInvariant();
            if (!System.Text.RegularExpressions.Regex.IsMatch(tname, "^[a-z0-9_-]{1,60}$"))
                throw new LispError("deftool: " + L.F("nome non valido: {0} (solo lettere, cifre, - e _)", "invalid name: {0} (only letters, digits, - and _)", tname));
            var def = new AiTool { Name = tname, Description = description, Origin = tname };
            var props = new Dictionary<string, object>();
            var required = new List<object>();
            var syms = new List<object>();
            foreach (var p in ListItems(pars))
            {
                Sym ps; string type = "string", desc = null;
                if (p is Sym) ps = (Sym)p;
                else
                {
                    var parts = ListItems(p).ToList();
                    ps = parts.Count > 0 ? parts[0] as Sym : null;
                    if (ps == null) throw new LispError("deftool: " + L.T("parametro non valido", "invalid parameter") + ": " + Printer.Print(p, true));
                    foreach (var x in parts.Skip(1))
                    {
                        if (x is Sym && ((Sym)x).IsKeyword) type = ((Sym)x).Name.TrimStart(':').ToLowerInvariant();
                        else if (x is string) desc = (string)x;
                    }
                    if (!ParamTypes.Contains(type)) throw new LispError("deftool: " + L.F("tipo sconosciuto: {0} (string, number, integer, boolean, array, object)", "unknown type: {0} (string, number, integer, boolean, array, object)", type));
                }
                var prop = new Dictionary<string, object> { { "type", type } };
                if (desc != null) prop["description"] = desc;
                props[ps.Name.ToLowerInvariant()] = prop;
                required.Add(ps.Name.ToLowerInvariant());
                syms.Add(ps);
            }
            def.Schema = new Dictionary<string, object> { { "type", "object" }, { "properties", props }, { "required", required } };

            // opzioni (parole chiave con il valore) fino al corpo
            var items = ListItems(rest).ToList();
            int i = 0;
            for (; i + 1 < items.Count && items[i] is Sym && ((Sym)items[i]).IsKeyword; i += 2)
            {
                string k = ((Sym)items[i]).Name;
                object v = items[i + 1];
                string vs = v is Sym ? ((Sym)v).Name.TrimStart(':').ToLowerInvariant() : v as string;
                switch (k)
                {
                    case ":level":
                        if (vs == "read") def.Level = AiToolLevel.Read;
                        else if (vs == "change") def.Level = AiToolLevel.Change;
                        else if (vs == "external") def.Level = AiToolLevel.External;
                        else throw new LispError("deftool: :level " + L.T("vale :read, :change o :external", "is :read, :change or :external"));
                        break;
                    case ":private": def.Private = Truthy(v); break;
                    case ":untrusted": def.Untrusted = Truthy(v); break;
                    case ":url": def.UrlArg = vs; def.SendsArgsOut = true; break;
                    case ":path": def.PathArg = vs; break;
                    case ":origin": def.Origin = vs; break;
                    default: throw new LispError("deftool: " + L.F("opzione sconosciuta: {0}", "unknown option: {0}", k));
                }
            }
            if (i >= items.Count) throw new LispError("deftool: " + L.T("manca il corpo", "the body is missing"));
            var lambda = new Cons(Intern("lambda"), new Cons(ToList(syms, null), ToList(items.Skip(i).ToList(), null)));
            var fn = Eval(lambda, Global);
            var tool = new AgentTool
            {
                Def = def,
                Run = args =>
                {
                    var vals = syms.Select(s => FromJsonValue(Arg(args, ((Sym)s).Name.ToLowerInvariant()))).ToArray();
                    return ToolText(Call(fn, vals));
                }
            };
            lispTools.RemoveAll(t => t.Tool.Def.Name == tname);
            lispTools.Add(new LispTool { Tool = tool });
            return name;
        }

        static object Arg(Dictionary<string, object> args, string name)
        {
            object v;
            return args != null && args.TryGetValue(name, out v) ? v : null;
        }

        static string ArgStr(Dictionary<string, object> args, string name)
        {
            var v = Arg(args, name);
            return v == null ? "" : Convert.ToString(v, CultureInfo.InvariantCulture);
        }

        // Un valore JSON (dagli argomenti del modello) come dato Lisp
        object FromJsonValue(object v)
        {
            if (v == null) return null;
            if (v is string) return v;
            return new JsonReader(this, AiJson.Json.Serialize(v)).ReadAll();
        }

        // Il risultato di uno strumento come testo per il modello
        string ToolText(object r)
        {
            if (r == null) return "nil";
            if (r is string) return (string)r;
            try { var sb = new StringBuilder(); JsonWrite(sb, r, -1); return sb.ToString(); }
            catch { return Printer.Print(r, true); }
        }

        // ---------- strumenti pronti ----------

        void AddBuiltin(AiTool def, Func<Dictionary<string, object>, string> run, Dictionary<string, object> props)
        {
            if (def.Origin == null) def.Origin = def.Name;
            def.Schema = new Dictionary<string, object> { { "type", "object" }, { "properties", props }, { "required", props.Keys.Cast<object>().ToList() } };
            lispTools.Add(new LispTool { Tool = new AgentTool { Def = def, Run = run }, Builtin = true });
        }

        static Dictionary<string, object> P(string type, string desc) { return new Dictionary<string, object> { { "type", type }, { "description", desc } }; }

        void BuiltinTools()
        {
            AddBuiltin(new AiTool { Name = "web-search", Description = "Searches the web (DuckDuckGo) and returns titles, addresses and snippets.", Untrusted = true, SendsArgsOut = true, Origin = "web" },
                args => SearchText(ArgStr(args, "query")),
                new Dictionary<string, object> { { "query", P("string", "the search words") } });
            AddBuiltin(new AiTool { Name = "web-text", Description = "Reads the text of a web page (http or https address).", Untrusted = true, UrlArg = "url", SendsArgsOut = true, Origin = "web" },
                args => AgentPage(ArgStr(args, "url")),
                new Dictionary<string, object> { { "url", P("string", "the full address, with https://") } });
            AddBuiltin(new AiTool { Name = "read-file", Description = "Reads a text file on the PC (at most 20000 characters).", Private = true, Untrusted = true, PathArg = "path", Origin = "file" },
                args => ReadFileTool(ArgStr(args, "path")),
                new Dictionary<string, object> { { "path", P("string", "the file path") } });
            AddBuiltin(new AiTool { Name = "list-files", Description = "Lists the files and folders in a folder of the PC (name, size, date).", Private = true, Untrusted = true, PathArg = "path", Origin = "file names" },
                args => ListFilesTool(ArgStr(args, "path")),
                new Dictionary<string, object> { { "path", P("string", "the folder path") } });
            AddBuiltin(new AiTool { Name = "processes", Description = "Lists the running programs: name, id, memory in MB, CPU seconds (the 40 that use most memory).", Private = true, Origin = "processes" },
                args => ProcessesTool(),
                new Dictionary<string, object>());
            AddBuiltin(new AiTool { Name = "ip-status", Description = "Asks CorbolIp for the network status (addresses, connection, speed).", Private = true, Untrusted = true, Origin = "CorbolIp" },
                args => CallApp("CorbolIp", "status", new List<string>()),
                new Dictionary<string, object>());
            AddBuiltin(new AiTool { Name = "ip-scan", Description = "Asks CorbolIp to scan the local network (a few seconds): the devices found as TSV. Device names are set by their owners: untrusted.", Private = true, Untrusted = true, Origin = "CorbolIp" },
                args => CallApp("CorbolIp", "scan", new List<string>()),
                new Dictionary<string, object>());
            AddBuiltin(new AiTool { Name = "corbol-command", Description = "Sends a command to another Corbol app (it opens or changes something there). Apps and commands: " +
                                    string.Join(" | ", Link.Apps.Where(x => !string.IsNullOrEmpty(x.Verbs) && x.Name != "CorbolPrompt").Select(x => x.Name + ": " + x.Verbs)), Level = AiToolLevel.Change, Origin = "Corbol app" },
                args =>
                {
                    var list = Arg(args, "args") as System.Collections.IEnumerable;
                    var rest = list == null || Arg(args, "args") is string ? new List<string>() : list.Cast<object>().Select(x => Convert.ToString(x, CultureInfo.InvariantCulture)).ToList();
                    return CallApp(CorbolApp(ArgStr(args, "app")), ArgStr(args, "command"), rest);
                },
                new Dictionary<string, object>
                {
                    { "app", P("string", "the app name, e.g. CorbolCalc") }, { "command", P("string", "the command, e.g. text") },
                    { "args", new Dictionary<string, object> { { "type", "array" }, { "items", new Dictionary<string, object> { { "type", "string" } } }, { "description", "the command's arguments" } } }
                });
        }

        string SearchText(string q)
        {
            var p = AgentFetch("https://html.duckduckgo.com/html/?q=" + Uri.EscapeDataString(q));
            if (p.Notice != null) return "Error: DuckDuckGo asks for a check that only works in a browser.";
            var sb = new StringBuilder();
            foreach (var r in p.Results.Take(10)) sb.Append(r[0]).Append('\n').Append(r[1]).Append('\n').Append(r[2]).Append("\n\n");
            return sb.Length == 0 ? "No results." : sb.ToString();
        }

        string AgentPage(string url)
        {
            var p = AgentFetch(url);
            var sb = new StringBuilder();
            sb.Append("Title: ").Append(p.Title).Append("\nAddress: ").Append(p.Url).Append("\n\n").Append(p.PlainText);
            if (p.Links.Count > 0)
            {
                sb.Append("\n\nLinks:\n");
                foreach (var k in p.Links.Take(60)) sb.Append(k.Text).Append(" → ").Append(k.Url).Append('\n');
            }
            return sb.ToString();
        }

        // Scarica con il recinto dell'agente: i rimandi solo verso siti già permessi, niente indirizzi locali da internet
        LincePage AgentFetch(string url)
        {
            var guard = currentGuard;
            Uri u = new Uri(url);
            var fence = new NetFence
            {
                Refuse = x => guard == null || guard.Allows(x) ? null
                    : L.F("il sito rimanda a {0}, che non è fra quelli permessi: non seguito", "the site redirects to {0}, which is not among the allowed sites: not followed", AiGuard.SiteOf(x)),
                NoPrivate = !NetFence.IsLocalHost(u.Host)
            };
            LinceFetch f = null;
            var th = new Thread(() => { f = LinceFetch.Get(url, null, agentCookies ?? new System.Net.CookieContainer(), r => { }, fence); }) { IsBackground = true };
            th.Start();
            while (!th.Join(100)) if (Interrupt) throw new LispInterrupted();
            if (f.Error != null) throw new Exception(f.Error);
            if (f.Text == null) throw new Exception("not a text page (" + f.ContentType.Split(';')[0] + ")");
            return f.IsHtml ? LincePage.Render(f.Text, f.Url, 100, false, false) : LincePage.RenderText(f.Text, f.Url, 100);
        }

        string ReadFileTool(string path)
        {
            string full = FullPath(path);
            if (!File.Exists(full)) return "Error: file not found: " + path;
            var fi = new FileInfo(full);
            using (var r = new StreamReader(full, Encoding.UTF8, true))
            {
                var buf = new char[20000];
                int n = r.ReadBlock(buf, 0, buf.Length);
                string text = new string(buf, 0, n);
                if (text.IndexOf('\0') >= 0) return "Error: not a text file (" + fi.Length + " bytes).";
                return n < buf.Length ? text : text + "\n[... cut: the file has " + fi.Length + " bytes]";
            }
        }

        string ListFilesTool(string path)
        {
            string full = FullPath(string.IsNullOrWhiteSpace(path) ? "." : path);
            if (!Directory.Exists(full)) return "Error: folder not found: " + path;
            var sb = new StringBuilder("name\tsize\tmodified\n");
            var di = new DirectoryInfo(full);
            foreach (var d in di.GetDirectories().OrderBy(x => x.Name).Take(200))
                sb.Append(d.Name).Append("\\\t\t").Append(d.LastWriteTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)).Append('\n');
            foreach (var f in di.GetFiles().OrderBy(x => x.Name).Take(300))
                sb.Append(f.Name).Append('\t').Append(f.Length).Append('\t').Append(f.LastWriteTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)).Append('\n');
            return sb.ToString();
        }

        static string ProcessesTool()
        {
            var sb = new StringBuilder("name\tid\tmemory_mb\tcpu_s\n");
            var list = Process.GetProcesses().Select(p =>
            {
                long mem = 0; double cpu = 0;
                try { mem = p.WorkingSet64 / (1024 * 1024); } catch { }
                try { cpu = p.TotalProcessorTime.TotalSeconds; } catch { }
                return new { p.ProcessName, p.Id, mem, cpu };
            }).OrderByDescending(x => x.mem).Take(40);
            foreach (var x in list)
                sb.Append(x.ProcessName).Append('\t').Append(x.Id).Append('\t').Append(x.mem).Append('\t').Append(Math.Round(x.cpu, 1).ToString(CultureInfo.InvariantCulture)).Append('\n');
            return sb.ToString();
        }

        // ---------- l'agente ----------

        string RunAgent(string goal, List<AgentTool> tools, int steps)
        {
            IAiEngine engine;
            if (AgentEngineHook != null) engine = AgentEngineHook();
            else
            {
                string missing;
                engine = AiSettings.Create(out missing);
                if (engine == null)
                    throw new LispError("IA non configurata: " + missing + " " + L.T("Configurala dal menu ⋯ → Impostazioni dell'assistente.", "Set it up from the ⋯ menu → Assistant settings."));
                // l'agente legge il web solo con i suoi strumenti, controllati dal guardiano
                var cc = AiCore.Unwrap(engine) as ClaudeCodeEngine;
                if (cc != null) cc.Web = false;
            }
            var confirm = ConfirmHook;
            var guard = new AiGuard
            {
                Confirm = confirm,
                MaxSteps = steps,
                LogDir = AgentLogDir,
                PrivateLocalOnly = PrivateLocalHook != null ? PrivateLocalHook() : AiSettings.PrivateLocal
            };
            var steps0 = new List<string>();
            var agent = new AiAgent
            {
                Engine = engine,
                Tools = tools,
                Guard = guard,
                Instructions = "You are called from a CorbolPrompt Lisp program: the answer goes back to the program as a string. Answer in plain text without markdown.",
                OnStep = (name, args) => { lock (steps0) steps0.Add(name + " " + args); }
            };
            currentGuard = guard;
            currentAgentEngine = engine;
            agentCookies = new System.Net.CookieContainer();
            var cts = new CancellationTokenSource();
            AiResult res = null;
            var th = new Thread(() =>
            {
                try { res = agent.Run(goal, cts.Token); }
                catch (LispInterrupted) { res = new AiResult { Cancelled = true }; }
                catch (Exception e) { res = new AiResult { Error = e.Message }; }
            }) { IsBackground = true };
            FreshLine();
            Write("\x1b[2m✦ " + L.F("agente con {0}…", "agent with {0}…", engine.Name) + "\x1b[0m\n");
            AtLineStart = true;
            th.Start();
            try
            {
                while (true)
                {
                    bool done = th.Join(100);
                    lock (steps0)
                    {
                        foreach (var s in steps0) { Write("\x1b[2m  → " + (s.Length > 160 ? s.Substring(0, 160) + "…" : s) + "\x1b[0m\n"); AtLineStart = true; }
                        steps0.Clear();
                    }
                    if (done) break;
                    if (Interrupt) { cts.Cancel(); th.Join(3000); throw new LispInterrupted(); }
                }
            }
            finally { currentGuard = null; agentCookies = null; currentAgentEngine = null; }
            if (res.Cancelled) throw new LispInterrupted();
            if (res.Error != null) throw new LispError("agent: " + res.Error);
            return (res.Text ?? "").Trim();
        }
    }
}
