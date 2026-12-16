// "★ Ricorda...", sotto le risposte del pannello dell'assistente: salva domanda e risposta nella memoria del Lisp
// (LispBrain.cs), come farebbe (learn "domanda" "risposta"). Decide sempre l'utente, che prima rilegge e corregge:
// una domanda del pannello dipende spesso da quello che c'è sullo schermo, e da sola non vorrebbe dire niente.
// Quello che si salva da qui conta come insegnato dall'utente: non parte mai verso un servizio in rete.
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Corbol;

namespace CorbolPrompt
{
    // Un link nel testo della conversazione, che non è un indirizzo
    static class ChatLink
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode, Pack = 4)]
        struct CHARFORMAT2
        {
            public int cbSize; public uint dwMask, dwEffects; public int yHeight, yOffset, crTextColor; public byte bCharSet, bPitchAndFamily;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string szFaceName;
            public short wWeight, sSpacing; public int crBackColor, lcid, dwReserved; public short sStyle, wKerning;
            public byte bUnderlineType, bAnimation, bRevAuthor, bReserved1;
        }
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, ref CHARFORMAT2 f);
        const int EM_GETCHARFORMAT = 0x43A, EM_SETCHARFORMAT = 0x444;
        const uint CFM_LINK = 0x20;

        static CHARFORMAT2 Format() { return new CHARFORMAT2 { cbSize = Marshal.SizeOf(typeof(CHARFORMAT2)), dwMask = CFM_LINK }; }

        // Aggiunge in fondo una riga con il link; torna la posizione del suo primo carattere
        public static int Append(RichTextBox box, string label)
        {
            int start = box.TextLength;
            box.Select(start, 0);
            box.SelectionFont = box.Font;
            box.AppendText(label + "\n");   // l'a capo resta fuori dal link, così il testo che segue non lo eredita
            box.Select(start, label.Length);
            var f = Format();
            f.dwEffects = CFM_LINK;
            SendMessage(box.Handle, EM_SETCHARFORMAT, (IntPtr)1, ref f);
            box.Select(box.TextLength, 0);
            return start;
        }

        public static bool IsLink(RichTextBox box, int pos)
        {
            box.Select(pos, 1);
            var f = Format();
            SendMessage(box.Handle, EM_GETCHARFORMAT, (IntPtr)1, ref f);
            return (f.dwEffects & CFM_LINK) != 0;
        }
    }

    // Una risposta che si può ricordare, e dove sta il suo link nella conversazione
    sealed class Memorable
    {
        public int Start, Length;
        public string Question, Answer;
    }

    sealed class RememberForm : Form
    {
        readonly Interp lisp;
        readonly TextBox question = new TextBox(), answer = new TextBox();
        readonly Label status = new Label();
        readonly CheckBox chDays = new CheckBox();
        readonly NumericUpDown days = new NumericUpDown { Minimum = 1, Maximum = 36500, Value = 7 };
        readonly Button save = new Button();

        public string SavedQuestion { get { return question.Text.Trim(); } }
        public string SavedAnswer { get { return answer.Text.Replace("\r\n", "\n").Trim(); } }

        public RememberForm(Interp lisp, string q, string a)
        {
            this.lisp = lisp;
            float scale;
            using (var g = Graphics.FromHwnd(IntPtr.Zero)) scale = g.DpiX / 96f;
            Func<int, int> S = v => (int)Math.Round(v * scale);
            Text = L.T("Ricorda", "Remember");
            MinimizeBox = false;
            ShowInTaskbar = ShowIcon = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleMode = AutoScaleMode.None;
            Font = new Font("Segoe UI", 9f);
            BackColor = Color.White;
            ClientSize = new Size(S(560), S(440));
            MinimumSize = new Size(S(460), S(380));

            var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 7, Padding = new Padding(S(12), S(10), S(12), S(10)) };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int i = 0; i < 7; i++) grid.RowStyles.Add(i == 4 ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.AutoSize));
            Func<string, Color, Label> label = (text, color) => new Label { Text = text, AutoSize = true, ForeColor = color, Margin = new Padding(0, 0, 0, S(4)), MaximumSize = new Size(S(530), 0) };

            grid.Controls.Add(label(L.T("Scrivi la domanda in modo che si capisca da sola, anche fra un mese. Accorcia pure la risposta. Nella scheda Lisp la ritrovi con (know \"domanda\").",
                                        "Write the question so that it makes sense on its own, even in a month. Feel free to shorten the answer. In the Lisp tab you get it back with (know \"question\")."), Color.DimGray), 0, 0);
            grid.Controls.Add(label(L.T("Domanda", "Question"), Color.Black), 0, 1);
            question.Dock = DockStyle.Fill;
            question.Margin = new Padding(0, 0, 0, S(8));
            question.Text = Regex.Replace(q ?? "", @"\s+", " ").Trim();
            grid.Controls.Add(question, 0, 2);
            grid.Controls.Add(label(L.T("Risposta", "Answer"), Color.Black), 0, 3);
            answer.Dock = DockStyle.Fill;
            answer.Multiline = true;
            answer.AcceptsReturn = true;
            answer.MaxLength = 0;
            answer.ScrollBars = ScrollBars.Vertical;
            answer.Margin = new Padding(0, 0, 0, S(8));
            answer.Text = Prompt.Plain(a).Replace("\n", "\r\n");
            grid.Controls.Add(answer, 0, 4);

            var row = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 0, 0, S(4)), WrapContents = false };
            chDays.AutoSize = true;
            chDays.Text = L.T("Può cambiare: vale solo per questi giorni", "It may change: valid only for this many days");
            chDays.Checked = Interp.BrainMayChange(question.Text);
            days.Width = S(70);
            days.Enabled = chDays.Checked;
            chDays.CheckedChanged += delegate { days.Enabled = chDays.Checked; };
            row.Controls.AddRange(new Control[] { chDays, days });
            grid.Controls.Add(row, 0, 5);

            var foot = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 3, RowCount = 1, Margin = new Padding(0) };
            foot.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            foot.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            foot.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            status.Dock = DockStyle.Fill;
            status.TextAlign = ContentAlignment.MiddleLeft;
            save.Text = L.T("Ricorda", "Remember");
            save.Size = new Size(S(100), S(30));
            save.Click += delegate { Save(); };
            var cancel = new Button { Text = L.T("Annulla", "Cancel"), Size = new Size(S(90), S(30)), DialogResult = DialogResult.Cancel };
            foot.Controls.Add(status, 0, 0);
            foot.Controls.Add(save, 1, 0);
            foot.Controls.Add(cancel, 2, 0);
            foot.MinimumSize = new Size(0, S(38));
            grid.Controls.Add(foot, 0, 6);
            Controls.Add(grid);
            AcceptButton = save; CancelButton = cancel;

            question.TextChanged += delegate { Check(); };
            answer.TextChanged += delegate { Check(); };
            Check();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            ActiveControl = question;
            question.SelectAll();
        }

        // Se la domanda ha già una risposta lo si dice prima: salvare la sostituisce
        void Check()
        {
            save.Enabled = SavedQuestion.Length > 0 && SavedAnswer.Length > 0;
            bool there = save.Enabled && lisp.BrainHasAnswer(SavedQuestion);
            status.ForeColor = Color.DarkOrange;
            status.Text = there ? L.T("C'è già una risposta a questa domanda: verrà sostituita.", "This question already has an answer: it will be replaced.") : "";
        }

        void Save()
        {
            string problem = lisp.BrainTeach(SavedQuestion, SavedAnswer, chDays.Checked ? (int)days.Value : 0);
            if (problem == null) { DialogResult = DialogResult.OK; return; }
            status.ForeColor = Color.Firebrick;
            status.Text = problem;
        }
    }
}
