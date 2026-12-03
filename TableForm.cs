// Finestra "Tabella": l'output di un comando riconosciuto da TableParse, in una griglia da ordinare
// (clic sull'intestazione, per tipo: numeri, dimensioni, date), filtrare (parole cercate in tutte le
// colonne), con colonne da nascondere, rinominare e spostare; Copia (per Excel) e Salva come CSV.
// Si apre dal ⊞ che compare passando il mouse su un comando, dal menu del tasto destro sul comando
// o con Ctrl+Maiusc+D (l'ultimo comando della scheda). Non rilancia mai il comando.
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows.Forms;

namespace CorbolPrompt
{
    class TableForm : Form
    {
        TableData data;                       // quella mostrata: l'originale o con righe e colonne scambiate
        readonly TableData original;
        bool flipped;
        readonly string command;
        readonly DataGridView grid = new DataGridView();
        readonly TextBox filter = new TextBox();
        readonly Label lInfo = new Label { AutoSize = false, AutoEllipsis = true, ForeColor = Color.DimGray };
        readonly Label lStatus = new Label { AutoSize = false, AutoEllipsis = true };
        readonly Button bCols = new Button(), bFlip = new Button(), bCopy = new Button(), bSave = new Button(), bClose = new Button();
        readonly ContextMenuStrip headerMenu = new ContextMenuStrip();
        readonly Timer filterTimer = new Timer { Interval = 150 };
        List<int> view = new List<int>();   // righe di data mostrate, nell'ordine mostrato
        int sortCol = -1;                     // colonna di data
        bool sortDesc;
        int menuCol = -1;                     // colonna della griglia sotto il clic destro
        readonly Dictionary<int, object[]> keys = new Dictionary<int, object[]>();   // valori per ordinare, per colonna

        public TableForm(TableData data, string command)
        {
            original = data;
            flipped = data.Rows.Count == 1 && data.Columns.Count >= 3;   // un oggetto solo si legge meglio in verticale
            this.data = flipped ? TableParse.Transpose(data) : data;
            this.command = command ?? "";
            Text = L.T("Tabella", "Table") + (this.command.Length > 0 ? " — " + Short(this.command, 60) : "");
            FormBorderStyle = FormBorderStyle.Sizable;
            MinimizeBox = true; ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleDimensions = new SizeF(96f, 96f); AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Segoe UI", 9f);
            BackColor = Color.White;
            KeyPreview = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            ClientSize = new Size(900, 560);
            MinimumSize = new Size(560, 340);

            var lCmd = new Label
            {
                Text = Short(this.command, 200), AutoSize = false, AutoEllipsis = true, Font = new Font("Consolas", 10.5f, FontStyle.Bold),
                Location = new Point(14, 12), Size = new Size(872, 22), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            lInfo.SetBounds(14, 36, 872, 20); lInfo.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            var lFilter = new Label { Text = L.T("Filtra:", "Filter:"), AutoSize = true, Location = new Point(14, 66) };
            filter.SetBounds(70, 62, 300, 24);
            bCols.Text = L.T("Colonne", "Columns") + " ▾";
            bCols.AutoSize = true; bCols.MinimumSize = new Size(96, 28); bCols.Location = new Point(380, 60);
            bFlip.Text = L.T("Righe ↔ colonne", "Rows ↔ columns");
            bFlip.AutoSize = true; bFlip.MinimumSize = new Size(96, 28); bFlip.Location = new Point(380 + bCols.PreferredSize.Width + 6, 60);
            int sx = bFlip.Left + bFlip.PreferredSize.Width + 10; lStatus.SetBounds(sx, 66, 886 - sx, 20); lStatus.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lStatus.TextAlign = ContentAlignment.TopRight; lStatus.ForeColor = Color.DimGray;

            grid.SetBounds(14, 96, 872, 408); grid.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            grid.VirtualMode = true;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = grid.AllowUserToDeleteRows = grid.AllowUserToResizeRows = false;
            grid.AllowUserToOrderColumns = true;
            grid.RowHeadersVisible = false;
            grid.SelectionMode = DataGridViewSelectionMode.CellSelect;
            grid.ClipboardCopyMode = DataGridViewClipboardCopyMode.EnableWithAutoHeaderText;
            grid.BackgroundColor = Color.White;
            grid.BorderStyle = BorderStyle.FixedSingle;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.ColumnHeadersHeight = 28;
            grid.RowTemplate.Height = 22;
            grid.EnableHeadersVisualStyles = true;
            grid.DefaultCellStyle.Font = new Font("Consolas", 9.5f);
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(246, 248, 250);
            typeof(DataGridView).InvokeMember("DoubleBuffered", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.SetProperty, null, grid, new object[] { true });
            grid.CellValueNeeded += (s, e) =>
            {
                if (e.RowIndex < 0 || e.RowIndex >= view.Count) return;
                int c = (int)grid.Columns[e.ColumnIndex].Tag;
                var row = this.data.Rows[view[e.RowIndex]];
                e.Value = c < row.Length ? row[c] : "";
            };
            grid.ColumnHeaderMouseClick += (s, e) =>
            {
                if (e.Button == MouseButtons.Right) { menuCol = e.ColumnIndex; headerMenu.Show(grid, grid.PointToClient(Cursor.Position)); return; }
                if (e.Button != MouseButtons.Left) return;
                int c = (int)grid.Columns[e.ColumnIndex].Tag;
                SortBy(c, c == sortCol ? !sortDesc : false);
            };

            bCopy.Text = L.T("Copia", "Copy");
            bSave.Text = L.T("Salva come CSV...", "Save as CSV...");
            bClose.Text = L.T("Chiudi", "Close");
            int y = 514, x = 14;
            foreach (var b in new[] { bCopy, bSave })
            {
                b.AutoSize = true; b.MinimumSize = new Size(96, 32); b.Location = new Point(x, y);
                b.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
                Controls.Add(b);
                x += b.PreferredSize.Width + 8;
            }
            bClose.SetBounds(886 - 96, y, 96, 32); bClose.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            var tips = new ToolTip();
            tips.SetToolTip(bCopy, L.T("Copia le righe e le colonne mostrate, da incollare in Excel", "Copy the rows and columns shown, to paste into Excel"));
            tips.SetToolTip(filter, L.T("Mostra solo le righe che contengono tutte le parole scritte, in una colonna qualunque", "Show only the rows that contain all the words typed, in any column"));
            tips.SetToolTip(bCols, L.T("Colonne da mostrare o nascondere", "Columns to show or hide"));
            bCopy.Click += delegate { CopyAll(); };
            bSave.Click += delegate { SaveCsv(); };
            bClose.Click += delegate { Close(); };
            bCols.Click += delegate { ShowColumnsMenu(); };
            bFlip.Click += delegate { Flip(); };
            tips.SetToolTip(bFlip, L.T("Scambia righe e colonne: comodo per gli elenchi con tanti campi e poche righe", "Swap rows and columns: handy for lists with many fields and few rows"));
            filter.TextChanged += delegate { filterTimer.Stop(); filterTimer.Start(); };
            filterTimer.Tick += delegate { filterTimer.Stop(); Refill(); };

            var sortUp = new ToolStripMenuItem(L.T("Ordina crescente", "Sort ascending"));
            sortUp.Click += delegate { if (menuCol >= 0) SortBy((int)grid.Columns[menuCol].Tag, false); };
            var sortDown = new ToolStripMenuItem(L.T("Ordina decrescente", "Sort descending"));
            sortDown.Click += delegate { if (menuCol >= 0) SortBy((int)grid.Columns[menuCol].Tag, true); };
            var noSort = new ToolStripMenuItem(L.T("Ordine dell'output", "Output order"));
            noSort.Click += delegate { SortBy(-1, false); };
            var hide = new ToolStripMenuItem(L.T("Nascondi la colonna", "Hide the column"));
            hide.Click += delegate { if (menuCol >= 0 && grid.Columns.GetColumnCount(DataGridViewElementStates.Visible) > 1) { grid.Columns[menuCol].Visible = false; Refill(); } };
            var rename = new ToolStripMenuItem(L.T("Rinomina la colonna...", "Rename the column..."));
            rename.Click += delegate { if (menuCol >= 0) RenameColumn(grid.Columns[menuCol]); };
            var showAll = new ToolStripMenuItem(L.T("Mostra tutte le colonne", "Show all columns"));
            showAll.Click += delegate { foreach (DataGridViewColumn c in grid.Columns) c.Visible = true; Refill(); };
            headerMenu.Items.AddRange(new ToolStripItem[] { sortUp, sortDown, noSort, new ToolStripSeparator(), rename, hide, showAll });
            headerMenu.Opening += delegate
            {
                showAll.Enabled = grid.Columns.Cast<DataGridViewColumn>().Any(c => !c.Visible);
                noSort.Enabled = sortCol >= 0;
            };

            Controls.AddRange(new Control[] { lCmd, lInfo, lFilter, filter, bCols, bFlip, lStatus, grid, bClose });
            BuildColumns();
            lInfo.Text = Info();
            Refill();
        }

        public bool Flipped { get { return flipped; } }   // per i test

        // Righe e colonne scambiate (o di nuovo come prima): la griglia si rifà da capo
        public void Flip()
        {
            flipped = !flipped;
            view = new List<int>();
            grid.RowCount = 0;
            data = flipped ? TableParse.Transpose(original) : original;
            grid.Columns.Clear();
            keys.Clear();
            sortCol = -1;
            BuildColumns();
            lInfo.Text = Info();
            Refill();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            // Show(owner) non centra la finestra: la mettiamo al centro di quella del terminale
            if (Owner != null && StartPosition == FormStartPosition.CenterParent)
            {
                var o = Owner.Bounds;
                var r = new Rectangle(o.X + (o.Width - Width) / 2, o.Y + (o.Height - Height) / 2, Width, Height);
                var wa = Screen.FromRectangle(o).WorkingArea;
                Location = new Point(Math.Max(wa.X, Math.Min(r.X, wa.Right - Width)), Math.Max(wa.Y, Math.Min(r.Y, wa.Bottom - Height)));
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            grid.ClearSelection();
        }

        static string Short(string s, int n) { s = s.Replace("\n", " "); return s.Length > n ? s.Substring(0, n - 1) + "…" : s; }

        public DataGridView Grid { get { return grid; } }   // per i test
        public TextBox FilterBox { get { return filter; } }

        string Info()
        {
            string what;
            switch (data.Format)
            {
                case "json": what = L.T("JSON", "JSON"); break;
                case "csv": what = L.T("CSV", "CSV"); break;
                case "table": what = L.T("tabella con intestazione", "table with a header"); break;
                case "dir": what = L.T("elenco di dir", "dir listing"); break;
                case "list": what = L.T("elenco «Nome : valore»", "«Name : value» list"); break;
                case "columns": what = L.T("colonne allineate", "aligned columns"); break;
                default: what = null; break;
            }
            string s = what == null
                ? L.T("Nessuna colonna riconosciuta: una riga di testo per riga.", "No columns recognized: one line of text per row.")
                : L.F("Riconosciuto come {0}: {1} colonne.", "Recognized as {0}: {1} columns.", what, data.Columns.Count);
            if (data.Rows.Any(r => r.Any(c => c != null && c.EndsWith("…"))))
                s += " " + L.T("Alcune celle erano già tagliate sullo schermo (…).", "Some cells were already cut off on screen (…).");
            return s;
        }

        void BuildColumns()
        {
            using (var g = grid.CreateGraphics())
            {
                var hf = grid.ColumnHeadersDefaultCellStyle.Font ?? Font;
                for (int c = 0; c < data.Columns.Count; c++)
                {
                    var col = new DataGridViewTextBoxColumn
                    {
                        HeaderText = data.Columns[c], Tag = c, SortMode = DataGridViewColumnSortMode.Programmatic,
                        Name = "c" + c
                    };
                    var k = data.Kinds[c];
                    if (k == ColKind.Number || k == ColKind.Size || k == ColKind.Percent)
                        col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                    // larghezza: l'intestazione e le prime 300 celle, al massimo 420 punti
                    int w = TextRenderer.MeasureText(g, data.Columns[c], hf).Width + 28;
                    foreach (var r in data.Rows.Take(300))
                        if (r[c].Length > 0) w = Math.Max(w, TextRenderer.MeasureText(g, r[c], grid.DefaultCellStyle.Font).Width + 12);
                    col.Width = Math.Min(420, Math.Max(50, w));
                    grid.Columns.Add(col);
                }
            }
        }

        // Il filtro e l'ordine: rifà l'elenco delle righe mostrate
        public void Refill()
        {
            var words = filter.Text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(w => w.ToLowerInvariant()).ToArray();
            var cols = grid.Columns.Cast<DataGridViewColumn>().Where(c => c.Visible).Select(c => (int)c.Tag).ToArray();
            var rows = new List<int>();
            for (int i = 0; i < data.Rows.Count; i++)
            {
                if (words.Length > 0)
                {
                    var r = data.Rows[i];
                    bool all = true;
                    foreach (var w in words)
                    {
                        bool found = false;
                        foreach (int c in cols) if (r[c].IndexOf(w, StringComparison.CurrentCultureIgnoreCase) >= 0) { found = true; break; }
                        if (!found) { all = false; break; }
                    }
                    if (!all) continue;
                }
                rows.Add(i);
            }
            if (sortCol >= 0)
            {
                var k = SortKeys(sortCol);
                var cmp = Comparer<int>.Create((a, b) =>
                {
                    int r = CompareKeys(k[a], k[b], sortDesc);
                    return r != 0 ? r : a.CompareTo(b);   // a pari valore resta l'ordine dell'output
                });
                rows.Sort(cmp);
            }
            view = rows;
            grid.RowCount = 0;
            grid.RowCount = view.Count;
            grid.Invalidate();
            lStatus.Text = view.Count == data.Rows.Count
                ? L.F("{0} righe", "{0} rows", data.Rows.Count)
                : L.F("{0} righe di {1}", "{0} rows of {1}", view.Count, data.Rows.Count);
        }

        object[] SortKeys(int col)
        {
            object[] k;
            if (keys.TryGetValue(col, out k)) return k;
            k = new object[data.Rows.Count];
            for (int i = 0; i < k.Length; i++) k[i] = data.Value(i, col);
            keys[col] = k;
            return k;
        }

        // le celle vuote vanno sempre in fondo; numeri e date prima del testo
        public static int CompareKeys(object a, object b, bool desc)
        {
            if (a == null || b == null) return a == null ? (b == null ? 0 : 1) : -1;
            int r;
            if (a is double && b is double) r = ((double)a).CompareTo((double)b);
            else if (a is DateTime && b is DateTime) r = ((DateTime)a).CompareTo((DateTime)b);
            else if (a is string && b is string) r = string.Compare((string)a, (string)b, StringComparison.CurrentCultureIgnoreCase);
            else return a is string ? 1 : -1;
            return desc ? -r : r;
        }

        public void SortBy(int col, bool desc)
        {
            sortCol = col; sortDesc = desc;
            foreach (DataGridViewColumn c in grid.Columns)
                c.HeaderCell.SortGlyphDirection = (int)c.Tag == col ? (desc ? SortOrder.Descending : SortOrder.Ascending) : SortOrder.None;
            Refill();
        }

        void ShowColumnsMenu()
        {
            var m = new ContextMenuStrip();
            foreach (var c in grid.Columns.Cast<DataGridViewColumn>().OrderBy(c => c.DisplayIndex))
            {
                var col = c;
                var it = new ToolStripMenuItem(col.HeaderText) { Checked = col.Visible, CheckOnClick = true };
                it.CheckedChanged += delegate
                {
                    if (!it.Checked && grid.Columns.GetColumnCount(DataGridViewElementStates.Visible) <= 1) { it.Checked = true; return; }
                    col.Visible = it.Checked;
                    Refill();
                };
                m.Items.Add(it);
            }
            m.Closing += (s, e) => { if (e.CloseReason == ToolStripDropDownCloseReason.ItemClicked) e.Cancel = true; };   // resta aperto per spuntarne altre
            m.Closed += delegate { BeginInvoke((Action)m.Dispose); };
            m.Show(bCols, new Point(0, bCols.Height));
        }

        void RenameColumn(DataGridViewColumn col)
        {
            using (var f = new Form
            {
                Text = L.T("Rinomina la colonna", "Rename the column"), FormBorderStyle = FormBorderStyle.FixedDialog,
                MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false, StartPosition = FormStartPosition.CenterParent,
                AutoScaleDimensions = new SizeF(96f, 96f), AutoScaleMode = AutoScaleMode.Dpi, Font = Font, ClientSize = new Size(340, 96)
            })
            {
                var tb = new TextBox { Text = col.HeaderText };
                tb.SetBounds(12, 14, 316, 24);
                var ok = new Button { Text = "OK", DialogResult = DialogResult.OK };
                ok.SetBounds(150, 54, 86, 30);
                var cancel = new Button { Text = L.T("Annulla", "Cancel"), DialogResult = DialogResult.Cancel };
                cancel.SetBounds(242, 54, 86, 30);
                f.Controls.AddRange(new Control[] { tb, ok, cancel });
                f.AcceptButton = ok; f.CancelButton = cancel;
                if (f.ShowDialog(this) == DialogResult.OK && tb.Text.Trim().Length > 0) col.HeaderText = tb.Text.Trim();
            }
        }

        // ---------- Copia e CSV: le righe mostrate, le colonne visibili nell'ordine a schermo ----------

        DataGridViewColumn[] ShownColumns()
        {
            return grid.Columns.Cast<DataGridViewColumn>().Where(c => c.Visible).OrderBy(c => c.DisplayIndex).ToArray();
        }

        // i numeri del JSON (col punto) diventano numeri di Windows, se no Excel li legge male
        string ExportCell(int row, int col)
        {
            string s = data.Rows[row][col];
            char local = CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator == "," ? ',' : '.';
            if (data.Kinds[col] == ColKind.Number && data.Decimal[col] != local)
            {
                var v = data.Value(row, col);
                if (v is double) return ((double)v).ToString("0.###############", CultureInfo.CurrentCulture);
            }
            return s;
        }

        public string ToTsv()
        {
            var cols = ShownColumns();
            var sb = new StringBuilder();
            sb.Append(string.Join("\t", cols.Select(c => Clean(c.HeaderText)))).Append("\r\n");
            foreach (int r in view) sb.Append(string.Join("\t", cols.Select(c => Clean(ExportCell(r, (int)c.Tag))))).Append("\r\n");
            return sb.ToString();
        }

        static string Clean(string s) { return (s ?? "").Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' '); }

        public string ToCsv(char sep)
        {
            var cols = ShownColumns();
            var sb = new StringBuilder();
            sb.Append(string.Join(sep.ToString(), cols.Select(c => Quote(c.HeaderText, sep)))).Append("\r\n");
            foreach (int r in view) sb.Append(string.Join(sep.ToString(), cols.Select(c => Quote(ExportCell(r, (int)c.Tag), sep)))).Append("\r\n");
            return sb.ToString();
        }

        static string Quote(string s, char sep)
        {
            s = s ?? "";
            if (s.IndexOf(sep) < 0 && s.IndexOf('"') < 0 && s.IndexOf('\n') < 0 && s.IndexOf('\r') < 0 && s.Trim() == s) return s;
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        }

        // il separatore che Excel si aspetta con le impostazioni di Windows (in italiano il punto e virgola)
        public static char ListSeparator()
        {
            string s = CultureInfo.CurrentCulture.TextInfo.ListSeparator;
            return string.IsNullOrEmpty(s) ? ',' : s[0];
        }

        void CopyAll()
        {
            try
            {
                Clipboard.SetText(ToTsv());
                lStatus.Text = L.F("Copiate {0} righe: si incollano in Excel con Ctrl+V", "{0} rows copied: paste them into Excel with Ctrl+V", view.Count);
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        }

        void SaveCsv()
        {
            string name = new string(command.Split(' ')[0].Where(ch => char.IsLetterOrDigit(ch) || ch == '-' || ch == '_').ToArray());
            using (var d = new SaveFileDialog
            {
                Filter = L.T("File CSV (*.csv)|*.csv|Tutti i file (*.*)|*.*", "CSV files (*.csv)|*.csv|All files (*.*)|*.*"),
                FileName = (name.Length > 0 ? name : L.T("tabella", "table")) + ".csv", OverwritePrompt = true
            })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    // con il BOM Excel legge bene le lettere accentate
                    File.WriteAllText(d.FileName, ToCsv(ListSeparator()), new UTF8Encoding(true));
                    lStatus.Text = L.F("Salvate {0} righe in {1}", "{0} rows saved to {1}", view.Count, Path.GetFileName(d.FileName));
                }
                catch (Exception ex) { MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys key)
        {
            if (key == (Keys.Control | Keys.F)) { filter.Focus(); filter.SelectAll(); return true; }
            if (key == Keys.Escape)
            {
                if (filter.Text.Length > 0) { filter.Clear(); Refill(); return true; }
                Close();
                return true;
            }
            return base.ProcessCmdKey(ref msg, key);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { filterTimer.Dispose(); headerMenu.Dispose(); }
            base.Dispose(disposing);
        }
    }
}
