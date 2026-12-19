// La pioggia verde "alla Matrix": colonne di caratteri che scendono sullo schermo del terminale.
// Parte col comando "matrix" scritto al prompt e si ferma con un tasto o un clic (lo gestisce TermView).
// Ogni cella ha una luminosità che cala a ogni passo: la testa di una colonna è quasi bianca, la scia sfuma nel verde
// e poi nel nero. I caratteri si disegnano una volta sola per livello di luminosità e poi si copiano, così l'effetto
// resta leggero anche su schermi grandi; a ogni passo si ridisegnano solo le celle cambiate.
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Forms;

namespace CorbolPrompt
{
    class MatrixRain : IDisposable
    {
        public const int Interval = 50;   // millisecondi tra un passo e l'altro
        const int Levels = 28;            // livelli di luminosità della scia (0 = spento, Levels = testa)

        readonly Control owner;
        readonly Color background;
        readonly Timer timer = new Timer { Interval = Interval };
        readonly Random rnd = new Random();
        readonly Dictionary<int, Bitmap> glyphs = new Dictionary<int, Bitmap>();
        readonly char[] chars;
        Font glyphFont;
        bool ownFont;
        int cw, ch, cols, rows;
        Bitmap canvas;
        char[,] cell;
        int[,] level, drawn;           // luminosità attuale e quella già disegnata sulla tela
        int[] head, period, wait;      // riga della testa (negativa: deve ancora entrare), passi tra uno scatto e l'altro

        public MatrixRain(Control owner, Font font, int cellWidth, int cellHeight, Color background)
        {
            this.owner = owner;
            this.background = background;
            chars = Chars(out glyphFont, font);
            ownFont = glyphFont != font;
            cw = Math.Max(1, cellWidth);
            ch = Math.Max(1, cellHeight);
            timer.Tick += delegate { Step(); };
        }

        // Katakana a mezza larghezza (come nel film), cifre e qualche simbolo. I katakana servono un font giapponese:
        // se non c'è, restano cifre e lettere nel font del terminale.
        static char[] Chars(out Font glyphFont, Font termFont)
        {
            var list = new List<char>();
            glyphFont = termFont;
            string jp = JapaneseFont();
            if (jp != null)
            {
                glyphFont = new Font(jp, termFont.Size);
                for (char c = '\uFF66'; c <= '\uFF9D'; c++) list.Add(c);
            }
            else list.AddRange("ABCDEFGHIJKLMNOPQRSTUVWXYZ");
            list.AddRange("0123456789");
            list.AddRange(":.\"=*+-<>|");
            return list.ToArray();
        }

        static string JapaneseFont()
        {
            try
            {
                using (var fonts = new InstalledFontCollection())
                {
                    var names = new HashSet<string>(fonts.Families.Select(f => f.Name), StringComparer.OrdinalIgnoreCase);
                    foreach (var n in new[] { "MS Gothic", "Yu Gothic", "Meiryo", "MS UI Gothic" }) if (names.Contains(n)) return n;
                }
            }
            catch { }
            return null;
        }

        public bool Running { get { return timer.Enabled; } }

        public void Start()
        {
            Layout();
            timer.Start();
        }

        public void Stop() { timer.Stop(); }

        // Il terminale ha cambiato carattere (zoom): celle nuove, si ricomincia
        public void SetCell(Font font, int cellWidth, int cellHeight)
        {
            if (ownFont) glyphFont.Dispose();
            Font f;
            Chars(out f, font);
            glyphFont = f;
            ownFont = f != font;
            cw = Math.Max(1, cellWidth);
            ch = Math.Max(1, cellHeight);
            ClearGlyphs();
            cols = rows = 0;
            Layout();
        }

        // Prepara le colonne per la grandezza attuale del controllo (anche dopo un ridimensionamento)
        void Layout()
        {
            int w = Math.Max(1, owner.ClientSize.Width), h = Math.Max(1, owner.ClientSize.Height);
            int c = Math.Max(1, (w + cw - 1) / cw), r = Math.Max(1, (h + ch - 1) / ch);
            if (canvas != null && c == cols && r == rows && canvas.Width == w && canvas.Height == h) return;
            if (canvas != null) canvas.Dispose();
            canvas = new Bitmap(w, h);
            using (var g = Graphics.FromImage(canvas)) g.Clear(background);
            cols = c; rows = r;
            cell = new char[cols, rows];
            level = new int[cols, rows];
            drawn = new int[cols, rows];
            head = new int[cols];
            period = new int[cols];
            wait = new int[cols];
            for (int x = 0; x < cols; x++)
            {
                head[x] = -rnd.Next(rows + 1);   // le colonne entrano una dopo l'altra
                period[x] = 1 + rnd.Next(3);
                wait[x] = rnd.Next(period[x]);
            }
        }

        char RandomChar() { return chars[rnd.Next(chars.Length)]; }

        void Step()
        {
            if (owner.IsDisposed) { Stop(); return; }
            Layout();
            // la scia si spegne un po' a ogni passo; qualche carattere della scia cambia
            for (int x = 0; x < cols; x++)
                for (int y = 0; y < rows; y++)
                    if (level[x, y] > 0)
                    {
                        level[x, y]--;
                        if (level[x, y] > 0 && rnd.Next(60) == 0) { cell[x, y] = RandomChar(); drawn[x, y] = -1; }
                    }
            // le teste scendono, ognuna col suo passo
            for (int x = 0; x < cols; x++)
            {
                if (head[x] >= rows + Levels)
                {
                    // finita la colonna (scia compresa): ricomincia dall'alto, prima o poi
                    if (rnd.Next(25) != 0) continue;
                    head[x] = -rnd.Next(rows / 2 + 1);
                    period[x] = 1 + rnd.Next(3);
                }
                if (++wait[x] >= period[x])
                {
                    wait[x] = 0;
                    head[x]++;
                    if (head[x] >= 0 && head[x] < rows) cell[x, head[x]] = RandomChar();
                }
                if (head[x] >= 0 && head[x] < rows) level[x, head[x]] = Levels;
            }
            // sulla tela si ridisegnano solo le celle cambiate
            using (var g = Graphics.FromImage(canvas))
            using (var bg = new SolidBrush(background))
            {
                for (int x = 0; x < cols; x++)
                    for (int y = 0; y < rows; y++)
                    {
                        int l = level[x, y];
                        if (l == drawn[x, y]) continue;
                        drawn[x, y] = l;
                        if (l == 0) g.FillRectangle(bg, x * cw, y * ch, cw, ch);
                        else g.DrawImageUnscaled(Glyph(cell[x, y], l), x * cw, y * ch);
                    }
            }
            owner.Invalidate();
        }

        public void Paint(Graphics g)
        {
            if (canvas != null) g.DrawImageUnscaled(canvas, 0, 0);
        }

        // Colore di un livello: la testa quasi bianca, poi un verde vivo che sfuma verso lo sfondo
        Color ColorOf(int l)
        {
            if (l >= Levels) return Color.FromArgb(215, 255, 215);
            double f = (double)l / (Levels - 1);
            double green = Math.Pow(f, 1.1);
            return Color.FromArgb(Mix(background.R, 30, green * green), Mix(background.G, 255, green), Mix(background.B, 70, green * green));
        }

        static int Mix(int from, int to, double f) { return Math.Max(0, Math.Min(255, (int)Math.Round(from + (to - from) * f))); }

        // Un carattere con la sua luminosità, disegnato una volta sola; i katakana a specchio come nel film
        Bitmap Glyph(char c, int l)
        {
            int key = (c << 5) | l;
            Bitmap b;
            if (glyphs.TryGetValue(key, out b)) return b;
            b = new Bitmap(cw, ch);
            using (var g = Graphics.FromImage(b))
            {
                g.Clear(background);
                TextRenderer.DrawText(g, c.ToString(), glyphFont, new Rectangle(0, 0, cw, ch), ColorOf(l), background,
                    TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
            if (c >= '\uFF66' && c <= '\uFF9D') b.RotateFlip(RotateFlipType.RotateNoneFlipX);
            glyphs[key] = b;
            return b;
        }

        void ClearGlyphs()
        {
            foreach (var b in glyphs.Values) b.Dispose();
            glyphs.Clear();
        }

        public void Dispose()
        {
            timer.Dispose();
            ClearGlyphs();
            if (canvas != null) canvas.Dispose();
            if (ownFont) glyphFont.Dispose();
        }
    }
}
