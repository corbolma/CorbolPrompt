# CorbolPrompt

Terminale a schede per Windows con un assistente IA e un interprete Lisp integrato.

- **Shell vere** in ogni scheda: PowerShell 7, Windows PowerShell, Prompt dei comandi, WSL (Linux) e Git Bash (se installati). Girano nella console virtuale di Windows (ConPTY) e quindi funzionano colori, programmi a schermo intero (vi, less, edit...), cronologia scorrevole e ridimensionamento.
- **Schede** come in CorbolPad: `+` o Ctrl+Maiusc+T per una nuova scheda, `▾` per scegliere la shell, Ctrl+Tab per passare dall'una all'altra, tasto destro per duplicare, riavviare, chiudere o aprire la cartella. Alla riapertura tornano le schede di prima, nelle loro cartelle.
- **Assistente** come negli altri Corbol (Claude Code con più account, Claude API, servizi compatibili OpenAI come Mistral, OpenRouter, Groq, Ollama, assistente locale), con le **stesse impostazioni in tutte le app Corbol** se lo scegli. Verso i servizi in rete i **dati personali** (nome del PC e dell'utente, email, telefoni, IBAN, codici fiscali, indirizzi, IP, chiavi...) partono come segnaposti (`[PC_1]`) e tornano veri solo sul PC; **Vedi cosa parte...** mostra il testo esatto dell'ultima richiesta. L'assistente vede la shell, la cartella e, se lo permetti, le ultime righe dello schermo. Spiega errori e output e propone comandi: ognuno diventa un pulsante ▶ che lo esegue nella scheda giusta, solo quando lo premi. Il servizio e l'account in uso sono sempre scritti in cima al pannello.
- **Annulla dei comandi**: in PowerShell, nel Prompt dei comandi e nel Lisp, a destra di ogni comando che ha cambiato dei file nella cartella corrente compare **± N file** (verde: solo nuovi, rosso: qualcosa eliminato, giallo: modificati). Un clic, o Ctrl+Maiusc+Z per l'ultimo comando, apre l'elenco con **↶ Annulla** (i file tornano com'erano, quelli nuovi vanno nel Cestino), **↷ Rifai** e le differenze. Funziona grazie a una copia di riserva della cartella corrente in `%LOCALAPPDATA%\CorbolPrompt\undo` (fino a 20.000 file e 500 MB per cartella, 50 MB per file; `.git` e `node_modules` escluse; copie tenute 7 giorni, al massimo 2 GB). Si spegne dal menu ⋯.
- **Ogni output diventa una tabella**: passando il mouse su un comando il cui output è a colonne (tabelle di PowerShell, `dir`, `tasklist`, JSON, CSV, elenchi «Nome : valore», `netstat`...) compare **⊞ tabella** (anche Ctrl+Maiusc+D per l'ultimo comando). Si apre una griglia da ordinare per tipo (numeri, dimensioni, date), filtrare, con colonne da nascondere e rinominare; **Copia** per Excel, **Salva come CSV**, un **grafico a barre**, **Usa nel Lisp** e **Chiedi all'assistente** (manda solo quella tabella, solo quando premi). Il comando non viene rilanciato: si legge quello che c'è sullo schermo. Nel Lisp: `(out)`, `(parse-table testo)`.
- **Salva la conversazione** (Ctrl+Maiusc+S): la scheda diventa una pagina web o un file Markdown, con le tabelle e la formattazione. Dentro ci sono le conversazioni di Claude Code (lette dai suoi file, complete), quella con l'assistente e lo schermo a colori.
- **WebLince, il browser testuale**: una scheda "WebLince (browser testuale)" per leggere il web come in Lynx, senza pubblicità né JavaScript. Scrivi un indirizzo o delle parole da cercare (DuckDuckGo), apri i link scrivendo il loro numero, `i`/`a` per indietro e avanti. Di serie mostra solo il contenuto principale (`t` per la pagina intera). Con l'assistente: `riassumi`, `chiedi ...`, `traduci`, e `comandi`, che porta i comandi della pagina nel pannello come pulsanti ▶ per le schede della shell. Il testo delle pagine va all'IA come dato, mai come istruzioni. `tab n` apre una tabella della pagina nella finestra della tabella. **`agente <compito>`**: se lo permetti nelle impostazioni dell'assistente, l'IA naviga da sola, chiede prima di ogni sito nuovo, un passo per volta e sotto i tuoi occhi (al massimo 8 passi, Ctrl+C la ferma), poi risponde con le fonti. Nel Lisp: `(web-text url)`, `(web-table url)`, `(web-search "...")`. **Dalla pagina a una tabella**: `lisp` manda la pagina alla scheda Lisp come `*pagina*`; l'assistente e l'agente propongono il codice Lisp che mette in tabella link, tabelle e risultati (parte solo con un clic). **Pagine fatte in JavaScript**, senza eseguire il JavaScript: `dati` mostra i dati che la pagina porta già nell'HTML (JSON, `ld+json`, `__NEXT_DATA__`...), `api` trova negli script gli indirizzi da cui il JavaScript prende i dati, `estrai <cosa>` fa scrivere all'IA del Lisp il codice che prende quello che chiedi e lo dà come tabella; nel Lisp `(web-data url)`, `(web-api url)`, `(ai-scrape url "cosa")`. **Sicurezza**: dal web non arrivano caratteri di controllo al terminale, le pagine web non aprono link `file://`, il codice di `estrai` gira in un recinto (niente file né variabili della sessione, solo il sito della pagina, niente rete locale), l'agente usa cookie suoi, non segue rimandi verso siti non permessi e avvisa (⚠) per i comandi pericolosi.
- **Preferiti** (★ nella barra o Ctrl+Maiusc+P): i comandi da riusare. Si aggiungono selezionando un comando nel terminale → tasto destro → *Aggiungi ai preferiti*, o dal tasto destro su un comando proposto dall'assistente. Clic = esegue, Maiusc+clic = incolla senza eseguire; *Gestisci i preferiti...* per nome, descrizione, shell, modifica e ordine. La descrizione si riempie da sola con la spiegazione dell'assistente quando salvi un suo comando; altrimenti *Descrivi con l'assistente* la fa scrivere a lui. Sotto il terminale una barra suggerisce i preferiti adatti alla shell della scheda attiva (si spegne dal menu ⋯); nel menu ★ quelli delle altre shell sono in *Altre shell*. Sono in `%APPDATA%\CorbolPrompt\favorites.json`.
- **Lisp**: una scheda "Lisp (CorbolPrompt)" con un piccolo Common Lisp interpretato: numeri interi grandi, liste, vettori, tabelle hash, `defun`, `defmacro` con quasiquote, `loop`, `defstruct`, `format`, `handler-case`, ricorsione in coda. In più comandi di sistema: `(sh "dir")`, `(pwsh "Get-Date")`, `(run "git status")`, `(cd "..")`, `(ls)`, `(read-file "f.txt")`. Scrivi `(help)` per un riepilogo. **Agente**: `(agent "obiettivo")` usa gli strumenti (web, file, processi, CorbolIp, CorbolFile e quelli scritti con `deftool`) con un guardiano che chiede prima di ogni cambiamento, di ogni sito nuovo e prima di mandare dati privati a un servizio in rete. **Documenti**: `(ask "domanda" :docs "cartella")` risponde dai documenti di una cartella (testo, Word, Excel, PowerPoint, PDF), con le fonti; l'indice e i vettori si fanno sul PC. **Memoria**: `(know "domanda")` impara quello che l'IA risponde, anche i calcoli come funzioni da riusare con altri valori, e la volta dopo risponde il PC senza spendere token; `(brain)` mostra cosa sa e `(brain-map)` lo disegna in CorbolZ, come cervello in 3D. **★ Ricorda...**, sotto le risposte dell'assistente, le salva lì. Il file `%APPDATA%\CorbolPrompt\init.lisp`, se c'è, viene caricato all'apertura di ogni scheda Lisp.
- **Il giornale di WebLince**: `giornale` raccoglie le notizie di oggi dalle testate che scegli; l'assistente ne sceglie una dozzina secondo i tuoi gusti, unisce i doppioni e le riassume nella tua lingua, con i link agli originali. Le edizioni restano in archivio, e se vuoi il giornale si prepara da solo ogni giorno (spento all'inizio).
- **Matrix**: `matrix` al prompt fa scendere la pioggia verde di caratteri sulla scheda; un tasto la ferma. Dal menu ⋯ diventa anche un **salvaschermo**, dopo 2-30 minuti senza tastiera né mouse (spento all'inizio).

## Guida

La guida completa è la [wiki del progetto](https://github.com/corbolma/CorbolPrompt/wiki) (sorgenti in `wiki\`, si pubblica con `publish-wiki.ps1`): installazione, guida utente, guida al Lisp, domande frequenti, come compilare. Dall'app: menu ⋯ → Guida (Ctrl+F1) e Guida al Lisp. Al primo avvio una presentazione di 4 pagine mostra le funzioni principali; si riapre da ⋯ → Benvenuto.

## Tasti

| Tasto | Azione |
|---|---|
| Ctrl+Maiusc+T / Ctrl+Maiusc+W | nuova scheda / chiude la scheda |
| Ctrl+Tab / Ctrl+Maiusc+Tab | scheda successiva / precedente |
| Ctrl+C con testo selezionato | copia (senza selezione interrompe il comando) |
| Ctrl+V, tasto destro → Incolla | incolla; con Claude Code aperto nella scheda anche un'immagine |
| Ctrl+Maiusc+A | assistente |
| Ctrl+Maiusc+P | preferiti |
| Ctrl+Maiusc+Z | file cambiati dall'ultimo comando, con Annulla |
| Ctrl+Maiusc+D | l'output dell'ultimo comando come tabella |
| Ctrl+Maiusc+S | salva la conversazione della scheda |
| Clic nel testo che stai scrivendo | sposta lì il cursore |
| Maiusc+PagSu/PagGiù, rotellina | scorre la cronologia dello schermo |
| Ctrl++ / Ctrl+- / Ctrl+0, Ctrl+rotellina | dimensione del carattere |

## Installare e aggiornare

`build-installer.bat` crea `dist\CorbolPrompt-Setup-X.Y.Z.exe` (con `patch`, `minor` o `major` incrementa la versione). L'installer installa solo per l'utente, senza permessi di amministratore, in `%LOCALAPPDATA%\Programs\CorbolPrompt`, con collegamenti nel menu Start e sul desktop e, se lo lasci attivo, la voce **Apri in CorbolPrompt** nel menu del tasto destro delle cartelle. Si disinstalla da Impostazioni → App.

L'app controlla una volta al giorno le release su GitHub (menu ⋯ → Controlla aggiornamenti / Aggiorna automaticamente) e installa la nuova versione solo se lo SHA-256 corrisponde a quello scritto nelle note della release.

La lingua si cambia dal menu ⋯ → Lingua, subito, senza chiudere le schede.

## Compilare

`build.bat` usa il compilatore C# incluso in Windows (.NET Framework 4.x): non serve installare niente.
`test-lisp.bat` compila ed esegue i test del Lisp (`tests\LispTests.cs`, fuori dall'exe): va lanciato dopo ogni modifica al Lisp.
`test-undo.bat` compila ed esegue i test dell'Annulla dei comandi (`tests\UndoTests.cs`): va lanciato dopo ogni modifica a `Undo.cs` o `UndoForm.cs`.
`test-table.bat` compila ed esegue i test dell'output come tabella (`tests\TableTests.cs`, con gli output di prova in `tests\tables\`): va lanciato dopo ogni modifica a `TableParse.cs`, `TableForm.cs` o `TableChart.cs`.
`test-save.bat` compila ed esegue i test di «Salva la conversazione»: va lanciato dopo ogni modifica a `SaveTab.cs`.
`test-click.bat` compila ed esegue i test del clic che sposta il cursore: va lanciato dopo ogni modifica a `ClickMove.cs` o al mouse di `TermView.cs`.
`test-lince.bat` compila ed esegue i test di WebLince (`tests\LinceTests.cs`): va lanciato dopo ogni modifica a `Lince.cs`, `LinceHtml.cs`, `LinceNews.cs`, `LinceEdition.cs` o `LinceAgent.cs`; `test-lince.bat giornale it` fa il giornale vero (usa due richieste dell'assistente); `test-lince.bat mostra pagina.html` stampa come WebLince disegna una pagina, `test-lince.bat rete` prova anche in rete, `test-lince.bat lisp "(…)"` valuta un'espressione Lisp (anche con l'IA vera, per esempio `ai-scrape`). I test comprendono gli attacchi noti (rimandi, rete locale, caratteri di controllo, JSON annidati, bombe gzip, link `file://`, siti sosia, comandi pericolosi), con un piccolo server HTTP locale.
`test-ai.bat` compila ed esegue i test del motore comune dell'IA (`CorbolAi.cs`: servizi, segnaposti, guardiano, lettore in quarantena). `copy-shared.ps1` copia i file condivisi (`CorbolAi.cs`, `CorbolLink.cs`) nelle altre app Corbol e controlla che siano uguali.
`make-icon.ps1` rigenera l'icona; `lang-check.ps1` aggiorna `lang\_template.txt` per le traduzioni.

Serve Windows 10 1809 o successivo (console virtuale ConPTY).

## Impostazioni

In `%APPDATA%\CorbolPrompt`: `settings.txt` (impostazioni), `session.txt` (schede da riaprire), `lisp-history.txt` (cronologia del Lisp). La memoria del Lisp è in `%LOCALAPPDATA%\Corbol\brain`.

## App Corbol / Corbol apps
Le app Corbol installate sullo stesso PC lavorano insieme: si aprono l'una con l'altra file e testi e si mandano comandi ([come funziona](https://github.com/corbolma/CorbolPrompt/wiki/App-Corbol)).
The Corbol apps installed on the same PC work together: they open files and text in each other and exchange commands ([how it works](https://github.com/corbolma/CorbolPrompt/wiki/Corbol-apps)).

| App | Italiano | English |
|---|---|---|
| [CorbolImg](https://github.com/corbolma/CorbolImg) | Visualizzatore di immagini con convertitore integrato | Image viewer with a built-in converter |
| [CorbolIp](https://github.com/corbolma/CorbolIp) | Widget della rete: IP, DNS, velocità, Wi-Fi, VPN | Network widget: IP, DNS, speed, Wi-Fi, VPN |
| [CorbolMusic](https://github.com/corbolma/CorbolMusic) | Comporre musica con l'IA: spartito, ascolto, lezioni | Compose music with AI: score, playback, lessons |
| [CorbolPad](https://github.com/corbolma/CorbolPad) | Blocco note a schede, veloce anche con file grandi | Tabbed notepad, fast even with large files |
| [CorbolSys](https://github.com/corbolma/CorbolSys) | Monitor del sistema: CPU, RAM, GPU, dischi, rete | System monitor: CPU, RAM, GPU, disks, network |

Licenza MIT.
