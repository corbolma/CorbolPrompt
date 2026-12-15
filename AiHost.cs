// Quel che CorbolPrompt mette nella finestra comune delle impostazioni dell'assistente (CorbolAiForm.cs, uguale in tutte le
// app Corbol): il testo introduttivo, le sue opzioni, settings.txt e il suo assistente locale.
using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using Corbol;

namespace CorbolPrompt
{
    static class AiSettingsForm
    {
        public static void ShowFor(IWin32Window owner) { AiSettingsWindow.ShowFor(owner, Host()); }

        static AiFormHost Host()
        {
            var h = new AiFormHost
            {
                App = "CorbolPrompt",
                Intro = L.T("L'assistente spiega comandi ed errori e propone comandi da eseguire: li esegui tu, con un clic. All'assistente vanno le tue richieste, la shell e la cartella della scheda, i nomi delle altre schede e, se lo permetti, le ultime righe del terminale (anche delle schede che nomini). Con Claude Code, se lo permetti, può anche cercare su internet.",
                             "The assistant explains commands and errors and suggests commands to run: you run them, with a click. The assistant gets your requests, the shell and folder of the tab, the names of the other tabs and, if you allow it, the last lines of the terminal (also of the tabs you name). With Claude Code, if you allow it, it can also search the internet."),
                EnableText = L.T("Usa l'assistente IA in CorbolPrompt", "Use the AI assistant in CorbolPrompt"),
                DefaultEnabled = true, DefaultProvider = AiSettings.ClaudeCode, DefaultEffort = "",
                Get = k => Settings.Get(k, (string)null), Set = (k, v) => Settings.Set(k, v), Remove = Settings.Remove, Save = Settings.Save,
                Protect = Secret.Protect, Unprotect = Secret.Unprotect,
                Anon = () => AiSettings.Anon,
                Local = new LocalHost(),
                LocalNote = L.T("Ministral 3 (Mistral AI) o Qwen3.5 (Alibaba) con llama.cpp. Più lento e meno preciso di Claude: va bene per domande semplici. Serve un PC con almeno 16 GB di RAM.",
                             "Ministral 3 (Mistral AI) or Qwen3.5 (Alibaba) with llama.cpp. Slower and less precise than Claude: fine for simple questions. Needs a PC with at least 16 GB of RAM.")
            };
            h.Options.Add(new AiOption
            {
                Text = L.T("Manda all'assistente le ultime righe del terminale",
                             "Send the assistant the last lines of the terminal"),
                Note = L.T("Così vede l'output e gli errori dei comandi. Toglila se sullo schermo ci sono password o dati riservati.",
                             "So it sees the output and errors of commands. Turn it off if there are passwords or confidential data on the screen."),
                Get = () => AiSettings.SendScreen, Set = v => AiSettings.SendScreen = v
            });
            h.Options.Add(new AiOption
            {
                Text = L.T("Permetti all'agente di WebLince di navigare da solo",
                             "Allow the WebLince agent to browse on its own"),
                Note = L.T("Con «agente <compito>» l'IA cerca e apre pagine da sola. Le parole del compito arrivano al motore di ricerca (DuckDuckGo); prima di aprire ogni sito nuovo ti chiede il permesso. Le pagine possono contenere istruzioni nascoste per l'IA: i comandi partono comunque solo con un tuo clic.",
                             "With “agent <task>” the AI searches and opens pages on its own. The words of the task reach the search engine (DuckDuckGo); before opening each new site it asks you. Pages may hide instructions for the AI: commands still run only with your click."),
                Get = () => AiSettings.LinceAgent, Set = v => AiSettings.LinceAgent = v
            });
            h.Options.Add(new AiOption
            {
                Text = L.T("File, programmi e dispositivi solo all'assistente locale",
                             "Files, programs and devices only to the local assistant"),
                Note = L.T("Per (agent ...) del Lisp. Se la togli, prima di mandare a un servizio in rete il contenuto di un file, l'elenco dei programmi o i dispositivi della rete ti chiede il permesso (i dati personali partono comunque come segnaposti).",
                             "For the Lisp (agent ...). If you turn it off, before sending a file's content, the list of programs or the network devices to an online service it asks you (personal data still leave as placeholders)."),
                Get = () => AiSettings.PrivateLocal, Set = v => AiSettings.PrivateLocal = v
            });
            return h;
        }
    }

    // Il catalogo e il llama-server di CorbolPrompt (AiLocal.cs) visti dalla finestra comune
    sealed class LocalHost : AiLocalHost
    {
        // uno solo per tutta l'app: uno scaricamento fermato deve finire prima che ne parta un altro
        static readonly AiDownloader dl = new AiDownloader();
        static LocalHost current;

        static LocalHost()
        {
            dl.Progress += st =>
            {
                var h = current != null ? current.Progress : null;
                if (h != null) h(new AiLocalProgress { Text = st.Text, Error = st.Error, Done = st.Done, Total = st.Total, Finished = st.Finished });
            };
        }

        public LocalHost()
        {
            current = this;
            DefaultModel = AiCatalog.Recommended().Id;
        }

        static string Variant(bool gpu) { return gpu ? "vulkan" : "cpu"; }

        public override AiLocalModel[] Models()
        {
            var rec = AiCatalog.Recommended();
            return AiCatalog.Models.Select(m => new AiLocalModel
            {
                Id = m.Id, Name = m.Name, Size = m.TotalSize, Info = null, Why = AiCatalog.Unsuitable(m), Recommended = m == rec
            }).ToArray();
        }

        // null per un file .gguf dell'utente: non c'è niente da scaricare
        static AiModel Catalog(string id) { return IsOwnFile(id) ? null : AiCatalog.Find(id); }

        public override long ModelMissing(string id)
        {
            var m = Catalog(id);
            return m == null ? 0 : AiDownloader.ModelMissingBytes(m);
        }
        public override bool EngineReady(bool gpu) { return AiDownloader.LlamaReady(Variant(gpu)); }
        public override long EngineSize(bool gpu) { return AiDownloader.LlamaSize(Variant(gpu)); }
        public override string SharedFrom(string id, bool gpu) { return AiDownloader.LlamaFromOtherApp(Variant(gpu)) ?? AiDownloader.LlamaFromOtherApp("cpu"); }
        public override long UsedBytes() { return AiDownloader.UsedBytes(); }
        public override void RemoveAll() { AiDownloader.RemoveAll(); }
        public override bool Busy { get { return dl.Busy; } }
        public override void Start(string id, bool gpu) { dl.Start(Catalog(id), Variant(gpu)); }
        public override void Cancel() { dl.Cancel(); }
        public override IAiEngine Engine { get { return LocalAi.Instance; } }
        public override void Stop() { LocalAi.Instance.Stop(); }
        public override double MeasureSpeed(bool gpu, CancellationToken cancel) { return LocalAi.Instance.MeasureSpeed(gpu, cancel); }
    }
}
