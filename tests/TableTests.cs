// Test automatici di "ogni output diventa una tabella" (TableParse.cs).
// Si lanciano con test-table.bat. I casi sono in tests\tables\: output veri di PowerShell 7, Windows
// PowerShell e cmd catturati dal terminale di CorbolPrompt (con dati inventati) e alcuni scritti a mano.
// Ogni caso: il formato riconosciuto, le colonne con il loro tipo e le righe (TableData.Describe).
// "test-table.bat mostra" stampa cosa si riconosce in ogni caso, per scrivere i risultati attesi.
// I test girano in italiano (numeri con la virgola), come gli output catturati.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace CorbolPrompt
{
    static class TableTests
    {
        static int fail, total;
        static string dir;

        static void Check(string what, object got, object expected)
        {
            total++;
            if (Equals(got, expected)) return;
            fail++;
            Console.WriteLine("FALLITO " + what);
            Console.WriteLine("    dato:   " + (got == null ? "null" : got.ToString().Replace("\n", "\n            ")));
            Console.WriteLine("    atteso: " + (expected == null ? "null" : expected.ToString().Replace("\n", "\n            ")));
        }

        static string Read(string name) { return File.ReadAllText(Path.Combine(dir, name + ".txt"), Encoding.UTF8); }

        static void Case(string name, string expected)
        {
            Check(name, TableParse.Parse(Read(name)).Describe(), expected);
        }

        [STAThread]
        static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Thread.CurrentThread.CurrentCulture = new CultureInfo("it-IT");
            dir = Path.Combine(Path.GetDirectoryName(typeof(TableTests).Assembly.Location), "tables");
            if (args.Length > 0 && args[0] == "mostra")
            {
                foreach (var f in Directory.GetFiles(dir, "*.txt").OrderBy(x => x))
                    Console.WriteLine("=== " + Path.GetFileNameWithoutExtension(f) + "\n" + TableParse.Parse(File.ReadAllText(f, Encoding.UTF8)).Describe() + "\n");
                return 0;
            }
            Cases();
            Numbers();
            Values();
            Window(args.Length > 1 && args[0] == "foto" ? args[1] : null);
            Console.WriteLine(fail == 0 ? "TUTTI OK (" + total + " controlli)" : fail + " FALLITI su " + total);
            return fail == 0 ? 0 : 1;
        }

        static void Cases()
        {
            Case("cmd-dir",
                "dir: Date | Size | Name | Type  [date,number,text,text]\n20/11/2026 09:30 | 15.360 | bilancio.xlsx | file\n18/11/2026 17:05 |  | documenti | folder\n22/11/2026 13:30 | 2.457.600 | foto mare.jpg | file\n21/11/2026 11:30 | 812 | note.txt | file");
            Case("cmd-dir-s",
                "dir: Date | Size | Name | Type | Folder  [date,number,text,text,text]\n20/11/2026 09:30 | 15.360 | bilancio.xlsx | file | C:\\Prove\\dati\n18/11/2026 17:05 |  | documenti | folder | C:\\Prove\\dati\n22/11/2026 13:30 | 2.457.600 | foto mare.jpg | file | C:\\Prove\\dati\n21/11/2026 11:30 | 812 | note.txt | file | C:\\Prove\\dati\n24/11/2026 17:30 | 96 | elenco.csv | file | C:\\Prove\\dati\\documenti\n23/11/2026 15:30 | 24.576 | lettera.docx | file | C:\\Prove\\dati\\documenti");
            Case("cmd-tasklist",
                "table: Nome immagine | PID | Nome sessione | Sessione n. | Utilizzo mem  [text,number,text,number,size]\ncmd.exe | 3088 | Console | 1 | 6.384 K\ncmd.exe | 23756 | Console | 1 | 8.176 K\ncmd.exe | 8248 | Console | 1 | 8.580 K");
            Case("cmd-tasklist-csv",
                "csv: Nome immagine | PID | Nome sessione | Sessione n. | Utilizzo memoria  [text,number,text,number,size]\ncmd.exe | 3088 | Console | 1 | 6.384 K\ncmd.exe | 23756 | Console | 1 | 8.176 K\ncmd.exe | 8248 | Console | 1 | 8.720 K");
            Case("dir-en",
                "dir: Date | Size | Name | Type  [date,number,text,text]\n11/18/2026 05:05 PM |  | documents | folder\n11/20/2026 09:30 AM | 15,360 | budget.xlsx | file\n11/22/2026 01:30 PM | 2,457,600 | sea photo.jpg | file\n11/21/2026 11:30 AM | 812 | notes.txt | file");
            Case("docker-ps",
                "columns: CONTAINER ID | IMAGE | COMMAND | CREATED | STATUS | PORTS | NAMES  [text,text,text,text,text,text,text]\n3f2a1b9c8d7e | postgres:16 | \"docker-entrypoint.s…\" | 2 hours ago | Up 2 hours | 0.0.0.0:5432->5432/tcp | db\na1b2c3d4e5f6 | nginx:latest | \"/docker-entrypoint.…\" | 3 days ago | Up 3 days | 80/tcp | web\n9e8d7c6b5a4f | redis:7 | \"docker-entrypoint.s…\" | 5 weeks ago | Up 5 weeks | 6379/tcp | cache");
            Case("excel-csv",
                "csv: Prodotto | Quantità | Prezzo | Sconto  [text,number,number,percent]\nMele | 12 | 1,20 | 5%\nPere | 5 | 2,35 | 0%\nUva da tavola | 1.250 | 3,10 | 12,5%");
            Case("git-branch",
                "columns: Column 1 | Column 2 | Column 3  [text,text,text]\n | lisp-common-lisp | 387ebe3 Lisp: funzioni per Windows (appunti, notify, http, watch, every, choose-file)\n* | main | d9c4e53 Versione 0.7.0\n | prova-tabelle | b85d1c5 Annulla dei comandi, fase 1: motore e test");
            Case("ipconfig",
                "list: Section | Suffisso DNS specifico per connessione | Indirizzo IPv6 locale rispetto al collegamento | Indirizzo IPv4 | Subnet mask | Gateway predefinito | Server DNS | Stato supporto  [text,text,text,text,text,text,text,text]\nScheda Ethernet Ethernet |  | fe80::1c2d:3e4f:5a6b:7c8d%12 | 192.168.1.20 | 255.255.255.0 | 192.168.1.1 | 1.1.1.1, 8.8.8.8 | \nScheda LAN wireless Wi-Fi |  |  |  |  |  |  | Supporto disconnesso");
            Case("json-chiavi",
                "json: Key | image | port | volume  [text,text,number,text]\nweb | nginx | 80 | \ndb | postgres | 5432 | dati");
            Case("json-oggetto",
                "json: name | version | private | tags | size | ratio  [text,text,text,text,number,number]\ncorbolprompt | 0.7.0 | true | [\"terminale\",\"lisp\"] | 866816 | 0.75");
            Case("lista-lunga",
                "list: Name | Description | Version  [text,text,text]\nCorbolPrompt | Terminale a schede per Windows con un assistente IA e un interprete Lisp integrato, scritto in C# per .NET Framework | 0.7.0\nCorbolPad | Editor di testo | 1.2.0");
            Case("netstat",
                "columns: Proto | Indirizzo locale | Indirizzo esterno | Stato | PID  [text,text,text,text,number]\nTCP | 0.0.0.0:135 | 0.0.0.0:0 | LISTENING | 1180\nTCP | 127.0.0.1:5432 | 0.0.0.0:0 | LISTENING | 4410\nTCP | 192.168.1.20:52114 | 140.82.112.4:443 | ESTABLISHED | 9876\nUDP | 0.0.0.0:5353 | *:* |  | 2240");
            Case("powershell-csv",
                "csv: Nome | Citta | Eta | Saldo  [text,text,number,number]\nMario Rossi | Roma | 34 | 1234,5\nAnna Bianchi | Milano | 41 | -87,25\nLuca Verdi | Napoli | 29 | 15000");
            Case("powershell-gci",
                "table: Mode | LastWriteTime | Length | Name  [text,date,number,text]\nd----- | 18/11/2026 17:05 |  | documenti\n-a---- | 20/11/2026 09:30 | 15360 | bilancio.xlsx\n-a---- | 22/11/2026 13:30 | 2457600 | foto mare.jpg\n-a---- | 21/11/2026 11:30 | 812 | note.txt");
            Case("powershell-lista",
                "list: Nome | Citta | Eta | Saldo  [text,text,number,number]\nMario Rossi | Roma | 34 | 1234,5\nAnna Bianchi | Milano | 41 | -87,25\nLuca Verdi | Napoli | 29 | 15000");
            Case("powershell-tabella",
                "table: Nome | Citta | Eta | Saldo  [text,text,number,number]\nMario Rossi | Roma | 34 | 1234,5\nAnna Bianchi | Milano | 41 | -87,25\nLuca Verdi | Napoli | 29 | 15000");
            Case("pwsh-csv",
                "csv: Nome | Citta | Eta | Saldo  [text,text,number,number]\nMario Rossi | Roma | 34 | 1234,5\nAnna Bianchi | Milano | 41 | -87,25\nLuca Verdi | Napoli | 29 | 15000");
            Case("pwsh-gci",
                "table: Mode | LastWriteTime | Length | Name  [text,date,number,text]\nd---- | 18/11/2026 17:05 |  | documenti\n-a--- | 20/11/2026 09:30 | 15360 | bilancio.xlsx\n-a--- | 22/11/2026 13:30 | 2457600 | foto mare.jpg\n-a--- | 21/11/2026 11:30 | 812 | note.txt");
            Case("pwsh-gci-recurse",
                "table: Directory | Mode | LastWriteTime | Length | Name  [text,text,date,number,text]\nC:\\Prove\\dati | d---- | 18/11/2026 17:05 |  | documenti\nC:\\Prove\\dati | -a--- | 20/11/2026 09:30 | 15360 | bilancio.xlsx\nC:\\Prove\\dati | -a--- | 22/11/2026 13:30 | 2457600 | foto mare.jpg\nC:\\Prove\\dati | -a--- | 21/11/2026 11:30 | 812 | note.txt\nC:\\Prove\\dati\\documenti | -a--- | 24/11/2026 17:30 | 96 | elenco.csv\nC:\\Prove\\dati\\documenti | -a--- | 23/11/2026 15:30 | 24576 | lettera.docx");
            Case("pwsh-json",
                "json: Nome | Citta | Eta | Saldo  [text,text,number,number]\nMario Rossi | Roma | 34 | 1234.5\nAnna Bianchi | Milano | 41 | -87.25\nLuca Verdi | Napoli | 29 | 15000");
            Case("pwsh-larga",
                "table: Id | Percorso  [number,text]\n1 | C:\\Programmi\\Applicazione di prova\\cartella\\cartella\\cartella\\cartella\\cartella\\cartella\\cartella\\cartella\\cartella…\n2 | C:\\Programmi\\Applicazione di prova\\cartella\\cartella\\cartella\\cartella\\cartella\\cartella\\cartella\\cartella\\cartella…\n3 | C:\\Programmi\\Applicazione di prova\\cartella\\cartella\\cartella\\cartella\\cartella\\cartella\\cartella\\cartella\\cartella…");
            Case("pwsh-lista",
                "list: Nome | Citta | Eta | Saldo  [text,text,number,number]\nMario Rossi | Roma | 34 | 1234,5\nAnna Bianchi | Milano | 41 | -87,25\nLuca Verdi | Napoli | 29 | 15000");
            Case("pwsh-processo",
                "table: NPM(K) | PM(M) | WS(M) | CPU(s) | Id | SI | ProcessName  [number,number,number,number,number,number,text]\n70 | 39,61 | 107,80 | 1,73 | 14200 | 1 | pwsh");
            Case("pwsh-servizi",
                "table: Status | Name | DisplayName  [text,text,text]\nRunning | Spooler | Spooler di stampa\nStopped | wuauserv | Windows Update\nRunning | WinDefend | Servizio Microsoft Defender Antivirus");
            Case("pwsh-tabella",
                "table: Nome | Citta | Eta | Saldo  [text,text,number,number]\nMario Rossi | Roma | 34 | 1234,50\nAnna Bianchi | Milano | 41 | -87,25\nLuca Verdi | Napoli | 29 | 15000");
            Case("testo",
                "lines: Text  [text]\nQuesto è un testo normale, scritto da un comando qualunque.\nNon ha colonne: solo frasi, con   qualche spazio   in più qua e là.\nE una terza riga per finire.");
        }

        static string Num(string s, char dec) { double d; return TableParse.TryNumber(s, dec, out d) ? d.ToString(CultureInfo.InvariantCulture) : "no"; }
        static string Size(string s, char dec) { double d; return TableParse.TrySize(s, dec, out d) ? d.ToString(CultureInfo.InvariantCulture) : "no"; }

        // la prima colonna delle righe copiate (dopo l'intestazione)
        static string FirstCells(TableForm f)
        {
            return string.Join(",", f.ToTsv().Split(new[] { "\r\n" }, StringSplitOptions.RemoveEmptyEntries).Skip(1).Select(l => l.Split('\t')[0]));
        }

        // La finestra della tabella: ordine per tipo, filtro, colonne nascoste, Copia e CSV.
        // "test-table.bat foto cartella" salva anche le immagini della finestra.
        static void Window(string photos)
        {
            using (var f = new TableForm(TableParse.Parse(Read("pwsh-tabella")), "Get-Data | Format-Table"))
            {
                Check("finestra righe", f.Grid.RowCount, 3);
                f.SortBy(3, false);
                Check("ordina numeri", FirstCells(f), "Anna Bianchi,Mario Rossi,Luca Verdi");
                f.SortBy(3, true);
                Check("ordina numeri giù", FirstCells(f), "Luca Verdi,Mario Rossi,Anna Bianchi");
                f.SortBy(1, false);
                Check("ordina testo", FirstCells(f), "Anna Bianchi,Luca Verdi,Mario Rossi");
                f.SortBy(-1, false);
                Check("ordine dell'output", FirstCells(f), "Mario Rossi,Anna Bianchi,Luca Verdi");
                f.FilterBox.Text = "mil"; f.Refill();
                Check("filtro", FirstCells(f), "Anna Bianchi");
                f.FilterBox.Text = "ro 34"; f.Refill();
                Check("filtro più parole", FirstCells(f), "Mario Rossi");
                f.FilterBox.Text = ""; f.Refill();
                f.Grid.Columns[1].Visible = false; f.Refill();
                Check("copia senza colonna nascosta", f.ToTsv().Split('\r')[0], "Nome\tEta\tSaldo");
                f.Grid.Columns[0].HeaderText = "Persona";
                f.FilterBox.Text = "a"; f.SortBy(2, true);
                var shown = f.ShownData();
                Check("Usa nel Lisp: quello che si vede", shown.Describe(), "table: Persona | Eta | Saldo  [text,number,number]\nAnna Bianchi | 41 | -87,25\nMario Rossi | 34 | 1234,50\nLuca Verdi | 29 | 15000");
                f.Grid.Columns[0].HeaderText = "Nome";
                f.FilterBox.Text = ""; f.SortBy(-1, false);
                f.Grid.Columns[1].Visible = true;
                f.Grid.Columns[3].DisplayIndex = 0; f.Refill();
                Check("copia con colonne spostate", f.ToTsv().Split('\r')[0], "Saldo\tNome\tCitta\tEta");
            }
            using (var f = new TableForm(TableParse.Parse(Read("cmd-dir")), "dir"))
            {
                f.SortBy(1, false);
                Check("dimensioni, cartelle in fondo", FirstCells(f), "21/11/2026 11:30,20/11/2026 09:30,22/11/2026 13:30,18/11/2026 17:05");
                f.SortBy(1, true);
                Check("dimensioni giù, cartelle in fondo", FirstCells(f), "22/11/2026 13:30,20/11/2026 09:30,21/11/2026 11:30,18/11/2026 17:05");
                f.SortBy(0, false);
                Check("ordina date", FirstCells(f), "18/11/2026 17:05,20/11/2026 09:30,21/11/2026 11:30,22/11/2026 13:30");
            }
            using (var f = new TableForm(TableParse.Parse(Read("pwsh-json")), "Get-Data | ConvertTo-Json"))
                Check("numeri del JSON per Excel", f.ToTsv().Split(new[] { "\r\n" }, StringSplitOptions.None)[1], "Mario Rossi\tRoma\t34\t1234,5");
            using (var f = new TableForm(TableParse.Parse("[{\"a\":\"x;y\",\"b\":\"di \\\"lui\\\"\"},{\"a\":\" z\",\"b\":\"w\"}]"), "json"))
                Check("CSV con le virgolette", f.ToCsv(';'), "a;b\r\n\"x;y\";\"di \"\"lui\"\"\"\r\n\" z\";w\r\n");
            using (var f = new TableForm(TableParse.Parse(Read("ipconfig")), "ipconfig"))
            {
                Check("elenco non girato", f.Flipped, false);
                f.Flip();
                Check("girato: intestazione", f.ToTsv().Split('\r')[0], "Field\tScheda Ethernet Ethernet\tScheda LAN wireless Wi-Fi");
                Check("girato: righe", f.Grid.RowCount, 7);
                f.FilterBox.Text = "ipv4"; f.Refill();
                Check("girato: filtro", f.ToTsv().Split(new[] { "\r\n" }, StringSplitOptions.None)[1], "Indirizzo IPv4\t192.168.1.20\t");
                f.FilterBox.Text = ""; f.Flip();
                Check("di nuovo dritto", f.Grid.RowCount, 2);
            }
            using (var f = new TableForm(TableParse.Parse(Read("json-oggetto")), "json"))
            {
                Check("un oggetto solo: girato", f.Flipped, true);
                Check("un oggetto solo: campi", FirstCells(f), "name,version,private,tags,size,ratio");
            }
            Check("separatore di Excel in italiano", TableForm.ListSeparator(), ';');
            Check("vuoti in fondo", TableForm.CompareKeys(null, 1.0, true) > 0 && TableForm.CompareKeys(1.0, null, false) < 0, true);

            Charts();

            if (photos == null) return;
            foreach (var name in new[] { "pwsh-gci-recurse", "ipconfig", "cmd-tasklist", "json-oggetto" })
                using (var f = new TableForm(TableParse.Parse(Read(name)), name))
                {
                    f.StartPosition = FormStartPosition.Manual;
                    f.Location = new System.Drawing.Point(-4000, -4000);
                    f.Show();
                    if (name == "cmd-tasklist") f.SortBy(4, true);
                    if (name == "ipconfig") f.Flip();
                    if (name == "pwsh-gci-recurse") { f.Width = 1100; f.ShowChart(true); }
                    if (name == "cmd-tasklist") f.ShowChart(true);
                    Application.DoEvents();
                    using (var b = new System.Drawing.Bitmap(f.Width, f.Height))
                    {
                        f.DrawToBitmap(b, new System.Drawing.Rectangle(0, 0, f.Width, f.Height));
                        b.Save(Path.Combine(photos, name + ".png"));
                    }
                    f.Close();
                }
        }

        static string Bars(List<ChartBar> bars)
        {
            return string.Join(", ", bars.Select(b => b.Label + "=" + b.Value.ToString(CultureInfo.InvariantCulture) + (b.Others ? "*" : "")));
        }

        // Grafico: i gruppi, le scelte di partenza, il filtro; il testo per l'assistente
        static void Charts()
        {
            var t = TableParse.Parse(Read("pwsh-gci-recurse"));
            var all = Enumerable.Range(0, t.Count).ToList();
            Check("somma per cartella", Bars(TableChart.Groups(t, all, 3, 0, ChartOp.Sum, 10)), @"C:\Prove\dati=2473772, C:\Prove\dati\documenti=24672");
            Check("righe per cartella", Bars(TableChart.Groups(t, all, -1, 0, ChartOp.Sum, 10)), @"C:\Prove\dati=4, C:\Prove\dati\documenti=2");
            Check("media senza le celle vuote", Bars(TableChart.Groups(t, all, 3, 1, ChartOp.Average, 10)), "-a---=499688.8");
            Check("massimo", Bars(TableChart.Groups(t, all, 3, 0, ChartOp.Max, 10)), @"C:\Prove\dati=2457600, C:\Prove\dati\documenti=24576");
            Check("altri", Bars(TableChart.Groups(t, all, 3, 4, ChartOp.Sum, 3)), "foto mare.jpg=2457600, lettera.docx=24576, 3 others=16268*");
            t = TableParse.Parse(Read("pwsh-tabella"));
            Check("negativi", Bars(TableChart.Groups(t, Enumerable.Range(0, 3).ToList(), 3, 0, ChartOp.Sum, 10)), "Luca Verdi=15000, Mario Rossi=1234.5, Anna Bianchi=-87.25");
            Check("dimensione scritta", TableChart.Format(2457600, ColKind.Size), "2,3 MB");
            Check("numero scritto", TableChart.Format(1234.5, ColKind.Number), "1.234,5");
            Check("percentuale scritta", TableChart.Format(12.5, ColKind.Percent), "12,5%");

            using (var f = new TableForm(TableParse.Parse(Read("pwsh-gci-recurse")), "Get-ChildItem -Recurse"))
            {
                f.ShowChart(true);
                Check("grafico: valore", f.ValueBox.Text, "Length");
                Check("grafico: per", f.ByBox.Text, "Name");
                Check("grafico: barre", Bars(f.Chart.Bars).Split(',')[0], "foto mare.jpg=2457600");
                Check("grafico: titolo", f.Chart.Title, "Sum of Length by Name");
                f.FilterBox.Text = "documenti"; f.Refill();
                Check("grafico segue il filtro", Bars(f.Chart.Bars), "lettera.docx=24576, elenco.csv=96");
                string d = f.AssistantDetails();
                Check("assistente: comando", d.Contains("`Get-ChildItem -Recurse`"), true);
                Check("assistente: filtro", d.Contains("Filter applied: \"documenti\" (3 rows shown)"), true);
                Check("assistente: righe", d.Contains("C:\\Prove\\dati\\documenti\t-a---\t24/11/2026 17:30\t96\telenco.csv\n"), true);
                Check("assistente: niente righe filtrate", d.Contains("bilancio.xlsx"), false);
            }
            using (var f = new TableForm(TableParse.Parse(Read("pwsh-servizi")), "Get-Service"))
            {
                f.ShowChart(true);
                Check("senza numeri: righe", f.ValueBox.SelectedIndex, 0);
                Check("senza numeri: per stato", f.ByBox.Text, "Status");
                Check("senza numeri: barre", Bars(f.Chart.Bars), "Running=2, Stopped=1");
            }
            using (var f = new TableForm(TableParse.Parse(Read("cmd-tasklist")), "tasklist"))
            {
                f.ShowChart(true);
                Check("tasklist: la memoria, non il PID", f.ValueBox.Text, "Utilizzo mem");
            }
            var big = new StringBuilder("[");
            for (int i = 0; i < 3000; i++) big.Append(i > 0 ? "," : "").Append("{\"nome\":\"riga numero " + i + "\",\"valore\":" + i + "}");
            using (var f = new TableForm(TableParse.Parse(big.Append("]").ToString()), "grande"))
            {
                string d = f.AssistantDetails();
                Check("assistente: testo limitato", d.Length < 16000 && d.Contains("(Only the first "), true);
            }
        }

        static void Numbers()
        {
            Check("numero it", Num("1.234,5", ','), "1234.5");
            Check("numero en", Num("1,234.5", '.'), "1234.5");
            Check("negativo", Num("-87,25", ','), "-87.25");
            Check("intero", Num("15000", ','), "15000");
            Check("migliaia lunghe", Num("2.457.600", ','), "2457600");
            Check("gruppo sbagliato", Num("1.23,5", ','), "no");
            Check("versione", Num("0.7.0", ','), "no");
            Check("testo", Num("abc", ','), "no");
            Check("decimali col punto in it", Num("1234.5", ','), "no");
            Check("dimensione tasklist", Size("6.384 K", ','), "6537216");
            Check("dimensione GB", Size("1,5 GB", ','), "1610612736");
            Check("dimensione byte", Size("2048 byte", ','), "2048");
            Check("non dimensione", Size("12 mele", ','), "no");
            double p; Check("percentuale", TableParse.TryPercent("12,5%", ',', out p) && p == 12.5, true);
            DateTime d;
            Check("data it", TableParse.TryDate("18/11/2026 17:05", out d) && d == new DateTime(2026, 11, 18, 17, 5, 0), true);
            Check("data iso", TableParse.TryDate("2026-11-18T17:05:00", out d) && d.Day == 18, true);
            Check("non data", TableParse.TryDate("Spooler", out d), false);
            Check("csv con virgolette", string.Join("|", TableParse.SplitCsv("\"a, b\",\"c\"\"d\",e", ',')), "a, b|c\"d|e");
        }

        static void Values()
        {
            var t = TableParse.Parse(Read("cmd-dir"));
            Check("dir dimensione", t.Value(2, 1), (object)2457600.0);
            Check("dir cartella senza dimensione", t.Value(1, 1), null);
            Check("dir data", t.Value(0, 0), (object)new DateTime(2026, 11, 20, 9, 30, 0));
            t = TableParse.Parse(Read("cmd-tasklist"));
            Check("tasklist memoria", t.Value(0, 4), (object)(6384.0 * 1024));
            t = TableParse.Parse(Read("pwsh-json"));
            Check("json col punto", t.Value(1, 3), (object)(-87.25));
            t = TableParse.Parse(Read("excel-csv"));
            Check("csv migliaia", t.Value(2, 1), (object)1250.0);
            Check("csv percentuale", t.Value(2, 3), (object)12.5);
            Check("testo resta testo", t.Value(0, 0), (object)"Mele");
            // vuoto e niente da riconoscere
            Check("vuoto", TableParse.Parse("").Describe(), "lines: Text  [text]");
            Check("null", TableParse.Parse(null).Count, 0);
            Check("JSON rotto", TableParse.Parse("[{\"a\": 1,").Format, "lines");
            Check("nomi uguali", string.Join("|", TableParse.Parse("[{\"a\":1}]").Columns), "a");
        }
    }
}
