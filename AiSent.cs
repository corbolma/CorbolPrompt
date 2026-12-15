// "Vedi cosa parte...": l'ultima richiesta del pannello dell'assistente, com'è partita verso il servizio (con i
// segnaposti al posto dei dati personali). AiSent è la copia presa al momento dell'invio, AiSentForm la mostra.
// La copia sta solo in memoria, una per scheda; "Nuova chat" la cancella.
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Corbol;

namespace CorbolPrompt
{
    sealed class AiSent
    {
        public string Service;          // nome del servizio, con l'account
        public DateTime When;
        public string System, Message;  // istruzioni dell'app; conversazione precedente e domanda
        public int LastStart;           // dove comincia, in Message, l'ultimo messaggio
        public int Images;              // immagini allegate: partono come sono
        public bool Outside;            // false = motore sul PC, non esce niente
        public bool Hidden;             // i dati personali sono stati sostituiti
        public bool ClaudeCode, Web;
        public HashSet<string> Holders = new HashSet<string>();   // i segnaposti veri (non un "[ABC_1]" scritto dall'utente)

        // La richiesta come la riceve il servizio. Va chiamata prima di Run: la tabella dei segnaposti è la stessa,
        // quindi Run manda questo stesso testo.
        public static AiSent Of(IAiEngine engine, AiRequest req)
        {
            var anon = engine as AnonEngine;
            var r = anon != null ? anon.Outgoing(req) : req;
            var cc = AiCore.Unwrap(engine) as ClaudeCodeEngine;
            var s = new AiSent
            {
                Service = AiCore.DisplayName(engine), When = DateTime.Now, System = Lines(r.System), Outside = engine.SendsTextOutside,
                Hidden = anon != null, ClaudeCode = cc != null, Web = cc != null && cc.Web, Images = r.Messages.Sum(m => m.Jpegs.Count)
            };
            string last = r.Messages.Count > 0 ? Lines(r.Messages[r.Messages.Count - 1].Text) : "";
            if (cc != null) s.Message = Lines(ClaudeCodeEngine.UserText(r));   // Claude Code riceve un testo solo
            else
            {
                var sb = new StringBuilder();
                foreach (var m in r.Messages)
                {
                    if (sb.Length > 0) sb.Append("\n\n");
                    if (r.Messages.Count > 1) sb.Append("── ").Append(m.Role).Append(" ──\n");
                    sb.Append(Lines(m.Text));
                }
                s.Message = sb.ToString();
            }
            s.LastStart = s.Message.Length - last.Length;
            if (anon != null) foreach (var e in anon.Anon.Entries()) s.Holders.Add(e.Holder);
            return s;
        }

        static string Lines(string t) { return (t ?? "").Replace("\r\n", "\n").Replace('\r', '\n'); }

        static readonly Regex HolderRx = new Regex(@"\[[A-Z][A-Z_]*_\d+\]");

        // Dove sono i segnaposti nel testo, per evidenziarli
        public List<Match> Marks(string text) { return HolderRx.Matches(text).Cast<Match>().Where(m => Holders.Contains(m.Value)).ToList(); }

        // Quanti dati diversi sono stati nascosti in questa richiesta
        public int HiddenCount { get { return Marks(System).Concat(Marks(Message)).Select(m => m.Value).Distinct().Count(); } }

        public string Note()
        {
            string s;
            if (!Outside)
                s = L.T("Questo servizio gira sul PC: i dati non escono, quindi il testo è quello vero.",
                        "This service runs on the PC: data does not leave it, so the text is the real one.");
            else if (!Hidden)
                s = L.T("Attenzione: hai scelto di non nascondere i dati personali, quindi il testo è partito con i valori veri.",
                        "Warning: you chose not to hide personal data, so the text left with the real values.");
            else
                s = L.F("Il testo è partito così. Dati personali sostituiti in questa richiesta: {0} (evidenziati in giallo). Controlla che non sia rimasto in chiaro qualcosa: se serve, aggiungilo alle parole riservate nelle impostazioni.",
                        "The text left like this. Personal data replaced in this request: {0} (highlighted in yellow). Check that nothing was left in clear: if needed, add it to the private words in the settings.", HiddenCount);
            if (Outside && Images > 0) s += " " + L.F("Immagini partite come sono: {0}.", "Images sent as they are: {0}.", Images);
            if (ClaudeCode)
                s += " " + L.T("Claude Code può aggiungere informazioni sue (per esempio sull'account), che qui non si vedono.",
                               "Claude Code may add information of its own (for example about the account), which is not shown here.");
            if (Web)
                s += " " + L.T("Con la ricerca su internet si aggiungono anche le istruzioni per usarla.", "With internet search, the instructions for using it are added too.");
            return s;
        }
    }

    sealed class AiSentForm : Form
    {
        readonly AiSent sent;
        readonly float scale;
        readonly TabControl tabs = new TabControl();
        readonly RichTextBox message, system;

        int S(int v) { return (int)Math.Round(v * scale); }

        public AiSentForm(AiSent sent)
        {
            this.sent = sent;
            using (var g = Graphics.FromHwnd(IntPtr.Zero)) scale = g.DpiX / 96f;
            Text = L.T("Cosa è partito", "What was sent") + " · " + sent.Service + " · " + sent.When.ToString("HH:mm:ss");
            FormBorderStyle = FormBorderStyle.Sizable;
            MinimizeBox = false;
            ShowInTaskbar = ShowIcon = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleMode = AutoScaleMode.None;
            Font = new Font("Segoe UI", 9f);
            BackColor = Color.White;
            ClientSize = new Size(S(760), S(560));
            MinimumSize = new Size(S(520), S(360));

            var note = new Label { Dock = DockStyle.Top, Height = S(82), Padding = new Padding(S(12), S(10), S(12), S(4)), Text = sent.Note(),
                                   ForeColor = sent.Outside && !sent.Hidden ? Color.Firebrick : Color.DimGray };
            message = Box();
            system = Box();
            tabs.Dock = DockStyle.Fill;
            tabs.TabPages.Add(Page(L.T("Conversazione e domanda", "Conversation and question"), message));
            tabs.TabPages.Add(Page(L.T("Istruzioni dell'app", "App instructions"), system));
            var middle = new Panel { Dock = DockStyle.Fill, Padding = new Padding(S(12), 0, S(12), 0) };
            middle.Controls.Add(tabs);

            var bottom = new Panel { Dock = DockStyle.Bottom, Height = S(50) };
            var table = new Button { Text = L.T("Vedi i dati nascosti...", "See the hidden data..."), Location = new Point(S(12), S(10)), Size = new Size(S(170), S(30)), Visible = sent.Hidden };
            table.Click += delegate { using (var f = new AnonTableForm(AiSettings.Anon)) f.ShowDialog(this); };
            var copy = new Button { Text = L.T("Copia", "Copy"), Size = new Size(S(90), S(30)), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            copy.Click += delegate
            {
                string s = tabs.SelectedIndex == 0 ? sent.Message : sent.System;
                if (s.Length > 0) try { Clipboard.SetText(s.Replace("\n", "\r\n")); } catch (System.Runtime.InteropServices.ExternalException) { }
            };
            var close = new Button { Text = L.T("Chiudi", "Close"), Size = new Size(S(90), S(30)), Anchor = AnchorStyles.Top | AnchorStyles.Right, DialogResult = DialogResult.Cancel };
            bottom.Width = ClientSize.Width;
            close.Location = new Point(bottom.Width - S(102), S(10));
            copy.Location = new Point(bottom.Width - S(200), S(10));
            bottom.Controls.AddRange(new Control[] { table, copy, close });

            Controls.Add(middle);
            Controls.Add(note);
            Controls.Add(bottom);
            AcceptButton = close; CancelButton = close;
        }

        static RichTextBox Box()
        {
            return new RichTextBox { Dock = DockStyle.Fill, ReadOnly = true, BackColor = Color.White, BorderStyle = BorderStyle.None, DetectUrls = false,
                                     HideSelection = false, Font = new Font("Consolas", 9.5f) };
        }

        static TabPage Page(string title, RichTextBox box)
        {
            var p = new TabPage(title) { BackColor = Color.White, Padding = new Padding(6) };
            p.Controls.Add(box);
            return p;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Fill(message, sent.Message, sent.LastStart);
            Fill(system, sent.System, 0);
            ActiveControl = message;
        }

        void Fill(RichTextBox box, string text, int top)
        {
            box.Text = text;
            foreach (var m in sent.Marks(text))
            {
                box.Select(m.Index, m.Length);
                box.SelectionBackColor = Color.FromArgb(255, 236, 140);
            }
            // si parte dall'ultimo messaggio: la conversazione precedente è sopra
            box.Select(box.TextLength, 0);
            box.ScrollToCaret();
            box.Select(Math.Max(0, Math.Min(top, box.TextLength)), 0);
            box.ScrollToCaret();
        }
    }
}
