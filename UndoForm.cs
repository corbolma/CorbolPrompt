// Finestra "Cosa ha cambiato il comando": l'elenco dei file cambiati da un comando, con ↶ Annulla
// (dei file spuntati), ↷ Rifai (di quello che si è annullato), Differenze e Apri la cartella.
// Si apre con un clic sull'etichetta «± N file» del terminale, dal menu del tasto destro sul
// comando o con Ctrl+Maiusc+Z (l'ultimo comando della scheda).
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace CorbolPrompt
{
    class UndoForm : Form
    {
        readonly UndoStore store;
        readonly CmdMark mark;
        readonly Func<bool> busy;   // la scheda sta eseguendo un comando: meglio non toccare i file
        readonly ListView lv = new ListView
        {
            View = View.Details, CheckBoxes = true, FullRowSelect = true, HideSelection = false, MultiSelect = false,
            HeaderStyle = ColumnHeaderStyle.Nonclickable
        };
        readonly Label lInfo = new Label { AutoSize = false, AutoEllipsis = true };
        readonly Label lWarn = new Label { AutoSize = false, ForeColor = Color.FromArgb(170, 90, 0) };
        readonly Label lStatus = new Label { AutoSize = false, AutoEllipsis = true };
        readonly Button bUndo = new Button(), bRedo = new Button(), bDiff = new Button(), bOpen = new Button(), bClose = new Button();
        bool filling;
        readonly HashSet<FileChange> undoneItems = new HashSet<FileChange>();   // righe grigie: cambiamenti annullati, da rifare

        public event Action Changed;   // dopo un Annulla o un Rifai: il terminale ridisegna l'etichetta

        public UndoForm(UndoStore store, CmdMark mark, string command, Func<bool> busy)
        {
            this.store = store;
            this.mark = mark;
            this.busy = busy;
            Text = L.T("Cosa ha cambiato il comando", "What the command changed");
            FormBorderStyle = FormBorderStyle.Sizable;
            MinimizeBox = false; ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleDimensions = new SizeF(96f, 96f); AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Segoe UI", 9f);
            BackColor = Color.White;
            KeyPreview = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            ClientSize = new Size(760, 480);
            MinimumSize = new Size(560, 360);

            var lCmd = new Label
            {
                Text = command.Length > 200 ? command.Substring(0, 199) + "…" : command,
                AutoSize = false, AutoEllipsis = true, Font = new Font("Consolas", 10.5f, FontStyle.Bold),
                Location = new Point(14, 12), Size = new Size(732, 22), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            lInfo.SetBounds(14, 36, 732, 20); lInfo.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lInfo.ForeColor = Color.DimGray;
            lWarn.SetBounds(14, 56, 732, 20); lWarn.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lv.SetBounds(14, 80, 732, 318); lv.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            lv.Columns.Add("", 34);
            lv.Columns.Add(L.T("File", "File"), 440);
            lv.Columns.Add(L.T("Nota", "Note"), 240);
            lStatus.SetBounds(14, 404, 732, 20); lStatus.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

            bUndo.Text = "↶ " + L.T("Annulla", "Undo");
            bUndo.Font = new Font(Font, FontStyle.Bold);
            bRedo.Text = "↷ " + L.T("Rifai", "Redo");
            bDiff.Text = L.T("Differenze", "Differences");
            bOpen.Text = L.T("Mostra in Esplora file", "Show in File Explorer");
            bClose.Text = L.T("Chiudi", "Close");
            int y = 432, x = 14;
            foreach (var b in new[] { bUndo, bRedo, bDiff, bOpen })
            {
                b.AutoSize = true; b.MinimumSize = new Size(96, 32); b.Location = new Point(x, y);
                b.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
                Controls.Add(b);
                x += b.PreferredSize.Width + 8;
            }
            bClose.SetBounds(746 - 96, y, 96, 32); bClose.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            CancelButton = bClose;
            bClose.Click += delegate { Close(); };
            bUndo.Click += delegate { DoUndo(); };
            bRedo.Click += delegate { DoRedo(); };
            bDiff.Click += delegate { ShowDiff(); };
            bOpen.Click += delegate { OpenInExplorer(); };
            lv.ItemCheck += (s, e) =>
            {
                // i file che non si possono annullare non si spuntano
                if (filling) return;
                var f = lv.Items[e.Index].Tag as FileChange;
                if (f != null && (!f.Undoable || undoneItems.Contains(f))) e.NewValue = CheckState.Unchecked;
            };
            lv.ItemChecked += delegate { if (!filling) UpdateButtons(); };
            lv.SelectedIndexChanged += delegate { UpdateButtons(); };
            lv.DoubleClick += delegate { if (bDiff.Enabled) ShowDiff(); };
            Controls.AddRange(new Control[] { lCmd, lInfo, lWarn, lv, lStatus, bClose });
            Fill();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.A && e.Control) { filling = true; foreach (ListViewItem it in lv.Items) it.Checked = ((FileChange)it.Tag).Undoable; filling = false; UpdateButtons(); e.Handled = true; }
        }

        static string Symbol(FileChange f)
        {
            return f.Kind == ChangeKind.Created ? "+" : f.Kind == ChangeKind.Modified ? "~" : f.Kind == ChangeKind.Deleted ? "−" : "→";
        }

        static Color KindColor(FileChange f)
        {
            if (!f.Undoable) return Color.Gray;
            return f.Kind == ChangeKind.Created ? Color.FromArgb(16, 124, 16) : f.Kind == ChangeKind.Deleted ? Color.FromArgb(196, 43, 28) : Color.FromArgb(150, 100, 0);
        }

        static string KindText(FileChange f)
        {
            if (f.Excluded) return L.T("cambiata", "changed");
            switch (f.Kind)
            {
                case ChangeKind.Created: return f.IsDir ? L.T("cartella creata", "folder created") : L.T("creato", "created");
                case ChangeKind.Deleted: return f.IsDir ? L.T("cartella eliminata", "folder deleted") : L.T("eliminato", "deleted");
                case ChangeKind.Renamed: return L.T("rinominato o spostato", "renamed or moved");
                default: return L.T("modificato", "modified");
            }
        }

        static string SizeText(long n)
        {
            if (n < 0) return "";
            if (n < 1024) return n + " B";
            if (n < 1024 * 1024) return (n / 1024.0).ToString("0.#") + " KB";
            return (n / 1048576.0).ToString("0.#") + " MB";
        }

        void Fill()
        {
            var c = mark.Changes;
            filling = true;
            lv.BeginUpdate();
            lv.Items.Clear();
            string root = c != null ? c.Root : mark.Undone != null ? mark.Undone.Root : "";
            if (c != null && !c.TooMany)
                foreach (var f in c.Files)
                {
                    string name = (f.OldPath != null ? FileChange.Rel(c.Root, f.OldPath) + "  →  " : "") + FileChange.Rel(c.Root, f.Path) + (f.IsDir && !f.Excluded ? "\\" : "");
                    string note = KindText(f);
                    if (!f.Undoable) note += " · " + f.Why;
                    else if (!f.IsDir && f.Kind != ChangeKind.Renamed)
                    {
                        long a = f.SizeBefore, b = f.SizeAfter;
                        if (f.Kind == ChangeKind.Modified) note += " · " + SizeText(a) + " → " + SizeText(b);
                        else note += " · " + SizeText(f.Kind == ChangeKind.Created ? b : a);
                    }
                    var it = new ListViewItem(new[] { Symbol(f), name, note }) { Tag = f, ForeColor = KindColor(f), Checked = f.Undoable };
                    if (f.IsDir && !f.Excluded) it.Font = new Font(lv.Font, FontStyle.Italic);
                    lv.Items.Add(it);
                }
            undoneItems.Clear();
            if (mark.Undone != null)
                foreach (var f in mark.Undone.Files)
                {
                    var it = new ListViewItem(new[] { "↶", FileChange.Rel(root, f.Path) + (f.IsDir ? "\\" : ""), L.T("annullato (↷ Rifai lo rimette)", "undone (↷ Redo puts it back)") })
                        { Tag = f, ForeColor = Color.Gray, Checked = false };
                    undoneItems.Add(f);
                    lv.Items.Add(it);
                }
            lv.EndUpdate();
            filling = false;

            int n = c != null ? c.FileCount : 0;
            lInfo.Text = root + (c != null ? "   ·   " + (n == 1 ? L.T("1 file cambiato", "1 file changed") : L.F("{0} file cambiati", "{0} files changed", n)) : "");
            if (c != null && c.TooMany)
                lWarn.Text = L.F("Il comando ha cambiato troppi file ({0}): non si può annullare.", "The command changed too many files ({0}): it cannot be undone.", c.Total);
            else if (c != null && c.Partial)
                lWarn.Text = L.T("Quando il comando è partito la copia della cartella non era completa: qualche cambiamento potrebbe mancare.",
                                 "When the command started the folder copy was not complete: some changes may be missing.");
            else if (c == null && mark.Undone != null)
                lWarn.Text = L.T("Tutti i cambiamenti del comando sono stati annullati.", "All the command's changes have been undone.");
            else lWarn.Text = "";
            lWarn.Visible = lWarn.Text.Length > 0;
            if (lv.Items.Count > 0) lv.Items[0].Selected = true;
            UpdateButtons();
        }

        List<FileChange> Checked()
        {
            return lv.Items.Cast<ListViewItem>().Where(i => i.Checked).Select(i => (FileChange)i.Tag).Where(f => f.Undoable && !undoneItems.Contains(f)).ToList();
        }

        FileChange Selected()
        {
            return lv.SelectedItems.Count > 0 ? lv.SelectedItems[0].Tag as FileChange : null;
        }

        void UpdateButtons()
        {
            int k = Checked().Count;
            var c = mark.Changes;
            bUndo.Visible = c != null && !c.TooMany && c.Files.Any(z => z.Undoable);
            bUndo.Enabled = k > 0;
            bUndo.Text = "↶ " + (c != null && k > 0 && k < c.Files.Count(z => z.Undoable) ? L.F("Annulla {0}", "Undo {0}", k) : L.T("Annulla", "Undo"));
            bRedo.Visible = mark.Undone != null && mark.Undone.Files.Count > 0;
            var f = Selected();
            bDiff.Enabled = f != null && !undoneItems.Contains(f) && CanDiff(f);
            bOpen.Enabled = f != null || Directory.Exists(Root);
            int x = lStatus.Left;
            foreach (var b in new[] { bUndo, bRedo, bDiff, bOpen })
                if (b.Visible) { b.Left = x; x += b.Width + 8; }
        }

        string Root { get { return mark.Changes != null ? mark.Changes.Root : mark.Undone != null ? mark.Undone.Root : ""; } }

        bool CanDiff(FileChange f)
        {
            if (f.IsDir || f.Kind == ChangeKind.Renamed) return false;
            if (f.Kind == ChangeKind.Created) return File.Exists(f.Path);
            return f.Before != null;
        }

        bool Busy()
        {
            if (busy == null || !busy()) return false;
            MessageBox.Show(this, L.T("Nella scheda c'è un comando in corso: aspetta che finisca, altrimenti i suoi cambiamenti e quelli dell'annullamento si mescolano.",
                                      "A command is running in the tab: wait for it to finish, otherwise its changes and the undo's get mixed up."),
                            Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return true;
        }

        // Chiede se andare avanti lo stesso quando dei file sono stati ricambiati dopo il comando
        bool ConfirmConflicts(UndoStore.UndoResult r)
        {
            var sb = new StringBuilder();
            sb.Append(L.T("Questi file sono stati cambiati di nuovo dopo il comando:", "These files were changed again after the command:")).Append("\n\n");
            foreach (var f in r.Conflicts.Take(10)) sb.Append("• ").Append(FileChange.Rel(mark.Changes != null ? mark.Changes.Root : null, f.Path)).Append("\n");
            if (r.Conflicts.Count > 10) sb.Append(L.F("…e altri {0}", "…and {0} more", r.Conflicts.Count - 10)).Append("\n");
            sb.Append("\n").Append(L.T("Annullare lo stesso? Le versioni di adesso vengono salvate: con ↷ Rifai tornano.",
                                       "Undo anyway? The current versions are saved: ↷ Redo brings them back."));
            return MessageBox.Show(this, sb.ToString(), Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        }

        static CommandChanges Merge(string root, IEnumerable<FileChange> files)
        {
            var c = new CommandChanges { Root = root };
            c.Files.AddRange(files);
            c.Files.Sort((a, b) => string.Compare(a.Path, b.Path, StringComparison.OrdinalIgnoreCase));
            return c.Files.Count > 0 ? c : null;
        }

        // Applica r: quello che è riuscito passa da "from" a "to"
        UndoStore.UndoResult Apply(CommandChanges from, List<FileChange> which, out bool cancelled)
        {
            cancelled = false;
            Cursor = Cursors.WaitCursor;
            try
            {
                var r = store.Undo(from, which, false);
                if (r.Conflicts.Count > 0)
                {
                    Cursor = Cursors.Default;
                    if (!ConfirmConflicts(r)) { cancelled = true; return r; }
                    Cursor = Cursors.WaitCursor;
                    r = store.Undo(from, which, true);
                }
                return r;
            }
            finally { Cursor = Cursors.Default; }
        }

        void ShowErrors(UndoStore.UndoResult r)
        {
            if (r.Errors.Count == 0) return;
            MessageBox.Show(this, L.T("Qualcosa non è andato:", "Some things did not work:") + "\n\n" + string.Join("\n", r.Errors.Take(12)) +
                            (r.Errors.Count > 12 ? "\n" + L.F("…e altri {0}", "…and {0} more", r.Errors.Count - 12) : ""),
                            Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        void DoUndo()
        {
            var c = mark.Changes;
            var which = Checked();
            if (c == null || which.Count == 0 || Busy()) return;
            bool cancelled;
            var r = Apply(c, which, out cancelled);
            if (cancelled || !r.Done) return;
            var done = which.Except(r.Failed).ToList();
            // restano i cambiamenti non annullati; quelli annullati diventano da rifare
            mark.Changes = Merge(c.Root, c.Files.Except(done));
            if (mark.Changes != null) { mark.Changes.Partial = c.Partial; }
            var redo = new List<FileChange>();
            if (mark.Undone != null) redo.AddRange(mark.Undone.Files);
            redo.AddRange(r.Reverse.Files);
            mark.Undone = Merge(c.Root, redo);
            ShowErrors(r);
            lStatus.Text = done.Count == 1 ? L.T("Annullato 1 cambiamento.", "Undid 1 change.") : L.F("Annullati {0} cambiamenti.", "Undid {0} changes.", done.Count);
            Fill();
            if (Changed != null) Changed();
        }

        void DoRedo()
        {
            var u = mark.Undone;
            if (u == null || Busy()) return;
            bool cancelled;
            var r = Apply(u, null, out cancelled);
            if (cancelled || !r.Done) return;
            var done = u.Files.Where(f => f.Undoable).Except(r.Failed).ToList();
            var now = new List<FileChange>();
            if (mark.Changes != null) now.AddRange(mark.Changes.Files);
            now.AddRange(r.Reverse.Files);
            mark.Changes = Merge(u.Root, now);
            mark.Undone = Merge(u.Root, u.Files.Except(done));
            ShowErrors(r);
            lStatus.Text = L.T("Rifatto: i file sono di nuovo come li aveva lasciati il comando.", "Redone: the files are again as the command left them.");
            Fill();
            if (Changed != null) Changed();
        }

        void OpenInExplorer()
        {
            var f = Selected();
            var c = mark.Changes;
            try
            {
                if (f != null && (File.Exists(f.Path) || Directory.Exists(f.Path))) Process.Start("explorer.exe", "/select,\"" + f.Path + "\"");
                else
                {
                    string d = f != null ? Path.GetDirectoryName(f.Path) : Root;
                    while (d != null && !Directory.Exists(d)) d = Path.GetDirectoryName(d);
                    if (d != null) Process.Start("explorer.exe", "\"" + d + "\"");
                }
            }
            catch { }
        }

        void ShowDiff()
        {
            var f = Selected();
            if (f == null || !CanDiff(f)) return;
            byte[] before = f.Kind == ChangeKind.Created ? new byte[0] : store.Read(f.Before);
            byte[] after = File.Exists(f.Path) ? SafeRead(f.Path) : new byte[0];
            if (before == null) { MessageBox.Show(this, L.T("La copia di prima non c'è più nel deposito.", "The old copy is no longer in the store."), Text); return; }
            if (after == null) { MessageBox.Show(this, L.T("Non riesco a leggere il file di adesso.", "Cannot read the current file."), Text); return; }
            using (var d = new DiffForm(FileChange.Rel(mark.Changes != null ? mark.Changes.Root : null, f.Path), before, after)) d.ShowDialog(this);
        }

        static byte[] SafeRead(string path)
        {
            try
            {
                using (var s = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    if (s.Length > DiffForm.MaxBytes) return new byte[DiffForm.MaxBytes + 1];   // basta a dire "troppo grande"
                    var b = new byte[s.Length];
                    int n = 0;
                    while (n < b.Length) { int k = s.Read(b, n, b.Length - n); if (k <= 0) break; n += k; }
                    return b;
                }
            }
            catch { return null; }
        }
    }

    // Differenze tra due versioni di un file di testo: righe tolte in rosso, aggiunte in verde,
    // le parti uguali lunghe ridotte a una riga
    class DiffForm : Form
    {
        public const int MaxBytes = 2 << 20, MaxCells = 6000000;

        public DiffForm(string name, byte[] before, byte[] after)
        {
            Text = L.F("Differenze: {0}", "Differences: {0}", name);
            FormBorderStyle = FormBorderStyle.Sizable;
            MinimizeBox = false; ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleDimensions = new SizeF(96f, 96f); AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Segoe UI", 9f);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            ClientSize = new Size(860, 560);
            KeyPreview = true;
            var box = new RichTextBox
            {
                Dock = DockStyle.Fill, ReadOnly = true, WordWrap = false, BorderStyle = BorderStyle.None,
                Font = new Font("Consolas", 10f), BackColor = Color.White, DetectUrls = false
            };
            var legend = new Label
            {
                Dock = DockStyle.Top, Height = 26, Padding = new Padding(8, 5, 0, 0), ForeColor = Color.DimGray,
                Text = L.T("−  com'era prima del comando      +  com'è adesso", "−  as it was before the command      +  as it is now")
            };
            Controls.Add(box);
            Controls.Add(legend);
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
            string why = null;
            if (before.Length > MaxBytes || after.Length > MaxBytes) why = L.T("Il file è troppo grande per mostrare le differenze.", "The file is too large to show the differences.");
            else if (Binary(before) || Binary(after)) why = L.T("Non è un file di testo: le differenze non si possono mostrare.", "Not a text file: the differences cannot be shown.");
            List<KeyValuePair<char, string>> d = null;
            if (why == null)
            {
                var a = Lines(before);
                var b = Lines(after);
                if ((long)(a.Length + 1) * (b.Length + 1) > MaxCells) why = L.T("Il file ha troppe righe per mostrare le differenze.", "The file has too many lines to show the differences.");
                else d = Diff(a, b);
            }
            Box = box;
            // i colori si danno quando il controllo ha la sua finestra, se no si perdono
            Load += delegate { if (d != null) Fill(box, d); else box.Text = why; };
        }

        public RichTextBox Box { get; private set; }

        static bool Binary(byte[] b)
        {
            int n = Math.Min(b.Length, 8000);
            for (int i = 0; i < n; i++) if (b[i] == 0) return true;
            return false;
        }

        public static string[] Lines(byte[] b)
        {
            string s;
            using (var r = new StreamReader(new MemoryStream(b), new UTF8Encoding(false), true)) s = r.ReadToEnd();
            if (s.Length == 0) return new string[0];
            var lines = s.Replace("\r\n", "\n").Split('\n');
            return s.EndsWith("\n") ? lines.Take(lines.Length - 1).ToArray() : lines;
        }

        // Diff per righe (sottosequenza comune più lunga): ' ' uguale, '-' tolta, '+' aggiunta
        public static List<KeyValuePair<char, string>> Diff(string[] a, string[] b)
        {
            int n = a.Length, m = b.Length;
            var lcs = new int[n + 1, m + 1];
            for (int i = n - 1; i >= 0; i--)
                for (int j = m - 1; j >= 0; j--)
                    lcs[i, j] = a[i] == b[j] ? lcs[i + 1, j + 1] + 1 : Math.Max(lcs[i + 1, j], lcs[i, j + 1]);
            var res = new List<KeyValuePair<char, string>>();
            int x = 0, y = 0;
            while (x < n && y < m)
            {
                if (a[x] == b[y]) { res.Add(new KeyValuePair<char, string>(' ', a[x])); x++; y++; }
                else if (lcs[x + 1, y] >= lcs[x, y + 1]) res.Add(new KeyValuePair<char, string>('-', a[x++]));
                else res.Add(new KeyValuePair<char, string>('+', b[y++]));
            }
            while (x < n) res.Add(new KeyValuePair<char, string>('-', a[x++]));
            while (y < m) res.Add(new KeyValuePair<char, string>('+', b[y++]));
            return res;
        }

        static void Fill(RichTextBox box, List<KeyValuePair<char, string>> d)
        {
            const int ctx = 3;
            var show = new bool[d.Count];
            for (int i = 0; i < d.Count; i++)
                if (d[i].Key != ' ')
                    for (int k = Math.Max(0, i - ctx); k <= Math.Min(d.Count - 1, i + ctx); k++) show[k] = true;
            if (!d.Any(p => p.Key != ' ')) { box.Text = L.T("Il contenuto è identico (è cambiata solo la data).", "The content is identical (only the date changed)."); return; }
            Color red = Color.FromArgb(255, 235, 233), green = Color.FromArgb(230, 255, 236), gray = Color.FromArgb(240, 240, 240);
            box.SuspendLayout();
            int i2 = 0;
            while (i2 < d.Count)
            {
                if (!show[i2])
                {
                    int j = i2;
                    while (j < d.Count && !show[j]) j++;
                    Append(box, "   ⋯ " + L.F("{0} righe uguali", "{0} unchanged lines", j - i2), gray, Color.Gray);
                    i2 = j;
                    continue;
                }
                var p = d[i2++];
                Append(box, (p.Key == '-' ? "− " : p.Key == '+' ? "+ " : "  ") + p.Value,
                       p.Key == '-' ? red : p.Key == '+' ? green : Color.White,
                       p.Key == '-' ? Color.FromArgb(150, 20, 20) : p.Key == '+' ? Color.FromArgb(10, 110, 30) : Color.FromArgb(60, 60, 60));
            }
            box.ResumeLayout();
            box.SelectionStart = 0;
        }

        static void Append(RichTextBox box, string line, Color back, Color fore)
        {
            box.SelectionStart = box.TextLength;
            box.SelectionBackColor = back;
            box.SelectionColor = fore;
            box.AppendText(line + "\n");
        }
    }
}
