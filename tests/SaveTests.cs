// Test automatici di "Salva la conversazione" (SaveTab.cs). Si lanciano con test-save.bat.
// "test-save.bat pagina conversazione.jsonl uscita.html" converte una conversazione vera di Claude Code, per guardarla.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;

namespace CorbolPrompt
{
    static class SaveTests
    {
        static int fail, total;

        static void Check(string what, object got, object expected)
        {
            total++;
            if (Equals(got, expected)) return;
            fail++;
            Console.WriteLine("FALLITO " + what + "\n    dato:   " + got + "\n    atteso: " + expected);
        }

        static void Has(string what, string got, string part) { Check(what + " [" + part + "] in: " + got, got.Contains(part), true); }
        static void HasNot(string what, string got, string part) { Check(what + " non [" + part + "] in: " + got, got.Contains(part), false); }
        static string Md(string s) { return MdHtml.Convert(s).Replace("\n", ""); }

        static void Colors(Cell c, out Color f, out Color b)
        {
            f = c.Fg == 1 ? Color.Red : Color.White;
            b = c.Bg == 2 ? Color.Green : Color.Black;
        }

        static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            if (args.Length == 3 && args[0] == "pagina")
            {
                var c = ClaudeLog.Load(args[1]);
                var d = new TabDoc { Title = c.Title, HasClaude = true };
                d.Chats.Add(c);
                File.WriteAllText(args[2], args[2].EndsWith(".md") ? d.ToMarkdown() : d.ToHtml(), new UTF8Encoding(false));
                Console.WriteLine(c.Messages.Count + " messaggi");
                return 0;
            }
            Markdown();
            Log();
            Screen();
            Document();
            Console.WriteLine(fail == 0 ? "Tutto bene: " + total + " controlli." : fail + " falliti su " + total + ".");
            return fail == 0 ? 0 : 1;
        }

        static void Markdown()
        {
            string t = Md("Ecco:\n| App | Righe | Note |\n|---|--:|:-:|\n| **Prompt** | 34 | `a|b` |\n| Z | 5 | x \\| y |\n| corta |\n\nfine");
            Has("tabella", t, "<p>Ecco:</p><div class=\"tab\"><table><thead><tr><th>App</th><th class=\"r\">Righe</th><th class=\"c\">Note</th></tr></thead>");
            Has("tabella", t, "<tr><td><strong>Prompt</strong></td><td class=\"r\">34</td><td class=\"c\"><code>a|b</code></td></tr>");
            Has("tabella, barra protetta", t, "<td class=\"c\">x | y</td>");
            Has("tabella, riga corta", t, "<tr><td>corta</td><td class=\"r\"></td><td class=\"c\"></td></tr>");
            Has("dopo la tabella", t, "</table></div><p>fine</p>");
            Has("a capo in cella", Md("|a|b|\n|-|-|\n|1<br>2|3|"), "<td>1<br>2</td>");
            HasNot("una barra non è una tabella", Md("a | b\nc"), "<table>");

            Check("elenco annidato", Md("- uno\n  - due\n- tre"), "<ul><li>uno<ul><li>due</li></ul></li><li>tre</li></ul>");
            Check("numerato con codice", Md("1. fai\n   ```bash\n   ls -l\n   ```\n2. poi"), "<ol><li>fai<pre><code>ls -l</code></pre></li><li>poi</li></ol>");
            Check("numerato con righe vuote", Md("1. a\n\n2. b"), "<ol><li>a</li><li>b</li></ol>");
            Check("numerato da 3", Md("3. a"), "<ol start=\"3\"><li>a</li></ol>");
            Check("caselle", Md("- [x] fatto\n- [ ] no"), "<ul><li>☑ fatto</li><li>☐ no</li></ul>");
            Check("paragrafo dopo l'elenco", Md("- a\n\nb"), "<ul><li>a</li></ul><p>b</p>");
            Has("tabella in un elenco", Md("- a\n\n  |x|y|\n  |-|-|\n  |1|2|"), "<li>a<div class=\"tab\">");

            Check("titolo", Md("## Cosa *fa*"), "<h4>Cosa <em>fa</em></h4>");
            Check("riga", Md("a\n\n---\n\nb"), "<p>a</p><hr><p>b</p>");
            Check("citazione", Md("> a\n> - b"), "<blockquote><p>a</p><ul><li>b</li></ul></blockquote>");
            Check("a capo", Md("a\nb"), "<p>a<br>b</p>");
            Check("codice intatto", MdHtml.Convert("```c\nif (a < b) **x**;\n\n  y\n```"), "<pre><code>if (a &lt; b) **x**;\n\n  y</code></pre>\n");
            Check("codice non chiuso", Md("```\nabc"), "<pre><code>abc</code></pre>");
            Check("nomi con trattini bassi", Md("snake_case_nome e 2*3*4"), "<p>snake_case_nome e 2*3*4</p>");
            Check("codice con asterischi", Md("`**a**` e **`b`**"), "<p><code>**a**</code> e <strong><code>b</code></strong></p>");
            Check("link", Md("[la `guida`](https://a.it/x_y_z?a=1&b=2)"), "<p><a href=\"https://a.it/x_y_z?a=1&amp;b=2\">la <code>guida</code></a></p>");
            Check("indirizzo nudo", Md("vedi https://a.it/b."), "<p>vedi <a href=\"https://a.it/b\">https://a.it/b</a>.</p>");
            HasNot("link pericoloso", Md("[x](javascript:alert(1))"), "<a");
            HasNot("HTML nel testo", Md("<script>x</script> <img src=x onerror=y>"), "<script");
            HasNot("HTML nell'indirizzo", Md("[x](https://a.it/\"onclick=\"y)"), "\"onclick");
            Check("vuoto", MdHtml.Convert(null), "");
        }

        const string Id = "11111111-2222-3333-4444-555555555555";

        static void Log()
        {
            string log = string.Join("\n", new[]
            {
                "{\"type\":\"user\",\"uuid\":\"1\",\"origin\":{\"kind\":\"human\"},\"timestamp\":\"2026-12-21T10:00:00.000Z\",\"message\":{\"role\":\"user\",\"content\":\"fammi una tabella\"}}",
                "{\"type\":\"user\",\"uuid\":\"2\",\"isMeta\":true,\"message\":{\"content\":\"META\"}}",
                "{\"type\":\"user\",\"uuid\":\"3\",\"isCompactSummary\":true,\"message\":{\"content\":\"RIASSUNTO\"}}",
                "{\"type\":\"assistant\",\"uuid\":\"4\",\"message\":{\"content\":[{\"type\":\"thinking\",\"thinking\":\"PENSO\"}]}}",
                "{\"type\":\"assistant\",\"uuid\":\"5\",\"message\":{\"content\":[{\"type\":\"text\",\"text\":\"Guardo.\"}]}}",
                "{\"type\":\"assistant\",\"uuid\":\"6\",\"message\":{\"content\":[{\"type\":\"tool_use\",\"name\":\"Bash\",\"input\":{}}]}}",
                "{\"type\":\"user\",\"uuid\":\"7\",\"message\":{\"content\":[{\"type\":\"tool_result\",\"content\":\"USCITA\"}]}}",
                "{\"type\":\"assistant\",\"uuid\":\"8\",\"isSidechain\":true,\"message\":{\"content\":[{\"type\":\"text\",\"text\":\"SOTTOAGENTE\"}]}}",
                "{\"type\":\"assistant\",\"uuid\":\"9\",\"message\":{\"content\":[{\"type\":\"text\",\"text\":\"|a|b|\\n|-|-|\\n|1|2|\"}]}}",
                "{\"type\":\"assistant\",\"uuid\":\"9\",\"message\":{\"content\":[{\"type\":\"text\",\"text\":\"DOPPIO\"}]}}",
                "{\"type\":\"attachment\",\"uuid\":\"10\",\"attachment\":{\"type\":\"queued_command\",\"commandMode\":\"prompt\",\"prompt\":\"anche i totali\",\"origin\":{\"kind\":\"human\"}}}",
                "{\"type\":\"attachment\",\"uuid\":\"11\",\"attachment\":{\"type\":\"queued_command\",\"commandMode\":\"task-notification\",\"prompt\":\"NOTIFICA\"}}",
                "{\"type\":\"user\",\"uuid\":\"12\",\"message\":{\"content\":\"<command-name>/model</command-name>\\n<command-args>opus</command-args>\"}}",
                "{\"type\":\"user\",\"uuid\":\"13\",\"message\":{\"content\":\"<local-command-stdout>STDOUT</local-command-stdout>\"}}",
                "{\"type\":\"user\",\"uuid\":\"14\",\"message\":{\"content\":[{\"type\":\"text\",\"text\":\"guarda\"},{\"type\":\"image\",\"source\":{}}]}}",
                "{\"type\":\"ai-title\",\"aiTitle\":\"Titolo\"}",
                "{\"type\":\"user\",\"uuid\":\"15\",\"message\":{\"conte"
            });
            var c = ClaudeLog.Parse(new StringReader(log));
            Check("titolo", c.Title, "Titolo");
            Check("messaggi", c.Messages.Count, 5);
            Check("domanda", c.Messages[0].Text, "fammi una tabella");
            Check("ora", c.Messages[0].When, new DateTime(2026, 12, 21, 10, 0, 0, DateTimeKind.Utc).ToLocalTime());
            Check("risposta unita", c.Messages[1].Text, "Guardo.\n\n|a|b|\n|-|-|\n|1|2|");
            Check("messaggio in coda", c.Messages[2].Text, "anche i totali");
            Check("comando con la barra", c.Messages[3].Text, "/model opus");
            Has("immagine", c.Messages[4].Text, "guarda\n\n[");

            Check("id sullo schermo", string.Join(",", ClaudeLog.IdsIn("Resume with:\nclaude --resume " + Id + "\n> claude --resume " + Id.ToUpper() + "\n--resume abc")), Id);

            string dir = Path.Combine(Path.GetTempPath(), "corbol-save-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(Path.Combine(dir, "sessions"));
                Directory.CreateDirectory(Path.Combine(dir, "projects", "C--x"));
                var born = new DateTime(2026, 12, 21, 10, 0, 0, DateTimeKind.Utc);
                long ms = (long)(born - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds;
                File.WriteAllText(Path.Combine(dir, "sessions", "42.json"), "{\"pid\":42,\"sessionId\":\"" + Id + "\",\"startedAt\":" + ms + "}");
                string f = Path.Combine(dir, "projects", "C--x", Id + ".jsonl");
                File.WriteAllText(f, log);
                var dirs = new[] { dir };
                Check("processo", ClaudeLog.RunningId(dirs, new[] { 7, 42 }, p => born.AddSeconds(-1)), Id);
                Check("numero riusato", ClaudeLog.RunningId(dirs, new[] { 42 }, p => born.AddHours(1)), null);
                Check("altro processo", ClaudeLog.RunningId(dirs, new[] { 7 }, p => born), null);
                Check("file", ClaudeLog.FileOf(dirs, Id), f);
                Check("id non valido", ClaudeLog.FileOf(dirs, "..\\x"), null);
                using (new FileStream(f, FileMode.Open, FileAccess.Write, FileShare.Read)) Check("file aperto da Claude", ClaudeLog.Load(f).Messages.Count, 5);
            }
            finally { try { Directory.Delete(dir, true); } catch { } }
        }

        static string ScreenOf(string s)
        {
            var t = new Terminal(20, 5);
            t.Feed(s);
            return ScreenHtml.Convert(t, Colors, Color.White, Color.Black);
        }

        static void Screen()
        {
            Check("testo", ScreenOf("a < b\r\n\r\nc"), "a &lt; b\n\nc");
            Check("colori", ScreenOf("\x1b[31mrosso\x1b[0m ok"), "<span style=\"color:#ff0000;\">rosso</span> ok");
            Check("sfondo e grassetto", ScreenOf("\x1b[1;42mx\x1b[0m"), "<span style=\"background:#008000;font-weight:bold;\">x</span>");
            Check("tabella disegnata", ScreenOf("┌──┬──┐\r\n│a │b │\r\n└──┴──┘"), "┌──┬──┐\n│a │b │\n└──┴──┘".Replace("┌", MdHtml.Esc("┌")));
            HasNot("testo nascosto", ScreenOf("\x1b[8msegreto\x1b[0m."), "segreto");
        }

        static void Document()
        {
            var d = new TabDoc { Title = "A <b>", Folder = "C:\\x", ScreenText = "dir ```", ScreenAsHtml = "dir" };
            var c = new SavedChat { Who = "Claude Code", Title = "T" };
            c.Messages.Add(new SavedMessage { User = true, Text = "**no** <i>\nriga" });
            c.Messages.Add(new SavedMessage { Text = "|a|b|\n|-|-|\n|1|2|" });
            d.Chats.Add(c);
            string h = d.ToHtml();
            Has("titolo", h, "<title>A &lt;b&gt;</title>");
            Has("domanda com'è scritta", h, "**no** &lt;i&gt;\nriga");
            Has("tabella", h, "<td>1</td>");
            Has("schermo aperto", h, "<details open>");
            string m = d.ToMarkdown();
            Has("domanda citata", m, "> **no** <i>\n> riga\n");
            Has("tabella intatta", m, "\n|a|b|\n|-|-|\n|1|2|\n");
            Has("schermo con recinto più lungo", m, "````text\ndir ```\n````");
            d.HasClaude = true;
            Has("schermo chiuso", d.ToHtml(), "<details>");
            HasNot("schermo non ripetuto", d.ToMarkdown(), "dir ```");
            Check("vuoto", new TabDoc().Empty, true);
            Check("nome", TabDoc.FileName("Prova: a/b?", new DateTime(2026, 12, 21, 9, 5, 0)), "Prova a b 2026-12-21 09.05");
        }
    }
}
