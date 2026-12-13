// Test automatici del motore comune dell'IA (CorbolAi.cs): catalogo dei segnaposti, ripristino, motori HTTP
// con un server finto su 127.0.0.1, impostazioni comuni. Si lanciano con test-ai.bat; non entrano nell'exe.
// Nessuna chiamata a servizi veri e nessun file reale: le impostazioni comuni vanno in una cartella temporanea.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using Corbol;

namespace CorbolPrompt
{
    static class AiTests
    {
        static int fail, total;
        static string section;

        static void Section(string name) { section = name; }

        static void Check(string what, bool ok, string detail = null)
        {
            total++;
            if (ok) return;
            fail++;
            Console.WriteLine("FALLITO [" + section + "] " + what + (detail != null ? "\n    " + detail.Replace("\n", "\\n") : ""));
        }

        static void Same(string what, string got, string expected)
        {
            Check(what, got == expected, "dato:   " + got + "\n    atteso: " + expected);
        }

        // Il testo, anonimizzato con una tabella nuova di quel livello
        static string A(string text, string level = Anonymizer.Standard)
        {
            return new Anonymizer(level).Apply(text);
        }

        [STAThread]
        static int Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            Catalog();
            Restore();
            Streaming();
            AnonEngineTests();
            HttpEngines();
            Store();
            Misc();
            Console.WriteLine(fail == 0 ? "TUTTI OK (" + total + " controlli)" : fail + " FALLITI su " + total);
            return fail == 0 ? 0 : 1;
        }

        // ---------------------------------------------------------------------------------------------
        static void Catalog()
        {
            Section("catalogo");
            // valori noti, come parole intere
            var a = new Anonymizer();
            a.AddKnownValue("MARCO-LAPTOP", "PC");
            a.AddKnownValue("mauro", "USER");
            Same("PC e utente", a.Apply(@"MARCO-LAPTOP: C:\Users\mauro\Documenti"), @"[PC_1]: C:\Users\[USER_1]\Documenti");
            Same("parola intera: 'mauro' dentro 'maurolino' resta", a.Apply("maurolino"), "maurolino");
            Same("maiuscole diverse", a.Apply("marco-laptop"), "[PC_1]");
            Same("stesso valore, stesso segnaposto", a.Apply("mauro e mauro"), "[USER_1] e [USER_1]");

            // email: con un servizio pubblico resta il dominio
            Same("email pubblica", A("scrivi a mario.rossi@gmail.com"), "scrivi a [EMAIL_1]@gmail.com");
            Same("email aziendale", A("mario@acme-srl.it"), "[EMAIL_1]");
            // telefoni
            Same("telefono +39", A("chiama +39 333 1234567 domani"), "chiama [TEL_1] domani");
            Same("cellulare con spazio", A("cell 333 1234567"), "cell [TEL_1]");
            Same("dopo 'tel'", A("tel: 0612345678"), "tel: [TEL_1]");
            Same("numero qualunque resta", A("byte 3331234567 ricevuti"), "byte 3331234567 ricevuti");
            Same("data resta", A("2026-12-13 10:30:00"), "2026-12-13 10:30:00");
            Same("versione resta", A("versione 10.0.26200.1"), "versione 10.0.26200.1");
            // documenti italiani con cifra di controllo
            Same("codice fiscale giusto", A("CF RSSMRA85T10A562S"), "CF [CF_1]");
            Same("codice fiscale sbagliato resta", A("CF RSSMRA85T10A562X"), "CF RSSMRA85T10A562X");
            Same("partita IVA con IT", A("IT01234567897"), "IT[PIVA_1]");
            Same("partita IVA dopo 'P.IVA'", A("P.IVA 12345678903"), "P.IVA [PIVA_1]");
            Same("partita IVA sbagliata resta", A("P.IVA 12345678904"), "P.IVA 12345678904");
            Same("11 cifre senza parola restano", A("id 12345678903"), "id 12345678903");
            Same("tessera sanitaria", A("80380000001234567890"), "[TESSERA_SAN_1]");
            Same("carta d'identità", A("CIE CA12345AB"), "CIE [CI_1]");
            Same("patente", A("patente n. U1A12345BC"), "patente n. [PATENTE_1]");
            Same("passaporto", A("passaporto YA1234567"), "passaporto [PASSAPORTO_1]");
            Same("'patente scaduta' resta", A("la patente scaduta"), "la patente scaduta");
            Same("targa", A("auto AB123CD"), "auto [TARGA_1]");
            // finanza
            Same("IBAN", A("IBAN IT60X0542811101000000123456"), "IBAN [IBAN_1]");
            Same("IBAN con spazi", A("IT60 X054 2811 1010 0000 0123 456"), "[IBAN_1]");
            Same("IBAN sbagliato resta", A("IT60X0542811101000000123457"), "IT60X0542811101000000123457");
            Same("carta di credito", A("carta 4111 1111 1111 1111"), "carta [CARTA_1]");
            Same("carta sbagliata resta", A("4111 1111 1111 1112"), "4111 1111 1111 1112");
            // segreti
            Same("chiave Anthropic", A("export KEY=sk-ant-api03-abcdefghijklmnopqrstuvwxyz0123"), "export KEY=[SEGRETO_1]");
            Same("token GitHub", A("ghp_abcdefghijklmnopqrstuvwxyz0123456789"), "[SEGRETO_1]");
            Same("password=", A("Server=db;User=sa;Password=Segreta123;"), "Server=db;User=sa;Password=[PASSWORD_1];");
            Same("netsh wlan", A("    Contenuto chiave        : miaWifi2024"), "    Contenuto chiave        : [PASSWORD_1]");
            Same("chiave privata", A("x\n-----BEGIN RSA PRIVATE KEY-----\nMIIEow\n-----END RSA PRIVATE KEY-----\ny"), "x\n[CHIAVE_PRIVATA_1]\ny");
            // rete
            Same("IP pubblico", A("da 93.184.216.34"), "da [IP_PUB_1]");
            Same("DNS noto resta", A("ping 8.8.8.8"), "ping 8.8.8.8");
            Same("IP di casa resta (standard)", A("192.168.1.34"), "192.168.1.34");
            Same("IP di casa nascosto (max)", A("192.168.1.34", Anonymizer.Max), "[IP_LAN_1]");
            Same("localhost resta anche con max", A("127.0.0.1", Anonymizer.Max), "127.0.0.1");
            Same("MAC", A("a4:5e:60:12:34:56"), "[MAC_1]");
            Same("MAC con trattini", A("A4-5E-60-12-34-56"), "[MAC_1]");
            Same("DUID DHCPv6", A("DUID Client DHCPv6. . : 00-01-00-01-2F-7F-2E-D8-58-96-71-C5-EB-84"), "DUID Client DHCPv6. . : [DUID_1]");
            Same("IPv6", A("fe80::1c2b:3a4d:5e6f:7a8b%12"), "[IPV6_1]");
            Same("orario resta", A("ore 10:30:00"), "ore 10:30:00");
            Same("SID", A("S-1-5-21-1004336348-1177238915-682003330-512"), "[SID_1]");
            Same("host locale", A("stampante.local"), "[HOST_1]");
            Same("settings.local.json resta", A(".claude/settings.local.json"), ".claude/settings.local.json");
            Same("token nell'indirizzo", A("https://x.it/a?id=3&token=abcd1234"), "https://x.it/a?id=3&token=[TOKEN_1]");
            Same("condivisione", A(@"\\NAS\Foto"), @"\\[PC_1]\[CONDIVISIONE_1]");
            Same("indirizzo", A("abito in Via Roma 12, 00100 Roma"), "abito in [INDIRIZZO_1]");
            // livello max: GUID e nomi dei file personali
            Same("GUID solo con max", A("{3F2504E0-4F89-11D3-9A0C-0305E82C3301}"), "{3F2504E0-4F89-11D3-9A0C-0305E82C3301}");
            Same("GUID con max", A("{3F2504E0-4F89-11D3-9A0C-0305E82C3301}", Anonymizer.Max), "[GUID_1]");
            Same("file personale con max", A(@"C:\Users\x\Documenti\fattura caldaia.pdf", Anonymizer.Max), @"C:\Users\x\Documenti\[FILE_1].pdf");
            // parole riservate
            var w = new Anonymizer(); w.Words.Add("Acme"); w.Words.Add("Progetto Fenice");
            Same("parole riservate (prima le più lunghe)", w.Apply("Acme e il Progetto Fenice"), "[PRIVATO_2] e il [PRIVATO_1]");
            // output tipico del terminale: niente falsi allarmi
            Same("commit, PID, dimensioni", A("7da1137 Versione 0.11.0  PID 12345  1.234.567 byte  48%"), "7da1137 Versione 0.11.0  PID 12345  1.234.567 byte  48%");
            Same("hash SHA-256", A("0f116f72fc9c1bea57ac86f28ca9e85afbe7273a8817457cc55702cb97122b19"), "0f116f72fc9c1bea57ac86f28ca9e85afbe7273a8817457cc55702cb97122b19");
            Same("percorsi di sistema", A(@"C:\Program Files\Git\bin\git.exe"), @"C:\Program Files\Git\bin\git.exe");
            Same("KB di Windows", A("KB5034441"), "KB5034441");
            Same("ora con secondi", A("13/12/2026 15:04:05"), "13/12/2026 15:04:05");
            // spento
            Same("livello off", A("mario@acme.it 93.184.216.34", Anonymizer.Off), "mario@acme.it 93.184.216.34");
            // segnaposti già nel testo non si toccano
            Same("segnaposti non toccati", A("[PC_1] e [EMAIL_2]"), "[PC_1] e [EMAIL_2]");
        }

        // ---------------------------------------------------------------------------------------------
        static void Restore()
        {
            Section("ripristino");
            var a = new Anonymizer();
            a.AddKnownValue("MARCO-LAPTOP", "PC");
            string sent = a.Apply("PC MARCO-LAPTOP, mail mario@acme.it, chiave sk-ant-api03-abcdefghijklmnopqrstuvwxyz0123");
            Same("cosa parte", sent, "PC [PC_1], mail [EMAIL_1], chiave [SEGRETO_1]");
            Same("ripristino", a.Restore("Su [PC_1] scrivo a [EMAIL_1]"), "Su MARCO-LAPTOP scrivo a mario@acme.it");
            Same("varianti", a.Restore("[pc_1], [PC 1], [ PC_1 ], PC_1"), "MARCO-LAPTOP, MARCO-LAPTOP, MARCO-LAPTOP, MARCO-LAPTOP");
            Same("inventato resta", a.Restore("[PC_7] e [FOO_1]"), "[PC_7] e [FOO_1]");
            Same("segreto non torna nel testo", a.Restore("la chiave è [SEGRETO_1]"), "la chiave è [SEGRETO_1]");
            Same("segreto torna per gli strumenti", a.RestoreForTool("[SEGRETO_1]"), "sk-ant-api03-abcdefghijklmnopqrstuvwxyz0123");
            Same("minuscolo senza parentesi non si tocca", a.Restore("pc_1 utf_8 UTF_8"), "pc_1 utf_8 UTF_8");
            // [PC_10] non deve diventare MARCO-LAPTOP + "0"
            var b = new Anonymizer();
            for (int i = 1; i <= 10; i++) b.Add("host" + i, "PC");
            Same("[PC_10] e [PC_1]", b.Restore("[PC_10] [PC_1]"), "host10 host1");
            // storico: il testo ripristinato torna con gli stessi segnaposti
            Same("storico di nuovo con i segnaposti", a.Apply(a.Restore("Su [PC_1] scrivo a [EMAIL_1]")), "Su [PC_1] scrivo a [EMAIL_1]");
            // argomenti degli strumenti: copia con i valori veri, l'originale resta
            var args = new Dictionary<string, object> { { "host", "[PC_1]" }, { "list", new object[] { "[EMAIL_1]", 3 } } };
            var real = a.RestoreArgs(args);
            Same("argomento ripristinato", (string)real["host"], "MARCO-LAPTOP");
            Same("lista ripristinata", (string)((object[])real["list"])[0], "mario@acme.it");
            Same("originale con i segnaposti", (string)args["host"], "[PC_1]");
        }

        // ---------------------------------------------------------------------------------------------
        static void Streaming()
        {
            Section("streaming");
            var a = new Anonymizer();
            a.AddKnownValue("MARCO-LAPTOP", "PC");
            a.Apply("MARCO-LAPTOP");
            var st = new Anonymizer.TextStream(a);
            var outp = new StringBuilder();
            foreach (var piece in new[] { "Riavvia ", "lo spooler su [P", "C_", "1] e poi ", "PC_", "1", " ancora." })
                outp.Append(st.Push(piece));
            outp.Append(st.Flush());
            Same("segnaposti spezzati", outp.ToString(), "Riavvia lo spooler su MARCO-LAPTOP e poi MARCO-LAPTOP ancora.");
            var st2 = new Anonymizer.TextStream(a);
            string first = st2.Push("Testo senza segnaposti");
            Same("testo normale passa subito", first, "Testo senza segnaposti");
        }

        // ---------------------------------------------------------------------------------------------
        // Un motore finto: registra cosa riceve, chiama uno strumento e risponde a pezzi
        class FakeEngine : IAiEngine
        {
            public AiRequest Seen;
            public string ToolResult;
            public bool Outside = true;
            public string Name { get { return "finto"; } }
            public bool SendsTextOutside { get { return Outside; } }
            public AiCaps Caps { get { return AiCaps.Streaming | AiCaps.Tools; } }
            public float[][] Embed(string[] texts, CancellationToken cancel) { return null; }
            public AiResult Run(AiRequest req, Action<string> onText, CancellationToken cancel)
            {
                Seen = req;
                if (req.RunTool != null)
                    ToolResult = req.RunTool(new AiToolCall { Id = "1", Name = "ping", Json = "{\"host\":\"[PC_1]\"}",
                                                              Args = new Dictionary<string, object> { { "host", "[PC_1]" } } });
                var res = new AiResult();
                foreach (var p in new[] { "Ho controllato [P", "C_1] e scritto a [EMAIL_1]." })
                {
                    res.Text += p;
                    if (onText != null) onText(p);
                }
                return res;
            }
        }

        static void AnonEngineTests()
        {
            Section("AnonEngine");
            var anon = new Anonymizer();
            anon.AddKnownValue("MARCO-LAPTOP", "PC");
            var inner = new FakeEngine();
            var e = AnonEngine.Wrap(inner, anon);
            Check("avvolge un motore in rete", e is AnonEngine);
            Check("non avvolge un motore locale", AnonEngine.Wrap(new FakeEngine { Outside = false }, anon) is FakeEngine);
            Check("non avvolge con livello off", AnonEngine.Wrap(new FakeEngine(), new Anonymizer(Anonymizer.Off)) is FakeEngine);
            Check("Unwrap", AiCore.Unwrap(e) == inner);

            var req = new AiRequest { System = "Sei su MARCO-LAPTOP" };
            req.Messages.Add(new AiMessage("user", "Perché MARCO-LAPTOP non scrive a mario@acme.it?"));
            string toolHost = null;
            req.Tools = new List<AiTool> { new AiTool { Name = "ping", Description = "ping" } };
            req.RunTool = c => { toolHost = (string)c.Args["host"]; return "risposta da MARCO-LAPTOP in 3 ms"; };
            var shown = new StringBuilder();
            var res = e.Run(req, t => shown.Append(t), CancellationToken.None);
            Same("istruzioni con i segnaposti", inner.Seen.System, "Sei su [PC_1]");
            Same("messaggio con i segnaposti", inner.Seen.Messages[0].Text, "Perché [PC_1] non scrive a [EMAIL_1]?");
            Same("la richiesta dell'app non cambia", req.Messages[0].Text, "Perché MARCO-LAPTOP non scrive a mario@acme.it?");
            Same("lo strumento gira con i valori veri", toolHost, "MARCO-LAPTOP");
            Same("il risultato dello strumento torna con i segnaposti", inner.ToolResult, "risposta da [PC_1] in 3 ms");
            Same("risposta ripristinata", res.Text, "Ho controllato MARCO-LAPTOP e scritto a mario@acme.it.");
            Same("streaming ripristinato", shown.ToString(), "Ho controllato MARCO-LAPTOP e scritto a mario@acme.it.");
            // secondo giro: lo storico (in chiaro nell'app) riparte con i segnaposti
            req.Messages.Add(new AiMessage("assistant", res.Text));
            req.Messages.Add(new AiMessage("user", "E adesso?"));
            e.Run(req, null, CancellationToken.None);
            Same("storico con i segnaposti", inner.Seen.Messages[1].Text, "Ho controllato [PC_1] e scritto a [EMAIL_1].");
        }

        // ---------------------------------------------------------------------------------------------
        // Server HTTP minimo su 127.0.0.1: per ogni richiesta registra il corpo e risponde con la prossima risposta in coda
        sealed class FakeServer : IDisposable
        {
            readonly TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
            public readonly Queue<string> Replies = new Queue<string>();
            public readonly List<string> Bodies = new List<string>();
            public readonly List<string> Paths = new List<string>();
            public readonly List<string> Headers = new List<string>();
            public int Port { get { return ((IPEndPoint)listener.LocalEndpoint).Port; } }

            public FakeServer()
            {
                listener.Start();
                var th = new Thread(Loop) { IsBackground = true };
                th.Start();
            }

            void Loop()
            {
                while (true)
                {
                    TcpClient c;
                    try { c = listener.AcceptTcpClient(); } catch { return; }
                    try
                    {
                        using (c)
                        {
                            var s = c.GetStream();
                            var head = new StringBuilder();
                            while (!head.ToString().EndsWith("\r\n\r\n"))
                            {
                                int b = s.ReadByte();
                                if (b < 0) break;
                                head.Append((char)b);
                            }
                            string h = head.ToString();
                            int len = 0;
                            foreach (var line in h.Split(new[] { "\r\n" }, StringSplitOptions.None))
                                if (line.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase)) len = int.Parse(line.Substring(15).Trim());
                            var body = new byte[len];
                            int got = 0;
                            while (got < len) { int n = s.Read(body, got, len - got); if (n <= 0) break; got += n; }
                            string reply;
                            lock (this)
                            {
                                Bodies.Add(Encoding.UTF8.GetString(body));
                                Paths.Add(h.Split(' ')[1]);
                                Headers.Add(h);
                                reply = Replies.Count > 0 ? Replies.Dequeue() : "";
                            }
                            bool json = reply.StartsWith("{");
                            var bytes = Encoding.UTF8.GetBytes(reply);
                            var hdr = Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: " + (json ? "application/json" : "text/event-stream") +
                                                              "\r\nContent-Length: " + bytes.Length + "\r\nConnection: close\r\n\r\n");
                            s.Write(hdr, 0, hdr.Length);
                            s.Write(bytes, 0, bytes.Length);
                        }
                    }
                    catch { }
                }
            }

            public void Dispose() { try { listener.Stop(); } catch { } }
        }

        static string Sse(params string[] events) { return string.Join("", events.Select(e => "data: " + e + "\n\n")); }

        static void HttpEngines()
        {
            Section("motori HTTP");
            using (var srv = new FakeServer())
            {
                // ---- Claude: un giro di strumenti, poi il testo ----
                srv.Replies.Enqueue(Sse(
                    "{\"type\":\"message_start\",\"message\":{\"model\":\"claude-opus-5-5\"}}",
                    "{\"type\":\"content_block_start\",\"index\":0,\"content_block\":{\"type\":\"tool_use\",\"id\":\"tu1\",\"name\":\"ping\"}}",
                    "{\"type\":\"content_block_delta\",\"index\":0,\"delta\":{\"type\":\"input_json_delta\",\"partial_json\":\"{\\\"host\\\":\\\"[PC_1]\\\"}\"}}",
                    "{\"type\":\"content_block_stop\",\"index\":0}",
                    "{\"type\":\"message_delta\",\"delta\":{\"stop_reason\":\"tool_use\"}}",
                    "{\"type\":\"message_stop\"}"));
                srv.Replies.Enqueue(Sse(
                    "{\"type\":\"message_start\",\"message\":{\"model\":\"claude-opus-5-5\"}}",
                    "{\"type\":\"content_block_start\",\"index\":0,\"content_block\":{\"type\":\"text\",\"text\":\"\"}}",
                    "{\"type\":\"content_block_delta\",\"index\":0,\"delta\":{\"type\":\"text_delta\",\"text\":\"Risponde [P\"}}",
                    "{\"type\":\"content_block_delta\",\"index\":0,\"delta\":{\"type\":\"text_delta\",\"text\":\"C_1].\"}}",
                    "{\"type\":\"content_block_stop\",\"index\":0}",
                    "{\"type\":\"message_delta\",\"delta\":{\"stop_reason\":\"end_turn\"}}",
                    "{\"type\":\"message_stop\"}"));
                var claude = new ClaudeEngine { ApiKey = "k", BaseUrl = "http://127.0.0.1:" + srv.Port };
                var anon = new Anonymizer();
                anon.AddKnownValue("MARCO-LAPTOP", "PC");
                var e = AnonEngine.Wrap(claude, anon);
                var req = AiRequest.Simple("sys", "ping MARCO-LAPTOP");
                req.Tools = new List<AiTool> { new AiTool { Name = "ping", Description = "Ping a host",
                    Schema = new Dictionary<string, object> { { "type", "object" }, { "properties", new Dictionary<string, object> { { "host", new Dictionary<string, object> { { "type", "string" } } } } } } } };
                string ran = null;
                req.RunTool = c => { ran = (string)c.Args["host"]; return "MARCO-LAPTOP risponde in 2 ms"; };
                var shown = new StringBuilder();
                var res = e.Run(req, t => shown.Append(t), CancellationToken.None);
                Check("Claude: nessun errore", res.Ok, res.Error);
                Same("Claude: strumento con il valore vero", ran, "MARCO-LAPTOP");
                Same("Claude: risposta", res.Text, "Risponde MARCO-LAPTOP.");
                Same("Claude: streaming", shown.ToString(), "Risponde MARCO-LAPTOP.");
                Check("Claude: due richieste", srv.Bodies.Count == 2, srv.Bodies.Count.ToString());
                Check("Claude: il valore vero non esce mai", srv.Bodies.All(b => !b.Contains("MARCO-LAPTOP")), string.Join(" | ", srv.Bodies));
                Check("Claude: il risultato dello strumento parte con il segnaposto", srv.Bodies[1].Contains("[PC_1] risponde in 2 ms"), srv.Bodies[1]);
                Check("Claude: gli strumenti nella richiesta", srv.Bodies[0].Contains("\"input_schema\""));
                Check("Claude: intestazioni", srv.Headers[0].Contains("x-api-key: k") && srv.Headers[0].Contains("anthropic-version: 2026-10-21"));
                Same("Claude: percorso", srv.Paths[0], "/v1/messages");

                // ---- compatibile OpenAI (es. Mistral): streaming con un segnaposto spezzato, immagini ----
                srv.Bodies.Clear(); srv.Paths.Clear(); srv.Headers.Clear();
                srv.Replies.Enqueue(Sse(
                    "{\"model\":\"mistral-large\",\"choices\":[{\"delta\":{\"content\":\"Scrivi a [EM\"}}]}",
                    "{\"choices\":[{\"delta\":{\"content\":\"AIL_1] oggi\"},\"finish_reason\":\"stop\"}]}",
                    "[DONE]"));
                var mistral = new OpenAiEngine { BaseUrl = "http://127.0.0.1:" + srv.Port + "/v1", ApiKey = "mk", Model = "mistral-large", DisplayName = "Mistral" };
                var e2 = AnonEngine.Wrap(mistral, anon);
                var req2 = AiRequest.Simple(null, "A chi scrivo? mario@acme.it");
                req2.Messages[0].Jpegs.Add(new byte[] { 1, 2, 3 });
                shown.Clear();
                var res2 = e2.Run(req2, t => shown.Append(t), CancellationToken.None);
                Check("OpenAI: nessun errore", res2.Ok, res2.Error);
                Same("OpenAI: risposta", res2.Text, "Scrivi a mario@acme.it oggi");
                Same("OpenAI: streaming", shown.ToString(), "Scrivi a mario@acme.it oggi");
                Same("OpenAI: modello", res2.Model, "mistral-large");
                Same("OpenAI: percorso", srv.Paths[0], "/v1/chat/completions");
                Check("OpenAI: chiave", srv.Headers[0].Contains("Authorization: Bearer mk"));
                Check("OpenAI: immagine", srv.Bodies[0].Contains("data:image/jpeg;base64,AQID"));
                Check("OpenAI: email non esce", !srv.Bodies[0].Contains("mario@acme.it"), srv.Bodies[0]);

                // ---- embeddings, nell'ordine dei testi anche se il servizio li rimescola ----
                srv.Replies.Enqueue("{\"data\":[{\"index\":1,\"embedding\":[0.5,1]},{\"index\":0,\"embedding\":[1,2]}]}");
                var v = mistral.Embed(new[] { "uno", "due" }, CancellationToken.None);
                Check("embeddings: due vettori", v != null && v.Length == 2 && v[0][1] == 2f && v[1][0] == 0.5f);
                Same("embeddings: percorso", srv.Paths[srv.Paths.Count - 1], "/v1/embeddings");

                // ---- errore del servizio ----
                var bad = new OpenAiEngine { BaseUrl = "http://127.0.0.1:1/v1", Model = "x", DisplayName = "Prova", TimeoutMs = 3000 };
                var r3 = bad.Run(AiRequest.Simple(null, "ciao"), null, CancellationToken.None);
                Check("errore di connessione con il nome", r3.Error != null && r3.Error.StartsWith("Prova:"), r3.Error);
            }
        }

        // ---------------------------------------------------------------------------------------------
        static void Store()
        {
            Section("impostazioni comuni");
            string dir = Path.Combine(Path.GetTempPath(), "corbol-ai-test-" + Guid.NewGuid().ToString("N"));
            AiStore.FilePath = Path.Combine(dir, "ai.txt");
            try
            {
                Check("all'inizio non esiste", !AiStore.Exists);
                Same("valore predefinito", AiStore.Get("provider", "claudecode"), "claudecode");
                AiStore.Set("provider", "openai");
                AiStore.Set("anon.words", "Acme;Fenice\nriga due");
                AiStore.SetSecret("openai.key", "sk-segreta");
                Check("ora esiste", AiStore.Exists);
                Same("valore salvato", AiStore.Get("provider", ""), "openai");
                Same("a capo conservato", AiStore.Get("anon.words", ""), "Acme;Fenice\nriga due");
                Same("chiave cifrata", AiStore.GetSecret("openai.key"), "sk-segreta");
                string file = File.ReadAllText(AiStore.FilePath);
                Check("la chiave non è in chiaro nel file", !file.Contains("sk-segreta") && file.Contains("openai.key=dpapi:"));
                Check("chiavi condivise", AiStore.IsShared("provider") && AiStore.IsShared("anon.level") && !AiStore.IsShared("local.model"));
                // un'altra app cambia il file: si rilegge (dopo un secondo)
                File.WriteAllText(AiStore.FilePath, "provider=claude\n");
                File.SetLastWriteTimeUtc(AiStore.FilePath, DateTime.UtcNow.AddSeconds(5));
                Thread.Sleep(1100);
                Same("rilegge le modifiche delle altre app", AiStore.Get("provider", ""), "claude");
                var an = AiStore.NewAnonymizer(Anonymizer.Standard);
                Check("anonimizzatore con i valori noti del PC", an.Count >= 1);
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }
        }

        // ---------------------------------------------------------------------------------------------
        static void Misc()
        {
            Section("varie");
            Same("Mistral dall'indirizzo", AiPresets.ByUrl("https://api.mistral.ai/v1/").Name, "Mistral");
            Same("nome del motore dal preset", new OpenAiEngine { BaseUrl = "https://api.mistral.ai/v1" }.Name, "Mistral");
            Check("Ollama è sul PC", AiPresets.ById("ollama").Local && AiCore.IsLocalUrl(AiPresets.ById("ollama").Url));
            Check("Mistral non è sul PC", !AiCore.IsLocalUrl("https://api.mistral.ai/v1"));
            var cc = new ClaudeCodeEngine();
            Check("Claude Code senza strumenti", cc.Arguments("s.txt").Contains("--tools \"\"") && !cc.Arguments("s.txt").Contains("WebFetch"));
            cc.Web = true;
            Check("Claude Code con il web: solo ricerca e lettura", cc.Arguments("s.txt").Contains("--tools \"WebSearch,WebFetch\""));
            var r = new AiRequest();
            r.Messages.Add(new AiMessage("user", "uno")); r.Messages.Add(new AiMessage("assistant", "due")); r.Messages.Add(new AiMessage("user", "tre"));
            Same("Claude Code: conversazione in un messaggio", ClaudeCodeEngine.UserText(r), "<conversation_so_far>\n<user>\nuno\n</user>\n<assistant>\ndue\n</assistant>\n</conversation_so_far>\n\ntre");
            Check("Luhn", Anonymizer.LuhnOk("4111111111111111") && !Anonymizer.LuhnOk("4111111111111112"));
            Check("IBAN", Anonymizer.IbanOk("IT60X0542811101000000123456") && !Anonymizer.IbanOk("IT61X0542811101000000123456"));
            Check("CF", Anonymizer.CfOk("BNCLRA90A41F205I") && !Anonymizer.CfOk("BNCLRA90A41F205J"));
            Check("P.IVA", Anonymizer.PivaOk("01234567897") && !Anonymizer.PivaOk("01234567898"));
        }
    }
}
