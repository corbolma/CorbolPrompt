// Test automatici del clic che sposta il cursore (ClickMove.cs, TermView.cs, Lisp). Si lanciano con test-click.bat.
// Gli schermi sono quelli visti con i programmi veri: PowerShell, cmd, Git Bash, Claude Code.
using System;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace CorbolPrompt
{
    static class ClickTests
    {
        static int fail, total;
        const string A = "\x1b]133;A\a", B = "\x1b]133;B\a";

        static void Check(string what, object got, object expected)
        {
            total++;
            if (Equals(got, expected)) return;
            fail++;
            Console.WriteLine("FALLITO " + what + "\n    dato:   " + got + "\n    atteso: " + expected);
        }

        // Frecce in breve: "D3" = tre volte sinistra, "A1C2" = su e due a destra
        static string Short(string keys)
        {
            var sb = new StringBuilder();
            foreach (var k in keys.Replace("\x1bO", "\x1b[").Split(new[] { "\x1b[" }, StringSplitOptions.RemoveEmptyEntries))
            {
                int n = 1;
                if (sb.Length > 0)
                {
                    int p = sb.ToString().LastIndexOfAny("ABCD".ToCharArray());
                    if (sb[p] == k[0]) { n = int.Parse(sb.ToString(p + 1, sb.Length - p - 1)) + 1; sb.Length = p; }
                }
                sb.Append(k).Append(n);
            }
            return sb.ToString();
        }

        static string Click(string screen, int row, int col, string shell = "pwsh", int cols = 20)
        {
            var t = new Terminal(cols, 10);
            t.Feed(screen);
            return Short(ClickMove.Keys(t, row, col, shell));
        }

        sealed class Fake : ISession
        {
            public string Sent = "";
            public event Action<string> Output { add { } remove { } }
            public event Action<int> Exited { add { } remove { } }
            public void Start(int cols, int rows) { }
            public void Send(string keys) { Sent += keys; }
            public void Resize(int cols, int rows) { }
            public void Close() { }
        }

        static void Mouse(TermView v, string name, int row, int col, int clicks = 1)
        {
            var e = new MouseEventArgs(MouseButtons.Left, clicks, 8 + col * v.CellWidth + v.CellWidth / 2, 8 + row * v.CellHeight + v.CellHeight / 2, 0);
            typeof(TermView).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(v, new object[] { e });
        }

        [STAThread]
        static int Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            string ps = A + "PS> " + B;
            Check("a sinistra", Click(ps + "git status", 0, 8), "D6");
            Check("a destra", Click(ps + "git status\x1b[1;5H", 0, 8), "C4");
            Check("dopo la fine", Click(ps + "git status\x1b[1;5H", 0, 18), "C10");
            Check("sul prompt", Click(ps + "git", 0, 1), "D3");
            Check("dov'è già", Click(ps + "git", 0, 7), "");
            Check("un'altra riga", Click(ps + "git", 3, 2), "");
            Check("suggerimento, cursore in fondo", Click(ps + "git \x1b[97;2;3mstatus -s\x1b[0m\x1b[1;9H", 0, 14), "");
            Check("suggerimento, cursore indietro", Click(ps + "git \x1b[97;2;3mstatus -s\x1b[0m\x1b[1;5H", 0, 14), "C4");
            Check("suggerimento che comincia con uno spazio", Click(ps + "git\x1b[97;2;3m status\x1b[0m\x1b[1;5H", 0, 14), "C3");
            Check("suggerimento vecchio stile", Click(ps + "git\x1b[38;5;238m st\x1b[0m\x1b[1;5H", 0, 14), "C3");
            Check("riga lunga, su", Click(ps + "aaaaaaaaaaaaaaaabbbb", 0, 10), "D14");
            Check("riga lunga, giù", Click(ps + "aaaaaaaaaaaaaaaabbbb\x1b[1;6H", 1, 2), "C17");
            Check("più righe", Click(ps + "if (1) {\r\n>> echo 2", 0, 6), "D13");
            Check("più righe, sul segno", Click(ps + "if (1) {\r\n>> echo 2", 1, 0), "D6");
            Check("caratteri larghi", Click(ps + "日本x", 0, 6), "D2");
            Check("caratteri larghi, seconda metà", Click(ps + "日本x", 0, 7), "D2");
            Check("programma in corso", Click(ps + "sleep 9\r\n", 0, 6), "");
            Check("comando finito", Click(ps + "dir\r\nx\r\n\x1b]133;D;0\a", 0, 5), "");
            Check("output di prima", Click(ps + "dir\r\nx\r\n\x1b]133;D;0\a" + ps + "ab", 1, 0), "");
            Check("schermo alternativo", Click(ps + "\x1b[?1049habc", 0, 1), "");
            Check("cmd", Click(ps + "dir abc", 0, 5, "cmd"), "D6");
            Check("cmd, dopo la fine", Click(ps + "dir\x1b[1;5H", 0, 15, "cmd"), "C3");
            Check("bash", Click("io@pc ~\r\n$ ls -la", 1, 4, "gitbash"), "D4");
            Check("bash, sul prompt", Click("$ ls", 0, 0, "gitbash"), "D2");
            Check("bash, senza prompt", Click("Loading", 0, 2, "gitbash"), "");
            Check("frecce in modo applicazione", new Func<string>(() => { var t = new Terminal(20, 5); t.Feed("\x1b[?1h" + ps + "ab"); return ClickMove.Keys(t, 0, 5, "pwsh"); })(), "\x1bOD");

            string rule = new string('─', 20), box = ps + "claude\r\n\r\n" + rule + rule.Substring(20) + "\r\n❯ ciao come\r\n  aaaaaaaaaa bbbb\r\n  cc\r\n" + rule + "\r\n  auto";
            Check("Claude, stessa riga", Click(box + "\x1b[4;12H", 3, 5), "D6");
            Check("Claude, giù", Click(box + "\x1b[4;5H", 4, 10), "B1C6");
            Check("Claude, su da una riga corta", Click(box + "\x1b[6;5H", 4, 12), "A1C8");
            Check("Claude, verso una riga corta", Click(box + "\x1b[5;16H", 5, 15), "B1");
            Check("Claude, sul segno", Click(box + "\x1b[4;5H", 3, 0), "D2");
            Check("Claude, fuori dal riquadro", Click(box + "\x1b[4;5H", 0, 6), "");
            Check("Claude, sotto il riquadro", Click(box + "\x1b[4;5H", 7, 3), "");
            Check("Claude, testo d'esempio", Click(ps + "\r\n" + rule + "\r\n❯ \x1b[2mTry this\x1b[0m\r\n" + rule + "\x1b[3;3H", 2, 8), "");

            View();
            Lisp();
            Console.WriteLine(fail == 0 ? "TUTTI OK (" + total + " controlli)" : fail + " falliti su " + total);
            Environment.Exit(fail == 0 ? 0 : 1);
            return 0;
        }

        static void View()
        {
            var t = new Terminal(40, 10);
            var s = new Fake();
            using (var f = new Form { ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new System.Drawing.Point(-5000, -5000), Size = new System.Drawing.Size(900, 500) })
            using (var v = new TermView(t, 11) { Dock = DockStyle.Fill, ShellId = "pwsh" })
            {
                f.Controls.Add(v);
                var h = v.Handle;
                v.Session = s;
                t.Feed(A + "PS> " + B + "git status");
                Mouse(v, "OnMouseDown", 0, 8);
                Check("il clic non parte alla pressione", s.Sent, "");
                Mouse(v, "OnMouseUp", 0, 8);
                Check("clic", Short(s.Sent), "D6");
                s.Sent = "";
                Mouse(v, "OnMouseDown", 0, 5); Mouse(v, "OnMouseMove", 0, 9); Mouse(v, "OnMouseUp", 0, 9);
                Check("trascinare seleziona", s.Sent + "|" + v.SelectedText, "|it st");
                Mouse(v, "OnMouseDown", 0, 8, 2); Mouse(v, "OnMouseUp", 0, 8, 2);
                Check("doppio clic seleziona", s.Sent + "|" + v.SelectedText, "|status");
                t.Feed("\x1b[?1000h\x1b[?1006h");
                Mouse(v, "OnMouseDown", 2, 4); Mouse(v, "OnMouseUp", 2, 4);
                Check("programma con il mouse", s.Sent, "\x1b[<0;5;3M\x1b[<0;5;3m");
            }
        }

        static void Lisp()
        {
            var t = new Terminal(20, 10);
            var s = new LispSession(t, null);
            s.Output += x => { lock (t.Sync) t.Feed(x); };
            typeof(LispSession).GetMethod("ShowPrompt", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(s, new object[] { -1 });
            s.Send("(+ 1 2) ; abcdefghijkl");
            s.CursorTo(0, 5);
            Check("Lisp", t.CurY + "," + t.CurX, "0,5");
            s.CursorTo(1, 2);
            Check("Lisp, riga sotto", t.CurY + "," + t.CurX, "1,2");
            s.CursorTo(0, 0);
            Check("Lisp, sul prompt", t.CurY + "," + t.CurX, "0,3");
            s.CursorTo(1, 18);
            Check("Lisp, dopo la fine", t.CurY + "," + t.CurX, "1,5");
            s.CursorTo(5, 3);
            Check("Lisp, altrove", t.CurY + "," + t.CurX, "1,5");
        }
    }
}
