// Test automatici dell'Annulla dei comandi (Undo.cs).
// Si lanciano con test-undo.bat, che compila questo file insieme ai sorgenti dell'app (non entra
// in CorbolPrompt.exe). Ogni prova lavora in una cartella temporanea nuova: Begin() fa la parte
// dell'Invio, poi si cambiano i file come farebbe un comando, End() fa la parte della fine del
// comando. Il Cestino è sostituito da una cartella "cestino" accanto alla prova.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

namespace CorbolPrompt
{
    static class UndoTests
    {
        static int fail, total;
        static string section, baseDir, dir, trash;
        static UndoStore store;
        static FolderGuard guard;

        static void Check(string what, object got, object expected)
        {
            total++;
            if (Equals(got, expected)) return;
            fail++;
            Console.WriteLine("FALLITO [" + section + "] " + what);
            Console.WriteLine("    dato:   " + (got == null ? "null" : got.ToString().Replace("\n", " | ")));
            Console.WriteLine("    atteso: " + (expected == null ? "null" : expected.ToString().Replace("\n", " | ")));
        }

        // Una prova nuova: cartella con i file dati (nome → contenuto), sorvegliata e già copiata
        static void Section(string name, UndoLimits limits, params string[] namesAndContents)
        {
            if (guard != null) guard.Dispose();
            section = name;
            dir = Path.Combine(baseDir, "p" + total + "-" + Guid.NewGuid().ToString("N").Substring(0, 6));
            trash = dir + "-cestino";
            Directory.CreateDirectory(dir);
            Directory.CreateDirectory(trash);
            for (int i = 0; i + 1 < namesAndContents.Length; i += 2) Write(namesAndContents[i], namesAndContents[i + 1]);
            store = new UndoStore(Path.Combine(baseDir, "deposito"));
            store.Recycle = p => File.Move(p, Path.Combine(trash, Path.GetFileName(p) + "-" + Guid.NewGuid().ToString("N").Substring(0, 4)));
            guard = new FolderGuard(store, limits ?? new UndoLimits());
            guard.Watch(dir);
            if (limits == null || limits.MaxFiles >= 1000) Check("copia pronta", guard.WaitReady(10000), true);
            else Thread.Sleep(500);   // la copia non sarà mai completa: basta che abbia letto la cartella
        }

        static string P(string rel) { return Path.Combine(dir, rel); }

        // scrive un file e ne sposta la data, così il cambiamento si vede anche se il disco ha date grossolane
        static void Write(string rel, string text)
        {
            string p = P(rel);
            Directory.CreateDirectory(Path.GetDirectoryName(p));
            bool existed = File.Exists(p);
            File.WriteAllText(p, text);
            if (existed) File.SetLastWriteTimeUtc(p, DateTime.UtcNow.AddSeconds(total + 1));
        }

        static string Read(string rel) { return File.Exists(P(rel)) ? File.ReadAllText(P(rel)) : null; }

        static CommandChanges Run(Action command)
        {
            guard.Begin();
            command();
            return guard.End(400);
        }

        [STAThread]
        static int Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            baseDir = Path.Combine(Path.GetTempPath(), "corbolprompt-undo-test");
            if (Directory.Exists(baseDir)) Directory.Delete(baseDir, true);
            Directory.CreateDirectory(baseDir);
            try
            {
                Basic();
                Renames();
                Conflicts();
                NoChange();
                Folders();
                Limits();
                Overflow();
                AtThePrompt();
                Store();
                Differences();
            }
            finally
            {
                if (guard != null) guard.Dispose();
                try { Directory.Delete(baseDir, true); } catch { }
            }
            Console.WriteLine(fail == 0 ? "TUTTI OK (" + total + " controlli)" : fail + " FALLITI su " + total);
            return fail == 0 ? 0 : 1;
        }

        static void Basic()
        {
            Section("creato, modificato, eliminato", null, "a.txt", "uno", "sub\\b.txt", "due");
            var c = Run(() =>
            {
                Write("c.txt", "nuovo");
                Write("a.txt", "UNO CAMBIATO");   // riscritto sul posto, come Set-Content
                File.Delete(P("sub\\b.txt"));
            });
            Check("cambiamenti", c.Describe(), "+ c.txt\n- sub\\b.txt\n~ a.txt");
            Check("file contati", c.FileCount, 3);
            Check("tutti annullabili", c.Files.All(f => f.Undoable), true);
            Check("copia completa", c.Partial, false);

            var r = store.Undo(c, null, false);
            Check("annullato", r.Done, true);
            Check("nessun errore", string.Join("; ", r.Errors), "");
            Check("a.txt di prima", Read("a.txt"), "uno");
            Check("b.txt rimesso", Read("sub\\b.txt"), "due");
            Check("c.txt tolto", File.Exists(P("c.txt")), false);
            Check("c.txt nel cestino", Directory.GetFiles(trash).Length, 1);
            Check("annullamento descritto", r.Reverse.Describe(), "+ sub\\b.txt\n- c.txt\n~ a.txt");

            // si può annullare anche l'annullamento
            var r2 = store.Undo(r.Reverse, null, false);
            Check("rifatto", r2.Done && r2.Errors.Count == 0, true);
            Check("a.txt di nuovo cambiato", Read("a.txt"), "UNO CAMBIATO");
            Check("b.txt di nuovo eliminato", File.Exists(P("sub\\b.txt")), false);
            Check("c.txt di nuovo creato", Read("c.txt"), "nuovo");

            // la data di modifica torna quella di prima
            Section("data di modifica", null, "d.txt", "x");
            var t0 = File.GetLastWriteTimeUtc(P("d.txt"));
            c = Run(() => Write("d.txt", "y"));
            store.Undo(c, null, false);
            Check("data di prima", File.GetLastWriteTimeUtc(P("d.txt")), t0);

            // solo alcuni cambiamenti
            Section("annullare solo alcuni", null, "e.txt", "e", "f.txt", "f");
            c = Run(() => { Write("e.txt", "E2"); Write("f.txt", "F2"); });
            store.Undo(c, c.Files.Where(f => f.Path.EndsWith("e.txt")).ToList(), false);
            Check("e.txt annullato", Read("e.txt"), "e");
            Check("f.txt lasciato", Read("f.txt"), "F2");
        }

        static void Renames()
        {
            Section("rinomina", null, "d.txt", "dati", "sub\\g.txt", "gi");
            var c = Run(() => File.Move(P("d.txt"), P("e.txt")));
            Check("rinominato", c.Describe(), "> d.txt -> e.txt");
            var r = store.Undo(c, null, false);
            Check("tornato d.txt", Read("d.txt"), "dati");
            Check("sparito e.txt", File.Exists(P("e.txt")), false);
            Check("annullamento", r.Reverse.Describe(), "> e.txt -> d.txt");

            // spostato in un'altra cartella: lo riconosce dal contenuto
            c = Run(() => File.Move(P("sub\\g.txt"), P("g2.txt")));
            Check("spostato", c.Describe(), "> sub\\g.txt -> g2.txt");
            store.Undo(c, null, false);
            Check("tornato al suo posto", Read("sub\\g.txt"), "gi");

            // cartella rinominata: i file dentro tornano col nome vecchio
            Section("cartella rinominata", null, "vecchia\\h.txt", "acca", "vecchia\\i.txt", "i");
            c = Run(() => Directory.Move(P("vecchia"), P("nuova")));
            Check("cartella rinominata", c.Describe(), "+/ nuova\n-/ vecchia\n> vecchia\\h.txt -> nuova\\h.txt\n> vecchia\\i.txt -> nuova\\i.txt");
            var r2 = store.Undo(c, null, false);
            Check("nessun errore", string.Join("; ", r2.Errors), "");
            Check("tornata", Read("vecchia\\h.txt"), "acca");
            Check("nuova tolta", Directory.Exists(P("nuova")), false);
        }

        static void Conflicts()
        {
            Section("ricambiato dopo il comando", null, "a.txt", "uno");
            var c = Run(() => Write("a.txt", "due"));
            Write("a.txt", "tre");   // dopo il comando, a mano
            var r = store.Undo(c, null, false);
            Check("non annullato", r.Done, false);
            Check("conflitto", r.Conflicts.Count, 1);
            Check("lasciato com'era", Read("a.txt"), "tre");
            r = store.Undo(c, null, true);
            Check("annullato lo stesso", Read("a.txt"), "uno");
            // la versione "tre" è salvata: annullando l'annullamento torna
            store.Undo(r.Reverse, null, false);
            Check("tre ritrovato", Read("a.txt"), "tre");

            Section("rimesso al posto di un file nuovo", null, "b.txt", "bi");
            c = Run(() => File.Delete(P("b.txt")));
            Write("b.txt", "un altro");
            r = store.Undo(c, null, false);
            Check("conflitto sul file ricreato", r.Conflicts.Count, 1);
        }

        static void NoChange()
        {
            Section("niente di cambiato", null, "a.txt", "uno");
            var c = Run(() => File.ReadAllText(P("a.txt")));
            Check("vuoto", c.Empty, true);

            // riscritto con lo stesso contenuto
            c = Run(() => Write("a.txt", "uno"));
            Check("riscritto uguale", c.Empty, true);

            // creato e cancellato durante il comando
            c = Run(() => { Write("tmp.txt", "x"); File.Delete(P("tmp.txt")); });
            Check("file temporaneo", c.Empty, true);
        }

        static void Folders()
        {
            Section("cartella creata", null, "a.txt", "uno");
            var c = Run(() => { Write("nuova\\f.txt", "effe"); Write("nuova\\dentro\\g.txt", "gi"); });
            Check("cartella e file", c.Describe(), "+ nuova\\dentro\\g.txt\n+ nuova\\f.txt\n+/ nuova\n+/ nuova\\dentro");
            Check("contati solo i file", c.FileCount, 2);
            var r = store.Undo(c, null, false);
            Check("nessun errore", string.Join("; ", r.Errors), "");
            Check("cartella tolta", Directory.Exists(P("nuova")), false);

            Section("cartella eliminata", null, "vec\\a.txt", "a", "vec\\sotto\\b.txt", "b", "vec\\vuota\\c.txt", "c");
            File.Delete(P("vec\\vuota\\c.txt"));
            Thread.Sleep(100);   // il tempo che arrivi l'avviso del watcher
            guard.WaitReady(5000);
            c = Run(() => Directory.Delete(P("vec"), true));
            Check("cartella e file eliminati", c.Describe(), "- vec\\a.txt\n- vec\\sotto\\b.txt\n-/ vec\n-/ vec\\sotto\n-/ vec\\vuota");
            r = store.Undo(c, null, false);
            Check("nessun errore", string.Join("; ", r.Errors), "");
            Check("a rimesso", Read("vec\\a.txt"), "a");
            Check("b rimesso", Read("vec\\sotto\\b.txt"), "b");
            Check("cartella vuota rimessa", Directory.Exists(P("vec\\vuota")), true);

            Section("cartelle escluse", null, "a.txt", "uno", "node_modules\\x.js", "x");
            c = Run(() => { Write("node_modules\\y.js", "y"); Write(".git\\HEAD", "ref"); Write("a.txt", "UNO"); });
            Check("escluse in blocco", c.Describe(), "~ a.txt\n~/ .git !\n~/ node_modules !");
            Check("contate", c.FileCount, 3);
            var r2 = store.Undo(c, null, false);
            Check("annullato il resto", Read("a.txt"), "uno");
            Check("node_modules lasciata", Read("node_modules\\y.js"), "y");

            Section("cartella ignorata", null, "a.txt", "uno");
            c = Run(() => Write("AppData\\Local\\z.dat", "z"));
            Check("AppData non conta", c.Empty, true);
        }

        static void Limits()
        {
            Section("file troppo grande", new UndoLimits { MaxFileBytes = 10 }, "piccolo.txt", "ok", "grande.txt", "più di dieci byte");
            var c = Run(() => { Write("grande.txt", "cambiato anche lui"); Write("piccolo.txt", "OK"); });
            Check("descritti", c.Describe(), "~ grande.txt !\n~ piccolo.txt");
            var g = c.Files.First(f => f.Path.EndsWith("grande.txt"));
            Check("perché", g.Why, "file too large to copy");
            store.Undo(c, null, false);
            Check("piccolo annullato", Read("piccolo.txt"), "ok");
            Check("grande lasciato", Read("grande.txt"), "cambiato anche lui");

            // un file grande rinominato si rimette a posto lo stesso: non serve il contenuto
            c = Run(() => File.Move(P("grande.txt"), P("grosso.txt")));
            Check("rinomina di un file grande", c.Describe(), "> grande.txt -> grosso.txt");
            store.Undo(c, null, false);
            Check("tornato grande.txt", File.Exists(P("grande.txt")), true);

            Section("troppi cambiamenti", new UndoLimits { MaxChanges = 5 }, "a.txt", "uno");
            c = Run(() => { for (int i = 0; i < 20; i++) Write("n" + i + ".txt", "x"); });
            Check("troppi", c.TooMany, true);
            Check("quanti", c.FileCount, 20);

            // cartella oltre il limite di file: si sa solo quello che dice il watcher
            Section("cartella grande", new UndoLimits { MaxFiles = 2 }, "a.txt", "1", "b.txt", "2", "c.txt", "3");
            Check("copia non completa", guard.Ready, false);
            c = Run(() => { Write("nuovo.txt", "n"); Write("c.txt", "TRE"); Write("a.txt", "UNO"); Write("b.txt", "DUE"); });
            Check("parziale", c.Partial, true);
            Check("nuovo annullabile", c.Files.First(f => f.Path.EndsWith("nuovo.txt")).Undoable, true);
            Check("modificati: uno solo non nella copia", c.Files.Count(f => f.Kind == ChangeKind.Modified && !f.Undoable), 1);
        }

        static void Overflow()
        {
            Section("avvisi persi", null, "a.txt", "uno", "b.txt", "due");
            var c = Run(() =>
            {
                Write("a.txt", "UNO");
                File.Delete(P("b.txt"));
                Write("c.txt", "tre");
                guard.SimulateOverflow();
            });
            Check("trovati lo stesso", c.Describe(), "+ c.txt\n- b.txt\n~ a.txt");
            store.Undo(c, null, false);
            Check("annullato", Read("a.txt") + Read("b.txt") + File.Exists(P("c.txt")), "unodueFalse");
            Check("di nuovo pronta", guard.WaitReady(10000), true);
        }

        static void AtThePrompt()
        {
            // cambiato al prompt poco prima dell'Invio: il "prima" è la versione di quel momento
            Section("cambiato al prompt", null, "a.txt", "vecchio");
            Write("a.txt", "dal prompt");
            Thread.Sleep(100);   // il tempo che arrivi l'avviso del watcher, non quello della copia
            var c = Run(() => Write("a.txt", "dal comando"));
            Check("annullabile", c.Files.Count == 1 && c.Files[0].Undoable, true);
            store.Undo(c, null, false);
            Check("torna la versione del prompt", Read("a.txt"), "dal prompt");

            // file nuovo al prompt, poi il comando lo modifica: non va trattato come creato dal comando
            Section("creato al prompt", null, "a.txt", "uno");
            Write("b.txt", "dal prompt");
            Thread.Sleep(100);
            c = Run(() => Write("b.txt", "dal comando"));
            Check("modificato, non creato", c.Describe(), "~ b.txt");

            // comando subito dopo un altro: Begin aspetta che il confronto del primo (EndAsync) sia finito
            Section("comandi di seguito", null, "a.txt", "uno");
            CommandChanges first = null;
            var firstDone = new ManualResetEvent(false);
            guard.Begin();
            Write("a.txt", "due");
            guard.EndAsync(x => { first = x; firstDone.Set(); });
            guard.Begin();
            Write("b.txt", "bi");
            c = guard.End(400);
            Check("primo finito", firstDone.WaitOne(3000), true);
            Check("primo comando", first == null ? null : first.Describe(), "~ a.txt");
            Check("secondo comando", c == null ? null : c.Describe(), "+ b.txt");

            // cambio di cartella: si sorveglia quella nuova
            Section("cambio di cartella", null, "a.txt", "uno", "altra\\b.txt", "bi");
            guard.Watch(P("altra"));
            Check("nuova cartella pronta", guard.WaitReady(10000), true);
            c = Run(() => { Write("a.txt", "fuori"); Write("altra\\b.txt", "BI"); });
            Check("solo dentro la cartella", c.Describe(), "~ b.txt");
        }

        static string D(string a, string b)
        {
            return string.Join("|", DiffForm.Diff(DiffForm.Lines(Encoding.UTF8.GetBytes(a)), DiffForm.Lines(Encoding.UTF8.GetBytes(b)))
                .Select(p => p.Key + p.Value));
        }

        static void Differences()
        {
            section = "differenze";
            Check("uguali", D("a\nb\n", "a\nb\n"), " a| b");
            Check("riga cambiata", D("a\nb\nc\n", "a\nB\nc\n"), " a|-b|+B| c");
            Check("aggiunta in fondo", D("a\n", "a\nb\n"), " a|+b");
            Check("tolta in cima", D("a\nb\n", "b\n"), "-a| b");
            Check("fine riga di Windows", D("a\r\nb\r\n", "a\nb"), " a| b");
            Check("vuoto → testo", D("", "x\n"), "+x");
            Check("con BOM", D("﻿a\n", "a\n"), " a");
        }

        static void Store()
        {
            Section("deposito", null, "a.txt", "uguale", "b.txt", "uguale");
            string h = UndoStore.HashOf(P("a.txt"));
            Check("un solo oggetto per contenuto", store.Has(h) && UndoStore.HashOf(P("b.txt")) == h, true);
            store.Cleanup(0, TimeSpan.FromDays(7));
            Check("pulizia", store.Has(h), false);
            var c = Run(() => Write("a.txt", "diverso"));
            var r = store.Undo(c, null, false);
            Check("copia sparita: errore, non danni", r.Errors.Count == 1 && Read("a.txt") == "diverso", true);
        }
    }
}
