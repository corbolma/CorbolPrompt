// Test della finestra comune delle impostazioni dell'assistente (CorbolAiForm.cs), con un'app finta: cosa si salva con
// OK, cosa torna com'era con Annulla, impostazioni comuni e proprie. Fanno parte di test-ai.bat.
// La finestra si apre fuori dallo schermo; nessuna chiamata in rete, nessun file reale.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Corbol;

namespace CorbolPrompt
{
    static partial class AiTests
    {
        sealed class FakeLocal : AiLocalHost
        {
            public int Stops;
            public long Need = 0;
            public FakeLocal() { DefaultModel = "uno"; }
            public override AiLocalModel[] Models()
            {
                return new[] { new AiLocalModel { Id = "uno", Name = "Uno", Size = 5L << 30, Recommended = true },
                               new AiLocalModel { Id = "due", Name = "Due", Size = 9L << 30, Why = "RAM insufficiente" } };
            }
            public override long ModelMissing(string id) { return IsOwnFile(id) ? 0 : Need; }
            public override bool EngineReady(bool gpu) { return !gpu; }      // solo il motore per il processore
            public override long EngineSize(bool gpu) { return gpu ? 60 : 30; }
            public override string SharedFrom(string id, bool gpu) { return null; }
            public override long UsedBytes() { return 0; }
            public override void RemoveAll() { }
            public override bool Busy { get { return false; } }
            public override void Start(string id, bool gpu) { }
            public override void Cancel() { }
            public override IAiEngine Engine { get { return null; } }
            public override void Stop() { Stops++; }
            public override double MeasureSpeed(bool gpu, CancellationToken cancel) { return 0; }
        }

        // Un'app finta: settings.txt è un dizionario
        sealed class FakeApp
        {
            public readonly Dictionary<string, string> Set = new Dictionary<string, string>();
            public readonly FakeLocal Local = new FakeLocal();
            public bool Option = true;
            public int Saves, Changed;
            public AiFormHost Host()
            {
                var h = new AiFormHost
                {
                    App = "Finta", Intro = "Prova", EnableText = "Usa l'assistente", LocalNote = "Nota", Local = Local,
                    Get = k => { string v; return Set.TryGetValue(k, out v) ? v : null; }, Set = (k, v) => Set[k] = v, Remove = k => Set.Remove(k),
                    Save = () => Saves++, Changed = () => Changed++,
                    Protect = s => "cifrata:" + s, Unprotect = s => s.Replace("cifrata:", ""),
                    Anon = () => new Anonymizer(Anonymizer.Standard)
                };
                h.Options.Add(new AiOption { Text = "Opzione", Get = () => Option, Set = v => Option = v });
                return h;
            }
        }

        static AiSettingsWindow OpenForm(AiFormHost h)
        {
            var f = new AiSettingsWindow(h) { StartPosition = FormStartPosition.Manual, Location = new Point(-9000, -9000), ShowInTaskbar = false };
            f.Show();
            return f;
        }
        static C Ctl<C>(AiSettingsWindow f, string name) where C : class
        {
            return (C)typeof(AiSettingsWindow).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(f);
        }
        static IEnumerable<Control> Deep(Control c) { return c.Controls.Cast<Control>().SelectMany(x => new[] { x }.Concat(Deep(x))); }
        static void Click(AiSettingsWindow f, string text) { ((Button)Deep(f).First(c => c is Button && c.Text == text)).PerformClick(); Application.DoEvents(); }
        static string Cancel { get { return AiCore.T("Annulla", "Cancel"); } }

        static void FormTests()
        {
            Section("finestra delle impostazioni");
            string dir = Path.Combine(Path.GetTempPath(), "corbol-ai-test-" + Guid.NewGuid().ToString("N"));
            AiStore.FilePath = Path.Combine(dir, "ai.txt");
            try
            {
                // ---- app nuova: impostazioni comuni; si scrive solo ciò che cambia ----
                var app = new FakeApp();
                var f = OpenForm(app.Host());
                Check("app nuova: impostazioni comuni", Ctl<CheckBox>(f, "chShared").Checked);
                Check("accesa di base", Ctl<CheckBox>(f, "chOn").Checked);
                Ctl<RadioButton>(f, "rClaude").Checked = true;
                Ctl<TextBox>(f, "tClaudeKey").Text = "sk-ant-prova";
                Deep(f).OfType<CheckBox>().First(c => c.Text == "Opzione").Checked = false;
                Click(f, "OK");
                Check("chiusa con OK", f.IsDisposed || !f.Visible);
                Same("servizio comune", AiStore.Get("provider", null), "claude");
                Same("chiave comune", AiStore.GetSecret("claude.key"), "sk-ant-prova");
                Check("chiave cifrata nel file", !File.ReadAllText(AiStore.FilePath).Contains("sk-ant-prova"));
                Check("i valori non toccati restano predefiniti", AiStore.Get("claude.model", null) == null && AiStore.Get("anon.level", null) == null && AiStore.Get("openai.url", null) == null);
                Check("niente servizio nell'app", !app.Set.ContainsKey("ai.provider") && app.Set["ai.shared"] == "1");
                Check("modello locale mai scelto: non si scrive", !app.Set.ContainsKey("ai.local.model") && !app.Set.ContainsKey("ai.local.variant"));
                Check("opzione dell'app", !app.Option);
                Check("salvata una volta, app avvisata", app.Saves == 1 && app.Changed == 1);
                Check("locale fermato se non si usa", app.Local.Stops == 1);

                // ---- un'altra app le trova già; Annulla non scrive niente ----
                var app2 = new FakeApp();
                string before = File.ReadAllText(AiStore.FilePath);
                f = OpenForm(app2.Host());
                Check("servizio dell'altra app", Ctl<RadioButton>(f, "rClaude").Checked);
                Same("chiave dell'altra app", Ctl<TextBox>(f, "tClaudeKey").Text, "sk-ant-prova");
                Check("chiave coperta", Ctl<TextBox>(f, "tClaudeKey").UseSystemPasswordChar);
                Ctl<RadioButton>(f, "rCode").Checked = true;
                Ctl<CheckBox>(f, "chOn").Checked = false;
                Click(f, Cancel);
                Check("Annulla chiude", f.IsDisposed || !f.Visible);
                Check("Annulla non scrive", app2.Set.Count == 0 && app2.Saves == 0 && File.ReadAllText(AiStore.FilePath) == before);

                // ---- memoria: un interruttore solo, anche per un'app con impostazioni proprie ----
                Check("memoria accesa di base, non scritta", AiStore.Brain && AiStore.Get("brain", null) == null);
                var appB = new FakeApp();
                appB.Set["ai.shared"] = "0"; appB.Set["ai.provider"] = "claudecode";
                f = OpenForm(appB.Host());
                Check("memoria: casella accesa", Ctl<CheckBox>(f, "chBrain").Checked);
                Ctl<CheckBox>(f, "chBrain").Checked = false;
                Click(f, Cancel);
                Check("memoria: Annulla non la spegne", AiStore.Brain);
                f = OpenForm(appB.Host());
                Ctl<CheckBox>(f, "chBrain").Checked = false;
                Click(f, "OK");
                Check("memoria spenta per tutte", !AiStore.Brain && !appB.Set.ContainsKey("ai.brain"));
                f = OpenForm(new FakeApp().Host());
                Check("memoria: l'altra app la vede spenta", !Ctl<CheckBox>(f, "chBrain").Checked);
                Ctl<CheckBox>(f, "chBrain").Checked = true;
                Click(f, "OK");
                Check("memoria riaccesa dall'altra app", AiStore.Brain);
                before = File.ReadAllText(AiStore.FilePath);

                // ---- app già configurata da sola: tiene le sue finché non si sceglie ----
                var app3 = new FakeApp();
                app3.Set["ai.provider"] = "openai"; app3.Set["ai.openai.url"] = "https://api.mistral.ai/v1"; app3.Set["ai.openai.model"] = "m1"; app3.Set["ai.openai.key"] = "cifrata:k3";
                f = OpenForm(app3.Host());
                Check("app già configurata: le sue", !Ctl<CheckBox>(f, "chShared").Checked && Ctl<RadioButton>(f, "rOpen").Checked);
                Same("servizio riconosciuto dall'indirizzo", Ctl<ComboBox>(f, "cPreset").Text, "Mistral");
                Ctl<CheckBox>(f, "chShared").Checked = true;
                Check("comuni: si vedono quelle delle altre app", Ctl<RadioButton>(f, "rClaude").Checked);
                Ctl<CheckBox>(f, "chShared").Checked = false;
                Check("tolte: tornano le sue", Ctl<RadioButton>(f, "rOpen").Checked && Ctl<ComboBox>(f, "cModel").Text == "m1" && Ctl<TextBox>(f, "tKey").Text == "k3");
                Ctl<ComboBox>(f, "cEffort").SelectedIndex = 1;
                Ctl<TextBox>(f, "tKey").Text = "k4";
                Ctl<TextBox>(f, "tWords").Text = " Acme ; ;Fenice";
                Click(f, "OK");
                Same("impegno", app3.Set["ai.claude.effort"], "low");
                Same("chiave propria cifrata dall'app", app3.Set["ai.openai.key"], "cifrata:k4");
                Same("parole riservate ripulite", app3.Set["ai.anon.words"], "Acme;Fenice");
                Check("le comuni non cambiano", File.ReadAllText(AiStore.FilePath) == before);

                // ---- assistenza: impostazioni comuni vietate ----
                var h4 = new FakeApp().Host();
                h4.SharedAllowed = false;
                f = OpenForm(h4);
                Check("comuni vietate", !Ctl<CheckBox>(f, "chShared").Checked && !Ctl<CheckBox>(f, "chShared").Enabled && Ctl<RadioButton>(f, "rCode").Checked);
                Click(f, Cancel);

                // ---- assistente locale ----
                var app5 = new FakeApp();
                app5.Set["ai.provider"] = "local"; app5.Set["ai.local.crashes"] = "3"; app5.Set["ai.local.variant"] = "cpu";
                string own = Path.Combine(dir, "mio.gguf");
                File.WriteAllText(own, "x");
                app5.Set["ai.local.model"] = own;
                f = OpenForm(app5.Host());
                var cm = Ctl<ComboBox>(f, "cLocalModel");
                Check("file .gguf nell'elenco", cm.Items.Count == 4 && cm.SelectedIndex == 2 && cm.Text.Contains("mio.gguf"));
                Check("scheda video spenta", !Ctl<CheckBox>(f, "chGpu").Checked);
                Check("pronto, niente da scaricare", !Ctl<Button>(f, "btDownload").Visible);
                cm.SelectedIndex = 1;
                Check("modello troppo grande: non si scarica", !Ctl<Button>(f, "btDownload").Enabled && Ctl<Label>(f, "lLocal").Text.Contains("RAM insufficiente"));
                cm.SelectedIndex = 0;
                Ctl<CheckBox>(f, "chGpu").Checked = true;
                Click(f, "OK");
                Same("modello salvato", app5.Set["ai.local.model"], "uno");
                Same("variante salvata", app5.Set["ai.local.variant"], "auto");
                Same("arresti azzerati", app5.Set["ai.local.crashes"], "0");
                Check("motore fermato: riparte con il nuovo modello", app5.Local.Stops == 1);
                Check("scheda video: per partire basta il processore", app5.Local.Missing("uno", true) == 0);
                app5.Local.CpuEngineIsEnough = false;
                Check("dove serve il suo motore si scarica", app5.Local.Missing("uno", true) == 60);

                // ---- app senza assistente locale ----
                var h6 = new FakeApp().Host();
                h6.Local = null;
                f = OpenForm(h6);
                Check("senza locale: scelta spenta", !Ctl<RadioButton>(f, "rLocal").Enabled && !Ctl<Button>(f, "btSpeed").Enabled);
                Click(f, Cancel);
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }
            using (var srv = new FakeServer())
            {
                srv.Replies.Enqueue("{\"timings\":{\"predicted_per_second\":3.5}}");
                srv.Replies.Enqueue("{\"timings\":{\"predicted_per_second\":12.25}}");
                double v = new OpenAiEngine { BaseUrl = "http://127.0.0.1:" + srv.Port + "/v1", ApiKey = "k", Model = "local" }.MeasureSpeed(CancellationToken.None);
                Check("velocità: vale la seconda risposta", v == 12.25 && srv.Bodies.Count == 2, v.ToString());
            }
        }
    }
}
