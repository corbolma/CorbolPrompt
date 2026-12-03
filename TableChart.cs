// Grafico a barre della finestra "Tabella": una colonna di valori (somma, media, massimo) o il numero
// di righe, per ogni valore diverso di un'altra colonna. Barre orizzontali dalla più grande, una sola
// tinta, valore scritto in fondo alla barra, dettagli passando il mouse; i gruppi che non ci stanno
// si sommano in «altri». Usa le righe mostrate nella tabella (dopo il filtro).
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace CorbolPrompt
{
    enum ChartOp { Sum, Average, Max, Count }

    class ChartBar
    {
        public string Label;
        public double Value;
        public int Rows;        // quante righe ci sono nel gruppo
        public bool Others;     // «altri»: i gruppi più piccoli messi insieme
    }

    class TableChart : Control
    {
        static readonly Color Bar = Color.FromArgb(37, 99, 235), BarHover = Color.FromArgb(29, 78, 216);
        static readonly Color Ink = Color.FromArgb(31, 41, 55), Muted = Color.FromArgb(107, 114, 128), Grid = Color.FromArgb(229, 231, 235);
        const int RowH = 22, BarH = 14;

        public List<ChartBar> Bars = new List<ChartBar>();
        public string Title = "";
        public ColKind Kind = ColKind.Number;   // per scrivere i valori (dimensioni in KB, MB...)
        int hover = -1;
        readonly ToolTip tip = new ToolTip { InitialDelay = 200, ReshowDelay = 50 };
        readonly List<Rectangle> hits = new List<Rectangle>();

        public TableChart()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9f);
        }

        // ---------- i gruppi (senza disegno: si prova nei test) ----------

        // valueCol < 0 o op Count: il numero di righe. Celle vuote o illeggibili: non contano per i valori;
        // l'etichetta vuota diventa «(vuoto)». Dal più grande; oltre max gruppi il resto va in «altri».
        public static List<ChartBar> Groups(TableData t, IList<int> rows, int valueCol, int labelCol, ChartOp op, int max)
        {
            if (valueCol < 0) op = ChartOp.Count;
            var order = new List<string>();
            var sum = new Dictionary<string, double>();
            var cnt = new Dictionary<string, int>();     // righe del gruppo
            var vals = new Dictionary<string, int>();    // righe con un valore leggibile
            var mx = new Dictionary<string, double>();
            string empty = L.T("(vuoto)", "(empty)");
            foreach (int r in rows)
            {
                string k = labelCol >= 0 ? t.Rows[r][labelCol].Trim() : "";
                if (k.Length == 0) k = empty;
                if (!cnt.ContainsKey(k)) { order.Add(k); cnt[k] = 0; vals[k] = 0; sum[k] = 0; mx[k] = double.MinValue; }
                cnt[k]++;
                if (op == ChartOp.Count) continue;
                var v = t.Value(r, valueCol) as double?;
                if (v == null) continue;
                vals[k]++; sum[k] += v.Value; mx[k] = Math.Max(mx[k], v.Value);
            }
            var bars = new List<ChartBar>();
            foreach (var k in order)
            {
                if (op != ChartOp.Count && vals[k] == 0) continue;
                double v = op == ChartOp.Count ? cnt[k] : op == ChartOp.Sum ? sum[k] : op == ChartOp.Average ? sum[k] / vals[k] : mx[k];
                bars.Add(new ChartBar { Label = k, Value = v, Rows = cnt[k] });
            }
            // dal più grande; a pari valore l'ordine dell'output
            bars = bars.Select((b, i) => new { b, i }).OrderByDescending(x => x.b.Value).ThenBy(x => x.i).Select(x => x.b).ToList();
            if (max > 1 && bars.Count > max)
            {
                var rest = bars.Skip(max - 1).ToList();
                bars = bars.Take(max - 1).ToList();
                // «altri»: somma e conteggio si sommano; media e massimo si rifanno sulle righe
                double v = op == ChartOp.Max ? rest.Max(b => b.Value)
                         : op == ChartOp.Average ? rest.Sum(b => b.Value * b.Rows) / Math.Max(1, rest.Sum(b => b.Rows))
                         : rest.Sum(b => b.Value);
                bars.Add(new ChartBar { Label = L.F("altri {0}", "{0} others", rest.Count), Value = v, Rows = rest.Sum(b => b.Rows), Others = true });
            }
            return bars;
        }

        // Il numero da scrivere: dimensioni in B, KB, MB, GB; percentuali col %; il resto con al più 2 decimali
        public static string Format(double v, ColKind kind)
        {
            var ci = CultureInfo.CurrentCulture;
            if (kind == ColKind.Size)
            {
                string[] u = { "B", "KB", "MB", "GB", "TB" };
                int i = 0;
                double a = Math.Abs(v);
                while (a >= 1024 && i < u.Length - 1) { a /= 1024; v /= 1024; i++; }
                return v.ToString(i == 0 ? "#,0" : "#,0.#", ci) + " " + u[i];
            }
            string s = v.ToString(Math.Abs(v) >= 1000 ? "#,0.##" : "0.##", ci);
            return kind == ColKind.Percent ? s + "%" : s;
        }

        // ---------- disegno ----------

        public int Fits { get { return Math.Max(3, (Height - 40) / RowH); } }   // quanti gruppi ci stanno

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            hits.Clear();
            using (var bold = new Font(Font, FontStyle.Bold))
                TextRenderer.DrawText(g, Title, bold, new Rectangle(8, 6, Width - 16, 20), Ink, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            if (Bars.Count == 0)
            {
                TextRenderer.DrawText(g, L.T("Niente da mostrare: nessun valore numerico nelle righe mostrate.", "Nothing to show: no numeric values in the rows shown."),
                    Font, new Rectangle(8, 34, Width - 16, 40), Muted, TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
                return;
            }
            int top = 34;
            int labelW = Math.Min(Width * 2 / 5, Bars.Max(b => TextRenderer.MeasureText(g, b.Label, Font).Width) + 8);
            int valueW = Bars.Max(b => TextRenderer.MeasureText(g, Format(b.Value, Kind), Font).Width) + 10;
            int x0 = 8 + labelW, plotW = Math.Max(20, Width - x0 - valueW - 10);
            double hi = Math.Max(0, Bars.Max(b => b.Value)), lo = Math.Min(0, Bars.Min(b => b.Value));
            double span = hi - lo;
            if (span <= 0) span = 1;
            int zero = x0 + (int)Math.Round(-lo / span * plotW);
            int bottom = top + Bars.Count * RowH;
            using (var p = new Pen(Grid)) g.DrawLine(p, zero, top - 4, zero, bottom);   // linea dello zero, discreta
            for (int i = 0; i < Bars.Count; i++)
            {
                var b = Bars[i];
                int y = top + i * RowH;
                var lr = new Rectangle(8, y, labelW - 8, RowH);
                TextRenderer.DrawText(g, b.Label, Font, lr, b.Others ? Muted : Ink, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
                int len = (int)Math.Round(Math.Abs(b.Value) / span * plotW);
                int bx = b.Value >= 0 ? zero : zero - len;
                var br = new Rectangle(bx, y + (RowH - BarH) / 2, Math.Max(2, len), BarH);
                using (var brush = new SolidBrush(b.Others ? Color.FromArgb(156, 163, 175) : i == hover ? BarHover : Bar))
                using (var path = RoundedEnd(br, b.Value >= 0))
                    g.FillPath(brush, path);
                int vx = b.Value >= 0 ? br.Right + 6 : br.Left - 6 - TextRenderer.MeasureText(g, Format(b.Value, Kind), Font).Width;
                if (b.Value < 0 && vx < x0) vx = br.Right + 6;
                TextRenderer.DrawText(g, Format(b.Value, Kind), Font, new Point(vx, y + (RowH - Font.Height) / 2), Ink, TextFormatFlags.NoPadding);
                hits.Add(new Rectangle(0, y, Width, RowH));   // tutta la riga: più facile da prendere col mouse
            }
        }

        // barra con gli angoli arrotondati (4 punti) solo dalla parte del valore, dritta sulla linea dello zero
        static GraphicsPath RoundedEnd(Rectangle r, bool right)
        {
            var p = new GraphicsPath();
            int d = Math.Min(8, Math.Min(r.Width, r.Height));
            if (d < 2) { p.AddRectangle(r); return p; }
            if (right)
            {
                p.AddLine(r.Left, r.Top, r.Right - d / 2, r.Top);
                p.AddArc(r.Right - d, r.Top, d, d, 270, 90);
                p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
                p.AddLine(r.Right - d / 2, r.Bottom, r.Left, r.Bottom);
            }
            else
            {
                p.AddLine(r.Right, r.Bottom, r.Left + d / 2, r.Bottom);
                p.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
                p.AddArc(r.Left, r.Top, d, d, 180, 90);
                p.AddLine(r.Left + d / 2, r.Top, r.Right, r.Top);
            }
            p.CloseFigure();
            return p;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int h = hits.FindIndex(r => r.Contains(e.Location));
            if (h == hover) return;
            hover = h;
            Invalidate();
            if (h < 0) { tip.SetToolTip(this, null); return; }
            var b = Bars[h];
            tip.SetToolTip(this, b.Label + "\n" + Format(b.Value, Kind) + "  ·  " + L.F("{0} righe", "{0} rows", b.Rows));
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hover >= 0) { hover = -1; Invalidate(); tip.SetToolTip(this, null); }
        }

        // L'immagine del grafico, per copiarla
        public Bitmap Picture()
        {
            var b = new Bitmap(Math.Max(1, Width), Math.Max(1, Height));
            int h = hover; hover = -1;
            DrawToBitmap(b, new Rectangle(0, 0, b.Width, b.Height));
            hover = h;
            return b;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) tip.Dispose();
            base.Dispose(disposing);
        }
    }
}
