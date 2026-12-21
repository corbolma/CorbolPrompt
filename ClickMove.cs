// Clic nel testo che si sta scrivendo: il cursore va in quel punto.
// Il cursore è della shell, non del terminale: qui si calcola quante frecce mandarle. Non una di più: oltre la fine del testo
// la freccia destra accetta il suggerimento in grigio di PowerShell, e in cmd ricopia il comando precedente.
// Compatibile con il compilatore csc di .NET Framework 4.x (C# 5).
using System;
using System.Collections.Generic;
using System.Text;

namespace CorbolPrompt
{
    // Le sessioni scritte dall'app (Lisp, WebLince) sanno da sole dove sta ogni carattere
    interface ICursorTo
    {
        void CursorTo(long line, int col);   // riga assoluta, colonna
    }

    static class ClickMove
    {
        struct Slot { public int Row, Col; }

        // Le frecce per portare il cursore nella cella cliccata (riga assoluta), o "" se lì non si sta scrivendo.
        // Va chiamato con il lock del terminale.
        public static string Keys(Terminal t, long line, int col, string shell)
        {
            if (t.AltActive) return "";
            int row = (int)(line - t.Dropped), cur = t.ScreenTop + t.CurY;
            if (row < 0 || row >= t.DocLines) return "";
            string box = ClaudeBox(t, row, col, cur);
            if (box != null) return box;

            bool ps = shell == "pwsh" || shell == "powershell";
            int first, startCol;
            var m = t.Marks.Count > 0 ? t.Marks[t.Marks.Count - 1] : null;
            if (m != null)
            {
                if (m.Done || m.InputLine < 0) return "";
                first = (int)(m.InputLine - t.Dropped);
                startCol = m.InputCol;
            }
            else if (shell == "gitbash" || shell == "wsl")
            {
                // bash non segna il prompt: la riga del cursore, dopo il primo "$ ", "# " o "% "
                first = cur;
                while (first > 0 && Continues(t, first - 1)) first--;
                startCol = PromptEnd(t.DocLine(first));
                if (startCol < 0) return "";
            }
            else return "";
            if (first < 0 || cur < first || (cur == first && t.CurX < startCol)) return "";

            // un posto per ogni carattere scritto, a capo compresi
            var slots = new List<Slot>();
            int r = first, c0 = startCol;
            while (true)
            {
                var ln = t.DocLine(r);
                bool more = ps && r + 1 < t.DocLines && StartsWith(t.DocLine(r + 1), ">>"), wraps = !more && Continues(t, r);
                int end = wraps ? Math.Min(t.Cols, ln.C.Length) : Math.Max(TextEnd(ln, t.Cols, false), r == cur ? t.CurX : 0);
                for (int x = c0; x < end; x++) if ((ln.C[x].Attr & Terminal.WideTail) == 0) slots.Add(new Slot { Row = r, Col = x });
                if (more) { slots.Add(new Slot { Row = r, Col = Math.Max(end, c0) }); c0 = 3; }
                else if (wraps) c0 = 0;
                else break;
                r++;
            }
            // il cursore è più in basso: sta girando un programma, non si sta scrivendo un comando
            if (cur > r || row < first || row > r) return "";

            int at = IndexOf(slots, cur, t.CurX);
            // via il suggerimento in fondo, ma non prima del cursore; uno spazio scritto prima del suggerimento resta
            int count = slots.Count;
            for (int i = slots.Count - 1; i >= at; i--)
            {
                var c = t.DocLine(slots[i].Row).C[Math.Min(slots[i].Col, t.Cols - 1)];
                if (Ghost(c)) count = i; else if (!Blank(c)) break;
            }
            return Arrows(t, Math.Min(IndexOf(slots, row, HeadOf(t.DocLine(row), col)), count) - at, 'C', 'D');
        }

        // Il riquadro di Claude Code (e la sua riga "❯"): tra due righe orizzontali. Su e giù si muovono tra le righe visibili,
        // ma solo dentro il riquadro: sopra la prima richiamerebbero i messaggi precedenti. null = il cursore non è in un riquadro.
        static string ClaudeBox(Terminal t, int row, int col, int cur)
        {
            int a = cur, b = cur;
            while (a >= 0 && cur - a < 60 && !Rule(t.DocLine(a))) a--;
            if (a < 0 || !Rule(t.DocLine(a)) || a == cur) return null;
            while (b < t.DocLines && !Rule(t.DocLine(b))) b++;
            if (b >= t.DocLines) return null;
            char sign = t.DocLine(a + 1).C[0].Ch;
            if ((sign != '❯' && sign != '>' && sign != '!') || t.CurX < 2) return null;
            if (row <= a || row >= b) return "";
            var ln = t.DocLine(row);
            int end = Math.Max(2, TextEnd(ln, t.Cols, true)), from = t.CurX;
            if (row == cur) end = Math.Max(end, from);
            else from = Math.Min(from, end);   // una riga più corta: il cursore si ferma alla fine
            int to = Math.Max(2, Math.Min(HeadOf(ln, col), end)), n = 0;
            for (int x = Math.Min(from, to); x < Math.Max(from, to); x++) if ((ln.C[x].Attr & Terminal.WideTail) == 0) n++;
            return Arrows(t, row - cur, 'B', 'A') + Arrows(t, to < from ? -n : n, 'C', 'D');
        }

        static bool Rule(Line ln)
        {
            for (int x = 0; x < 10; x++) if (x >= ln.C.Length || ln.C[x].Ch != '─') return false;
            return true;
        }

        // Il testo continua davvero nella riga sotto. ConPTY segna "a capo" anche righe solo ripulite fino in fondo: quelle finiscono con spazi.
        static bool Continues(Terminal t, int r)
        {
            var ln = t.DocLine(r);
            int n = Math.Min(t.Cols, ln.C.Length);
            return ln.Wrapped && r + 1 < t.DocLines && n >= 2 && !(Blank(ln.C[n - 1]) && Blank(ln.C[n - 2]));
        }

        static int PromptEnd(Line ln)
        {
            for (int x = 0; x + 1 < ln.C.Length; x++) if ("$#%".IndexOf(ln.C[x].Ch) >= 0 && ln.C[x + 1].Ch == ' ') return x + 2;
            return -1;
        }

        static bool StartsWith(Line ln, string s)
        {
            for (int i = 0; i < s.Length; i++) if (i >= ln.C.Length || ln.C[i].Ch != s[i]) return false;
            return true;
        }

        static bool Blank(Cell c) { return c.Ext == null && (c.Ch == ' ' || c.Ch == '\0') && (c.Attr & Terminal.WideTail) == 0; }

        // Suggerimento non ancora scritto: PowerShell lo fa sbiadito (o, nelle versioni vecchie, col grigio 238), Claude Code sbiadito
        static bool Ghost(Cell c) { return (c.Attr & Terminal.Faint) != 0 || c.Fg == 238; }

        static int TextEnd(Line ln, int cols, bool ghost)
        {
            int e = Math.Min(cols, ln.C.Length);
            while (e > 0 && (Blank(ln.C[e - 1]) || (ghost && Ghost(ln.C[e - 1])))) e--;
            return e;
        }

        // Clic sulla seconda metà di un carattere largo: vale la prima
        static int HeadOf(Line ln, int col)
        {
            return col > 0 && col < ln.C.Length && (ln.C[col].Attr & Terminal.WideTail) != 0 ? col - 1 : col;
        }

        static int IndexOf(List<Slot> slots, int row, int col)
        {
            int n = 0;
            while (n < slots.Count && (slots[n].Row < row || (slots[n].Row == row && slots[n].Col < col))) n++;
            return n;
        }

        static string Arrows(Terminal t, int n, char plus, char minus)
        {
            string k = (t.AppCursor ? "\x1bO" : "\x1b[") + (n < 0 ? minus : plus);
            var sb = new StringBuilder();
            for (int i = Math.Abs(n); i > 0; i--) sb.Append(k);
            return sb.ToString();
        }

        // Per Lisp e WebLince: la posizione nel testo della cella cliccata, o -1 se è fuori. Il testo comincia in (startLine, startCol).
        public static int PosIn(StringBuilder text, long startLine, int startCol, int cols, long line, int col)
        {
            if (line < startLine) return -1;
            long target = (line - startLine) * cols + col, off = startCol;
            for (int i = 0; i < text.Length; i++)
            {
                off += Terminal.IsWide(text[i]) ? 2 : 1;
                if (off > target) return i;
            }
            return line <= startLine + off / cols ? text.Length : -1;
        }
    }
}
