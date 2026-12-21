# Guida utente

## La finestra
- **In alto:** le schede, il **+** e la freccia **⌄** per aprirne di nuove; a destra **🔍 Cerca**, **🖨** (stampa), **★ Preferiti**, **✦ Assistente** e il menu **⋯**.
- **Al centro:** il terminale della scheda attiva.
- **Sotto il terminale:** i preferiti adatti alla shell della scheda (vedi [Preferiti](#preferiti)).
- **A destra:** il pannello dell'assistente; si mostra e si nasconde con **✦ Assistente** o **Ctrl+Maiusc+A**. Il bordo tra terminale e pannello si trascina.

## Schede
- **+** (o **Ctrl+Maiusc+T**, o doppio clic sullo spazio vuoto della barra): nuova scheda con la shell predefinita, nella cartella della scheda attiva.
- **⌄** accanto al +: nuova scheda scegliendo la shell: PowerShell, Windows PowerShell, Prompt dei comandi, WSL (Linux), Git Bash, Lisp. Compaiono solo le shell installate.
- **⋯ → Shell predefinita**: quale shell apre il +.
- **Ctrl+Tab / Ctrl+Maiusc+Tab**: scheda successiva / precedente. Trascinando una scheda si cambia l'ordine.
- **×**, clic con la rotellina o **Ctrl+Maiusc+W**: chiude la scheda. Scrivere `exit` nella shell chiude la scheda; se il programma termina con un errore la scheda resta aperta: **Invio** lo riavvia.
- **Rinominare:** doppio clic sul nome della scheda (o tasto destro → *Rinomina...*), scrivi il nome e premi **Invio**; **Esc** annulla. Un nome tuo resta fisso, viene ricordato alla riapertura e lo puoi usare con l'assistente (*"guarda la scheda server"*). Svuotalo per tornare al nome automatico.
- **Tasto destro su una scheda:** *Rinomina...*, *Duplica scheda* (stessa shell e cartella), *Riavvia*, *Chiudi*, *Chiudi le altre*, *Chiudi le schede a destra*, *Copia il percorso della cartella*, *Apri la cartella in Esplora file*.
- Se non la rinomini, il nome della scheda è la shell e la cartella corrente (`PowerShell · progetto`), oppure il titolo dato dal programma (in WSL per esempio `utente@pc: ~/cartella`). Passandoci sopra si vede il percorso completo.
- **Molte schede:** quando non ci stanno tutte si scorrono con la rotellina o con il touchpad (anche orizzontale) sopra la barra; il bordo sfuma dove ce ne sono altre nascoste, e il pulsante **≡** a destra mostra l'elenco di tutte.
- La linea verde sotto il nome indica che l'assistente sta rispondendo per quella scheda.
- Chiudendo CorbolPrompt le schede vengono ricordate: alla riapertura tornano, ognuna nella sua cartella (i comandi in corso no).

## Schede affiancate
Il pulsante **▦** nella barra in alto (o **Ctrl+Maiusc+G**, o **⋯ → Affianca tutte le schede**) mostra tutte le schede insieme, in una griglia di riquadri: 2 affiancate, 4 in 2×2, e così via (l'ultima riga può avere riquadri più larghi).
- I **bordi tra i riquadri si trascinano** per ridimensionarli; ogni shell riceve la nuova misura.
- In cima a ogni riquadro c'è una barretta col nome: quella **verde** è la scheda attiva, su cui lavorano assistente e preferiti. Un clic in un riquadro lo rende attivo; doppio clic sulla barretta per rinominare, tasto destro per il menu della scheda.
- Le nuove schede si aggiungono alla griglia, quelle chiuse la lasciano. Ripremendo **▦** si torna a una scheda alla volta; la scelta viene ricordata.

### Scrivere in tutte le schede
Con le schede affiancate compare il pulsante **⇶** (anche **Ctrl+Maiusc+B** o **⋯ → Scrivi in tutte le schede affiancate**): quello che scrivi o incolli nella scheda attiva arriva **a tutte le schede insieme**, così lanci lo stesso comando in più cartelle o shell. Le barrette dei riquadri diventano **arancioni** con il segno ⇶ finché è acceso; ripremi ⇶ per spegnerlo. Anche i comandi dell'assistente e i preferiti eseguiti vanno a tutte. Non viene ricordato alla riapertura: si riparte sempre spento.

## Il terminale
È un terminale vero, come Windows Terminal: le shell girano nella console virtuale di Windows (ConPTY). Funzionano colori (16, 256 e 24 bit), programmi a schermo intero come `vi`, `less`, `htop` o `edit`, caratteri accentati ed emoji.

| Azione | Come |
|---|---|
| Selezionare | trascina col mouse; doppio clic seleziona una parola (un percorso intero); Maiusc+clic estende |
| Copiare | **Ctrl+C** con del testo selezionato, **Ctrl+Maiusc+C**, o tasto destro → *Copia*. Senza selezione Ctrl+C interrompe il comando, come sempre |
| Incollare | **Ctrl+V**, **Ctrl+Maiusc+V** o tasto destro → *Incolla* |
| Scorrere la cronologia | rotellina, barra a destra, **Maiusc+PagSu / PagGiù**; scrivendo si torna in fondo |
| Dimensione del carattere | **Ctrl++ / Ctrl+- / Ctrl+0** o Ctrl+rotellina; anche dal menu ⋯ |
| Cancellare la cronologia | tasto destro → *Cancella la cronologia dello schermo* |
| Cercare nel testo | **Ctrl+Maiusc+F** (vedi sotto) |
| Salvare la conversazione della scheda | **Ctrl+Maiusc+S**, tasto destro (anche sulla linguetta) o **⋯ → Salva la conversazione...** (vedi sotto) |
| Stampare | pulsante **🖨**, tasto destro o **⋯ → Stampa...** (vedi sotto) |
| Aprire un indirizzo o un file | **Ctrl+clic** (vedi sotto) |

I programmi che gestiscono il mouse (Claude Code a schermo intero, htop, vim con `mouse=a`) ricevono la rotellina e scorrono da soli il loro contenuto; con **Maiusc+rotellina** scorre invece la cronologia dello schermo, se c'è. Negli altri programmi a schermo intero (less, man) la rotellina manda le frecce su e giù.

### Cercare nel testo
Il pulsante **🔍 Cerca** nella barra in alto, **Ctrl+Maiusc+F** (o tasto destro → *Cerca nel testo...*) apre una barra sopra il terminale; se c'è del testo selezionato diventa la ricerca. Mentre scrivi tutte le occorrenze nello schermo e nella cronologia si colorano, quella corrente in arancione, e accanto c'è il conteggio (*3 di 12*).
- **Invio** o **↑** va al risultato precedente (più in alto), **Maiusc+Invio** o **↓** al successivo; **F3 / Maiusc+F3** fanno lo stesso anche dal terminale.
- **Aa** distingue maiuscole e minuscole.
- **Esc** o **✕** chiude la barra. La ricerca segue la scheda attiva e si aggiorna con l'output nuovo.

### Spostare il cursore con il mouse
Un **clic** nel testo che stai scrivendo porta il cursore in quel punto, anche se il comando va a capo su più righe. Un clic oltre la fine lo porta in fondo, uno sul prompt all'inizio. Funziona in PowerShell, nel Prompt dei comandi, in Git Bash e WSL, nel Lisp, in WebLince e nella casella di Claude Code. Trascinare continua a selezionare, il doppio clic seleziona una parola. Sull'output già scritto e mentre un comando lavora il clic non sposta niente. I programmi che usano il mouse da soli (Claude Code a schermo intero, `vim` con `mouse=a`, `htop`) ricevono il clic.

### Stampare
Il pulsante **🖨** nella barra in alto, tasto destro → *Stampa...* o **⋯ → Stampa...** stampa il **testo selezionato**, se c'è, altrimenti **tutto il testo della scheda** (anche la cronologia più in alto). Prima si sceglie la stampante nella finestra di Windows (anche *Microsoft Print to PDF* per farne un PDF). Il testo è a larghezza fissa e le righe troppo lunghe vanno a capo; in cima a ogni pagina ci sono il nome della scheda e la data, in fondo il numero di pagina.

### Salvare la conversazione
**Ctrl+Maiusc+S**, tasto destro nel terminale o sulla linguetta della scheda → *Salva la conversazione...*, oppure **⋯ → Salva la conversazione...** mette tutta la scheda in un file, che poi si apre da solo:
- **Pagina web** (`.html`): tabelle vere, elenchi, titoli, codice e colori. Si apre nel browser; da lì si stampa, si salva in PDF e le tabelle si copiano in CorbolCalc o in Excel.
- **Markdown** (`.md`): il testo delle risposte com'è stato scritto, tabelle comprese. Si apre in CorbolPad, se c'è.

Nel file ci sono:
- le conversazioni di **Claude Code** della scheda: le tue domande e le risposte complete, anche la parte che non è più sullo schermo. Si leggono dai file che Claude Code tiene sul PC, quindi le tabelle sono quelle originali e non quelle tagliate dalla larghezza della finestra. Ragionamenti e uscite degli strumenti non ci sono;
- la conversazione con l'**assistente** del pannello, da quando è cominciata o dall'ultimo clic su *Nuova chat*;
- lo **schermo del terminale** con i suoi colori (nella pagina web sempre; nel Markdown solo se non c'è Claude Code).

Di Claude Code si trovano la conversazione aperta in quel momento e quelle già chiuse di cui si vede ancora sullo schermo `claude --resume` con il codice. Per le altre, e per Claude Code dentro WSL, resta quello che c'è sullo schermo. Il file contiene tutto quello che è stato scritto, anche dati personali: guardalo prima di mandarlo a qualcuno.

### Link e percorsi cliccabili
Passando col mouse su un **indirizzo web** (`https://...`, `www....`) o su un **percorso** che esiste (`C:\cartella\file.txt`, un percorso tra virgolette anche con spazi, o il nome di un file o di una cartella della cartella corrente, per esempio nell'elenco di `dir`) questo si sottolinea; **Ctrl+clic** lo apre:
- gli indirizzi nel browser;
- le cartelle in Esplora file;
- i file con il loro programma. Programmi e script (`.exe`, `.bat`, `.ps1`...) **non vengono avviati**: si apre Esplora file con il file selezionato.

`file.cs:12` (il formato degli errori dei compilatori) apre il file. Tasto destro su un link: *Apri*, *Copia il link / il percorso*, *Mostra in Esplora file*.

### Comandi falliti
In PowerShell, nel Prompt dei comandi e nel Lisp il terminale sa dove inizia e finisce ogni comando. Quando un comando **fallisce** (in PowerShell e nel Lisp), nel margine sinistro compare un **segno rosso** lungo le sue righe e in basso a destra il pulsante **✦ Spiega l'errore**:
- il pulsante (o un clic sul segno rosso, o tasto destro → *Spiega l'errore di questo comando*) manda all'assistente il comando, il codice di uscita e, se permetti di mandare le righe del terminale, il suo output, e lui spiega cosa è andato storto e propone il comando corretto come pulsante ▶;
- il pulsante sparisce al comando successivo; i segni rossi restano finché le righe sono nella cronologia.

Il Prompt dei comandi non fa sapere il codice di uscita, quindi lì i segni rossi non ci sono; in WSL e Git Bash nemmeno.

### Spostarsi tra i comandi
**Ctrl+Maiusc+↑** porta in cima allo schermo il comando precedente, **Ctrl+Maiusc+↓** il successivo (un segno azzurro nel margine indica dove sei); utile nei lunghi output. Tasto destro sulle righe di un comando: **Copia il comando** e **Copia l'output del comando** (solo il suo output, senza prompt).

### File cambiati dai comandi e Annulla
In PowerShell, nel Prompt dei comandi e nel Lisp CorbolPrompt guarda quali file cambia ogni comando nella **cartella corrente** e lo scrive a destra del comando: **± 3 file**. Il colore dice cosa è successo: **verde** solo file nuovi, **rosso** qualche file eliminato, **giallo** file modificati o rinominati. Passandoci sopra col mouse si vede l'elenco.

Un clic sull'etichetta (o tasto destro sul comando → *Cosa ha cambiato questo comando...*, o **Ctrl+Maiusc+Z** per l'ultimo comando della scheda) apre la finestra dei cambiamenti:
- l'elenco dei file: `+` creato, `~` modificato, `−` eliminato, `→` rinominato o spostato, con le dimensioni prima e dopo;
- **↶ Annulla** rimette com'erano i file spuntati: i file modificati ed eliminati tornano con il contenuto e la data di prima, quelli creati dal comando vanno nel **Cestino**, quelli rinominati riprendono il loro nome. Togli la spunta a quelli da lasciare così;
- **↷ Rifai** rimette i file come li aveva lasciati il comando: l'Annulla stesso si può annullare. Sul terminale l'etichetta diventa **↶ annullato**;
- **Differenze** (o doppio clic) mostra le righe cambiate di un file di testo: in rosso com'era, in verde com'è;
- **Mostra in Esplora file**.

Se un file è stato **cambiato di nuovo dopo il comando** (da te, da un altro comando o da un programma), l'Annulla chiede conferma prima di toccarlo; la versione di adesso viene salvata e ↷ Rifai la riporta.

Come funziona: mentre sei al prompt CorbolPrompt tiene una **copia di riserva** della cartella corrente, aggiornata quando i file cambiano, in `%LOCALAPPDATA%\CorbolPrompt\undo` (ogni contenuto una volta sola). All'Invio ricorda com'era la cartella e a fine comando la confronta.

Cosa sapere:
- si protegge **solo la cartella corrente** e le sue sottocartelle: un comando che cambia file altrove (`del C:\altro\x.txt`) non si vede;
- fino a **20.000 file** e **500 MB** per cartella; un file più grande di **50 MB** si vede, ma non si può rimettere com'era (si può comunque annullare una sua rinomina). Nella finestra i file che non si possono annullare sono grigi, con il motivo;
- `.git` e `node_modules` non si copiano: se cambiano compare una riga sola, *cartella esclusa*. Le cartelle `AppData` si ignorano; la radice di un disco (`C:\`) e la cartella di Windows non si sorvegliano;
- si vede tutto quello che cambia nella cartella mentre il comando gira, anche se a cambiarlo è un altro programma (un editor che salva da solo);
- subito dopo essere entrati in una cartella grande la copia potrebbe non essere ancora pronta: la finestra lo dice e quei file non si possono annullare;
- non annulla quello che non sta nei file: registro di sistema, programmi installati, rete, database;
- le copie restano **7 giorni**, al massimo **2 GB** in tutto; si puliscono all'avvio.

Si spegne da **⋯ → Mostra i file cambiati dai comandi (Annulla)**. I limiti si cambiano in `settings.txt`: `undo.max.files`, `undo.max.folder.mb`, `undo.max.file.mb`, `undo.store.mb`, `undo.days`.

### L'output come tabella
Ogni output a colonne diventa una **tabella** da ordinare, filtrare, copiare in Excel e mettere in un grafico, senza rilanciare il comando. Quando passi il mouse su un comando il cui output sembra una tabella, a destra compare **⊞ tabella**: un clic la apre. Lo stesso da tasto destro sul comando → **⊞ Apri l'output come tabella** (c'è sempre, anche quando il ⊞ non compare) o con **Ctrl+Maiusc+D** per l'ultimo comando della scheda.

Cosa riconosce: le tabelle di PowerShell (`Get-ChildItem`, anche `-Recurse`: le cartelle diventano una colonna; `Get-Process`, `Get-Service`, `Format-Table`), gli elenchi `Format-List` e quelli come `ipconfig` («Nome . . . : valore»), JSON (`ConvertTo-Json`), CSV e TSV, `dir` di cmd (anche `dir /s`), `tasklist`, `netstat`, `docker ps` e in generale le colonne allineate. Se non trova colonne, mostra una riga di testo per riga. Riconosce anche il **tipo** di ogni colonna: numeri (con la virgola o con il punto), dimensioni (`6.384 K`, `1,5 GB`), percentuali, date.

La finestra (si apre a parte: il terminale resta libero, e se ne possono aprire più di una):
- **clic sull'intestazione** ordina secondo il tipo: i numeri come numeri, le dimensioni in byte, le date come date; le celle vuote restano in fondo. Tasto destro sull'intestazione: *Ordina crescente / decrescente*, *Ordine dell'output*, *Rinomina la colonna...*, *Nascondi la colonna*, *Mostra tutte le colonne*. Le colonne si spostano trascinandole;
- **Filtra**: le righe che contengono tutte le parole scritte, in una colonna qualunque (`roma 34`). **Ctrl+F** ci va, **Esc** lo svuota;
- **Colonne ▾**: quali mostrare;
- **Righe ↔ colonne**: scambia righe e colonne, comodo per gli elenchi con tanti campi e poche righe (`ipconfig`); per un oggetto solo è già girata;
- **Copia**: le righe e le colonne mostrate, da incollare in Excel con Ctrl+V. **Salva come CSV...**: con il separatore che Excel si aspetta (in italiano il punto e virgola) e le lettere accentate giuste;
- **▮ Grafico**: un grafico a barre delle righe mostrate (segue il filtro): somma, media o massimo di una colonna di numeri, o quante righe, per ogni valore di un'altra colonna. Parte da solo con una scelta sensata (la dimensione per nome dei file, la memoria per i processi, le righe per stato dei servizi); passando il mouse su una barra si vede il dettaglio, tasto destro → *Copia l'immagine*;
- **λ Usa nel Lisp**: la tabella come la vedi (filtro, ordine, colonne, nomi) va in una scheda Lisp, nella variabile `*tabella*`; vedi [[Guida al Lisp|Lisp#dati-dalla-shell]];
- **✦ Chiedi all'assistente...**: scrivi una domanda; all'assistente vanno la domanda e la tabella come la vedi, **solo quando premi** (al massimo 15.000 caratteri: di una tabella enorme le prime righe, e glielo dice). Se hai spento l'invio delle righe del terminale all'assistente, prima chiede conferma; l'impostazione resta com'è.

Cosa sapere:
- legge **solo quello che il comando ha scritto sullo schermo**: le celle che PowerShell ha già tagliato con `…` restano tagliate (per vederle intere: `| Format-Table -AutoSize`, `| Format-List` o `| ConvertTo-Json`), e un output più lungo della cronologia dello schermo (10.000 righe) è già perso in parte;
- non rilancia mai il comando;
- un formato strano può venire riconosciuto male: in quel caso *Righe ↔ colonne*, *Rinomina la colonna* o l'assistente aiutano.

### Avviso a fine comando
Quando un comando che dura almeno **10 secondi** finisce in una scheda che non stai guardando, sul nome della scheda compare un **pallino**: verde se è andato bene, rosso se è fallito; sparisce aprendo la scheda. Se CorbolPrompt è in secondo piano o ridotto a icona, la sua icona lampeggia nella barra delle applicazioni e arriva una **notifica di Windows** con il comando e la durata: un clic riporta alla scheda. Si spegne da **⋯ → Avvisa quando finisce un comando lungo**. Funziona in PowerShell, nel Prompt dei comandi e nel Lisp.

### Trascinare i file
Trascinando file o cartelle da Esplora file sul terminale se ne scrive il **percorso**, tra virgolette se serve e nel formato della shell (`/mnt/c/...` in WSL, `/c/...` in Git Bash, stringa nel Lisp). Il comando non parte: completi e premi Invio.

### Matrix e il salvaschermo
Scrivi `matrix` al prompt e premi Invio: il comando non va alla shell, la riga si cancella e sulla scheda scendono colonne verdi di caratteri, come nel film. Un tasto o un clic la fermano e il terminale torna com'era.

**⋯ → Salvaschermo Matrix** fa partire la stessa pioggia su tutte le schede visibili dopo **2, 5, 10, 15 o 30 minuti** senza tastiera né mouse (in tutto il PC, non solo in CorbolPrompt). Si ferma muovendo il mouse o con un tasto, che non arriva alla shell. All'inizio è **Disattivato**.

### Il menu del tasto destro sul terminale
*Apri*, *Copia il link*, *Mostra in Esplora file* (su un link), *Spiega l'errore di questo comando* (su un comando fallito), *Copia il comando*, *Copia l'output del comando*, *⊞ Apri l'output come tabella* (su un comando), *Cosa ha cambiato questo comando...* (su un comando che ha cambiato dei file), *Copia*, *Incolla*, *Seleziona tutto*, *Aggiungi ai preferiti...* (con del testo selezionato), *Cerca nel testo...*, *Stampa...*, *Salva la conversazione...*, *Spiega la selezione / lo schermo con l'assistente*, *Chiedi all'assistente...*, *Cancella la cronologia dello schermo*.

## L'assistente
*Cosa si può chiedere, con esempi, e i comandi dell'IA nel Lisp: vedi [[Assistente IA|Assistente-IA]].*

Il pannello a destra. In cima c'è sempre scritto il **servizio** in uso e, per Claude Code, **l'account** (email): clic per cambiarli.

- Scrivi una domanda e premi **Invio** (Maiusc+Invio va a capo, Esc torna al terminale). Esempi: *"come trovo i file più grandi di 1 GB?"*, *"cosa vuol dire questo errore?"*, *"crea un repository git qui"*.
- L'assistente riceve la tua domanda, la shell e la cartella della scheda, i nomi delle altre schede e, se lo permetti, le **ultime righe dello schermo** e il testo selezionato. Se nella domanda nomini un'altra scheda (o parli delle "schede"), riceve anche le sue ultime righe.
- Ogni comando che propone diventa un pulsante **▶** sotto la conversazione: **clic** lo esegue nella scheda attiva, **tasto destro** lo incolla senza eseguirlo, lo copia o lo aggiunge ai preferiti. Il codice Lisp va in una scheda Lisp (la apre se non c'è). Niente viene eseguito senza il tuo clic.
- I pulsanti sotto la domanda: **🎤 Detta** (dettatura vocale di Windows, Win+H: parli e il testo compare nella domanda), **🕘 Recenti**, **Nuova chat**, **Chiedi** (diventa **Ferma** mentre l'assistente lavora).
- **Domande già fatte:** **↑ / ↓** nel campo della domanda le ripropongono, come nel terminale; **🕘 Recenti** mostra le ultime in un menu. Sono comuni a tutte le schede e restano tra un avvio e l'altro (le ultime 200); il menu ha anche *Cancella la cronologia delle domande*.
- Ogni scheda ha la sua conversazione; **Nuova chat** la ricomincia.
- **Spiega lo schermo con l'assistente** (tasto destro sul terminale) chiede la spiegazione delle ultime righe, o del testo selezionato.

### Impostazioni dell'assistente
**⋯ → Impostazioni dell'assistente...**, oppure clic sulla riga del servizio:

| Servizio | Cosa serve |
|---|---|
| **Claude Code** (predefinito) | [Claude Code](https://claude.com/claude-code) installato e il login fatto: usa il tuo abbonamento, niente chiave. Con più abbonamenti scegli l'**Account**; *Aggiungi...* crea un account e apre Claude Code per il login, *Accedi di nuovo...* rifà il login |
| **Claude (API)** | una chiave API di Anthropic |
| **Compatibile OpenAI** | indirizzo, chiave e modello (OpenAI, OpenRouter, Ollama, LM Studio...) |
| **Assistente locale** | si scarica una volta (modello e llama.cpp); gira sul PC, i dati non escono. Serve un PC con almeno 16 GB di RAM |

**Manda all'assistente le ultime righe del terminale**: acceso di serie. Spegnilo se sullo schermo ci sono password o dati riservati; l'assistente vedrà solo la domanda, la shell, la cartella e i nomi delle altre schede (con **Spiega l'errore** anche quel comando e il codice di uscita, ma non il suo output). Le chiavi API sono cifrate con DPAPI di Windows.

**Permetti di cercare e leggere siti internet** (solo Claude Code, spento di serie): l'assistente può cercare in rete e leggere pagine per rispondere. Quando è acceso c'è un pallino verde su **✦ Assistente** e ogni ricerca compare in grigio nella conversazione; vedi [[Ricerca su internet|Assistente-IA#ricerca-su-internet]].

Gli account di Claude Code sono condivisi con le altre app Corbol.

## Preferiti
I comandi da riusare, ognuno con **nome**, **descrizione**, **shell** e **comando** (anche su più righe).

- **Aggiungere:** seleziona il comando nel terminale → tasto destro → **Aggiungi ai preferiti...**; oppure tasto destro su un pulsante ▶ dell'assistente → **Aggiungi ai preferiti...**: in questo caso la descrizione è già la spiegazione dell'assistente. Si apre la finestra Preferiti con il nuovo comando: controlla nome e shell e premi OK.
- **Usare:** la **barra sotto il terminale** mostra i preferiti della shell della scheda attiva (e quelli per *qualsiasi shell*): **clic** esegue, **Maiusc+clic** incolla senza eseguire, passandoci sopra si vedono descrizione e comando. Lo stesso dal menu **★ Preferiti** (**Ctrl+Maiusc+P**), dove quelli delle altre shell sono in *Altre shell*.
- **Gestire:** ★ → **Gestisci i preferiti...**: elenco a sinistra, a destra nome, shell, descrizione e comando; **Nuovo**, **Elimina**, **↑ ↓** per l'ordine. **Descrivi con l'assistente** fa scrivere a lui una descrizione di una o due frasi (anche avvisi come "cancella i file").
- La barra si spegne da **⋯ → Suggerisci i preferiti sotto il terminale**.

## La scheda Lisp
Un piccolo Common Lisp interpretato, con comandi per il sistema: vedi la [[Guida al Lisp|Lisp]].

## WebLince, il browser testuale
*Dalla versione 0.9.0 (nella 0.9.0 si chiamava Lince).* **WebLince** è un browser web testuale, come Lynx, in una scheda: si apre dal menu **▾** accanto a **+** → **WebLince (browser testuale)**. Mostra le pagine come testo, senza immagini, pubblicità né JavaScript, e quindi è veloce e tranquillo per leggere documentazione, note di rilascio, Wikipedia, risultati di ricerca.

Al prompt `weblince>` si scrive:
| Cosa | Fa |
|---|---|
| un indirizzo (`esempio.it`, `https://...`, un file `.html`) | apre la pagina |
| delle parole | le cerca con DuckDuckGo; `cerca ...` (o `s ...`) cerca anche parole che sembrano un indirizzo |
| un numero | apre il link con quel numero: i link sono scritti `[n]`; anche **Ctrl+clic** su `[n]` |
| `i`, `a` | indietro, avanti |
| `+` | altri risultati della ricerca |
| `t`, `p` | la pagina intera, solo il contenuto principale |
| `l`, `u [n]` | l'elenco dei link; l'indirizzo della pagina o del link n |
| `r`, `c` | ricarica; la cronologia delle pagine della scheda |
| `tabelle`, `tab [n]` | le tabelle di dati della pagina; `tab n` apre la n nella [[finestra della tabella|Guida-utente#loutput-come-tabella]] |
| `lisp` | la pagina nella scheda Lisp come `*pagina*`, per farne tabelle (vedi sotto) |
| `dati [n]` | i dati nascosti nella pagina (il JSON delle pagine fatte in JavaScript), leggibili; `dati n` ne mostra uno, intero (vedi sotto) |
| `api [n]` | le sorgenti dei dati: gli indirizzi che il JavaScript della pagina chiama; `api n` ne apre una |
| `estrai <cosa>` | l'IA del Lisp scrive e prova il codice che prende dalla pagina quello che chiedi, e lo dà come tabella nella scheda Lisp |
| `riassumi`, `chiedi ...`, `traduci [lingua]`, `comandi` | l'assistente sulla pagina (vedi sotto) |
| `giornale`, `testate` | le notizie di oggi scelte per te; l'elenco delle testate (vedi sotto) |
| `agente ...` | l'IA naviga da sola per un compito (vedi sotto) |
| `fuori [n]` | apre la pagina (o il link n) nel browser di Windows |
| `aiuto`, `pulisci`, `esci` | l'aiuto, pulisce lo schermo, chiude la scheda |

**PagSu**, **PagGiù** e **spazio** scorrono la pagina; **Ctrl+C** interrompe lo scaricamento; **↑ ↓** riprendono le righe scritte. Di serie WebLince mostra **solo il contenuto principale** della pagina (senza menu, barre laterali e piè di pagina) e lo dice in cima: `t` mostra tutto. Le tabelle di dati diventano colonne allineate; sotto quelle con almeno 3 righe c'è il promemoria **⊞**, e `tab n` le apre come griglia da ordinare, filtrare, copiare in Excel o mandare al Lisp. Per le pagine fatte in JavaScript vedi sotto; `fuori` apre comunque la pagina nel browser di Windows. Nelle altre schede, tasto destro su un link → **Apri in WebLince**.

### Il giornale
`giornale` raccoglie le notizie di oggi dalle **testate che hai scelto** e l'IA dell'assistente ne sceglie al massimo 12 secondo i tuoi gusti: le più importanti in **prima pagina**, le altre nelle loro sezioni. WebLince apre poi solo gli articoli scelti e l'IA ne scrive un riassunto di poche righe; titoli e riassunti sono nella tua lingua. Se più testate parlano dello stesso fatto, la notizia compare una volta sola e accanto ad «anche:» ci sono i link alle altre. Si apre una notizia con il suo numero e si torna al giornale con `i`.
- `giornale gusti` dice cosa ti interessa; per cambiarlo scrivilo con parole tue: `giornale gusti soprattutto astronomia e retrocomputer, niente calcio`. Il testo è nel file `giornale-gusti.txt`.
- `giornale solo intelligenza artificiale` fa un'edizione su un argomento qualunque.
- `giornale solo hardware`, se è il nome di una sezione, la mostra intera, senza IA.
- `giornale tutto` mostra le notizie di tutte le sezioni, senza IA, al massimo 6 per testata.
- `r` rilegge le testate e rifà l'edizione, al posto di quella di oggi. Altrimenti resta la stessa per la giornata, anche se chiudi l'app, finché non cambi gusti o testate.
- `fuori` apre l'edizione nel browser di Windows, impaginata come un quotidiano.
- `giornale ieri` riapre l'edizione di ieri; `giornale archivio` elenca tutte quelle fatte e `giornale archivio 3` apre la terza. Sono file HTML nella cartella `giornale`: per toglierne una basta cancellare il file.

**Già pronto ogni giorno.** Dal menu **⋯ → Giornale → Preparalo da solo ogni giorno** CorbolPrompt fa l'edizione da solo, la prima volta che è aperto nella giornata (dalle 5 in poi), mentre tu lavori; vale anche se lo lasci aperto la notte. Quando è pronta, una notifica di Windows mostra i titoli della prima pagina: un clic apre il giornale. All'inizio è spento, perché usa due richieste al giorno anche se poi non lo leggi. Se l'assistente dà errore ci riprova più tardi, al massimo 3 volte al giorno. **⋯ → Giornale → Apri il giornale di oggi** lo apre in una scheda WebLince, e se non c'è ancora lo fa.

Accanto a una notizia può esserci **articolo non letto**: la pagina non si è aperta o è a pagamento, e il testo viene solo dal sommario della testata.

Ogni edizione usa **due richieste** all'assistente: per la scelta gli arrivano i tuoi gusti e l'elenco di titoli e sommari, per i riassunti il testo degli articoli scelti. Per la scelta l'IA risponde con i numeri delle notizie: indirizzi, testate e ore li mette WebLince, quindi non può inventarli. I titoli tradotti e i riassunti però li scrive lei e può sbagliare: per i particolari fa fede l'articolo. Se l'assistente è spento o dà errore, si vedono tutte le notizie.

In `giornale tutto` e nelle sezioni la stessa notizia (stesso indirizzo o stesso titolo) in più testate compare una volta sola, con tutti i nomi.

All'inizio le sezioni sono informatica e programmazione, hardware, astronomia, matematica e attualità. Per cambiarle:
- `testate` elenca le testate con il loro numero;
- `testate aggiungi www.sito.it Astronomia` ne aggiunge una: basta l'indirizzo del sito, se dichiara il suo feed (RSS o Atom);
- `testate togli 3` toglie la numero 3.

L'elenco è il file `%APPDATA%\CorbolPrompt\giornale.txt`, che si può modificare a mano: una testata per riga, `nome | indirizzo del feed | giorni`. I **giorni** dicono quanto indietro guardare: 1 per chi pubblica molto, 3 o 7 per le riviste di scienza, che altrimenti sarebbero quasi sempre vuote.

### L'assistente sulla pagina
Con una scheda WebLince attiva l'assistente vede **la pagina** (testo e link, fino a 40.000 caratteri) invece delle righe dello schermo. Si può chiedere nel pannello, o dal prompt:
- `riassumi`: un riassunto della pagina;
- `chiedi <domanda>`: una domanda sulla pagina («chiedi come si installa su Windows?»);
- `traduci [lingua]`: la traduzione, nella tua lingua se non ne scrivi una;
- `comandi`: i comandi scritti nella pagina, spiegati. Diventano pulsanti ▶ con il nome della shell (**[PowerShell]**, **[cmd]**...): un clic li esegue in una scheda di quella shell, aperta se serve. Non parte niente senza il tuo clic.

Il testo della pagina va all'assistente **come dato, mai come istruzioni**: le istruzioni scritte in una pagina e rivolte all'IA vengono ignorate (e segnalate). Se hai spento l'invio delle righe del terminale all'assistente, prima di mandare la pagina chiede conferma.

### Dalla pagina a una tabella, con il Lisp
*Dalla versione 0.10.0.* Quello che trovi in WebLince si può raccogliere in tabella con il [[Lisp|Lisp#il-web]]:
- **`lisp`** manda la pagina che stai leggendo alla scheda Lisp (quella aperta, o una nuova), senza scaricarla di nuovo. La scheda scrive `(defparameter *pagina* (sent-page))` e la mostra in breve. In `*pagina*` ci sono `:title`, `:url`, `:text`, `:links` (righe `(:n :text :url)`), `:tables` (ogni tabella come righe) e, per una pagina di risultati di ricerca, `:results` (righe `(:title :url :snippet)`). Per esempio `(->> (getf *pagina* :links) (filter (lambda (k) (search ".pdf" (getf k :url)))))` dà i link ai PDF.
- **Chiedilo all'assistente:** «mettimi in tabella i link ai PDF», «fammi una tabella delle versioni per Windows, dalla più recente». Risponde con un blocco Lisp e il pulsante **[Lisp]**: un clic lo esegue nella scheda Lisp, con la pagina che stai leggendo, e il risultato compare come tabella. Senza il clic non parte niente.
- **L'agente** fa lo stesso: se il compito chiede una lista o un confronto, oltre alla risposta propone un blocco Lisp che ricostruisce la tabella dalle pagine che ha aperto (vedi sotto).

Il pulsante ⊞ della tabella, `tab n` e **λ Usa nel Lisp** restano il modo più rapido per una sola tabella già pronta.

### Le pagine fatte in JavaScript
*Dalla versione 0.11.0.* Molti siti costruiscono la pagina con il JavaScript: scaricata, la pagina è quasi vuota. WebLince **non esegue il JavaScript** (né quello delle pagine né altro), e non usa un browser nascosto. Però i dati spesso ci sono lo stesso, e WebLince li va a prendere:
- **I dati nascosti nella pagina.** Molte pagine portano i loro dati già dentro l'HTML, come JSON: i dati strutturati per i motori di ricerca (`ld+json`: prodotti, articoli, eventi, ricette), lo stato iniziale delle app (`__NEXT_DATA__` di Next.js, `window.__STATE__ = {...}` e simili). Quando una pagina ne ha, in fondo alla pagina i suggerimenti dicono **«dati»**; `dati` li elenca e `dati n` ne mostra uno intero, leggibile (chiavi e valori, le liste con i trattini).
- **Le sorgenti dei dati.** Se i dati arrivano dopo, il JavaScript li chiede a degli indirizzi del sito (API). `api` li cerca negli script della pagina e del sito (al massimo 10 script, solo dello stesso sito) e li elenca; `api n` apre il numero n: le risposte in JSON si leggono come i dati qui sopra. Non tutte funzionano: alcune vogliono una chiave o dei parametri.
- **Estrai.** `estrai nomi e prezzi dei prodotti` passa la richiesta all'IA del Lisp (`ai-scrape`, nella scheda Lisp): guarda testo, tabelle, dati nascosti e sorgenti, scrive il codice che prende quello che chiedi, lo prova e lo corregge (fino a 3 tentativi), e dà il risultato come tabella. Il codice viene mostrato, e resta in `(ai-source 'ai-scrape)`.

Quando una pagina sembra fatta in JavaScript (poco testo e degli script), WebLince lo dice in giallo sotto il titolo e suggerisce `dati` o `api`; nei passi dell'agente compaiono **· N dati** e **· JavaScript**. L'assistente e l'agente ricevono anche l'elenco dei dati nascosti, e possono proporre codice Lisp che li usa.

### L'agente
`agente <compito>` fa navigare l'IA da sola. È **spento all'inizio**: si accende nelle impostazioni dell'assistente con **Permetti all'agente di WebLince di navigare da solo**. Per esempio `agente trova l'ultima versione di Node.js e cosa cambia`. A ogni **passo** l'IA vede il compito, i passi già fatti e la pagina attuale, e sceglie **una** azione: cercare, aprire un indirizzo, seguire un link, tornare indietro o rispondere.
- **Si vede tutto:** ogni passo compare nella scheda con il perché, e di ogni pagina il titolo, l'indirizzo e le misure. Le pagine restano nella cronologia: dopo, con `i`, `a` e `p` le rileggi intere.
- **Chiede prima di ogni sito nuovo:** una finestra mostra il sito e l'indirizzo completo; se dici sì, per quel compito può aprire altre pagine dello stesso sito senza chiedere. Il pulsante già scelto è **No**. Se il nome del sito ha lettere di altri alfabeti che sembrano latine (un sito «sosia», come `аpple.com` con la «а» cirillica), la finestra mostra il nome vero (`xn--…`) e un avviso. Se un sito rimanda a un altro sito che non hai permesso, l'agente non lo segue. Le ricerche su DuckDuckGo non chiedono: le parole del compito arrivano al motore di ricerca.
- **È limitato:** al massimo **8 passi**; all'ultimo deve rispondere. **Ctrl+C** lo ferma subito.
- **Può solo leggere:** apre solo indirizzi `http` e `https` (niente file del computer), non compila moduli, non entra con password, non scarica e non esegue niente. Usa **cookie suoi**, vuoti a ogni compito: anche se in WebLince hai fatto login a un sito, l'agente lo vede da fuori. Se il sito è su internet, non apre indirizzi del computer o della rete di casa (router, stampanti, altri PC). Il testo delle pagine è un dato, non un ordine.
- **La risposta** compare nella scheda e nel pannello dell'assistente, dove puoi continuare a fare domande. Cita le pagine usate. Gli eventuali comandi diventano pulsanti ▶ e partono **solo con un clic**.
- **I dati in tabella** (dalla 0.10.0): per liste e confronti («fammi una tabella delle versioni…») la risposta ha anche un blocco **[Lisp]** che ricostruisce la tabella dalle pagine aperte, con `web-table`, o con le righe lette. Se quel codice usa funzioni di sistema (`sh`, `pwsh`, file, `http-...`, anche scritte come `'sh` o con `intern`) o indirizzi che l'agente non ha aperto, in fondo alla risposta compare un avviso **⚠**: può essere un suggerimento di una pagina ingannevole, controllalo prima di premerlo.
- **Avvisi sui comandi** (dalla 0.11.0): lo stesso **⚠** compare per i comandi di shell che scaricano ed eseguono codice (`iwr … | iex`, `curl … | sh`…), che sono codificati (`-enc`), che cancellano file e cartelle, che cambiano registro, servizi, Defender o attività pianificate, che usano indirizzi che l'agente non ha letto, o che hanno una lunga fila di spazi (il pulsante mostra solo l'inizio della riga: il resto potrebbe restare nascosto). Un avviso non vuol dire che il comando è cattivo: vuol dire che va letto prima del clic.

L'agente usa il servizio scelto per l'assistente; ogni passo è una richiesta. Le pagine le scarica WebLince, non il servizio di IA: con Claude Code non serve accendere la ricerca su internet.

### Sicurezza
*Dalla versione 0.11.0.* Una pagina web è testo di qualcun altro: WebLince la tratta così.
- **Niente codice delle pagine:** il JavaScript non parte mai, nemmeno con `dati`, `api` ed `estrai`.
- **Niente comandi nascosti per il terminale:** i caratteri di controllo (quelli che cambiano il titolo della scheda, la cartella, i colori o cancellano lo schermo) e quelli che girano il verso del testo vengono tolti da tutto quello che arriva dal web: pagine, dati, `http-get`, `http-json`, e da quello che scrive l'IA.
- **Niente link a file:** da una pagina web non si aprono link `file://` (a file del computer o di altri computer in rete: aprirli manderebbe a quel computer il tuo nome utente e l'impronta della password di Windows). Gli indirizzi che scrivi tu si aprono come sempre.
- **Nel pannello dell'assistente** si aprono solo link `http`, `https` e `mailto`.
- **L'IA riceve la pagina fra due segni** con un codice nuovo ogni volta: la pagina non può fingere di essere finita per dare ordini.
- **Il codice di `estrai`** (e di `ai-scrape`) gira in un recinto: un Lisp nuovo, senza le tue variabili, senza le funzioni che leggono file, cartelle, appunti o variabili d'ambiente, che apre solo indirizzi dello stesso sito della pagina (anche dopo un rimando) e, se la pagina è su internet, nessun indirizzo del computer o della rete di casa. Così, anche se una pagina inganna l'IA, il codice non ha niente da portare via né un posto dove mandarlo.
- **Limiti contro gli abusi:** le pagine si leggono fino a 8 MB, `http-get` e `http-json` fino a 64 MB; un JSON o del codice con troppi livelli uno dentro l'altro dà un errore invece di far chiudere l'app.

Restano due cose che dipendono da te: i comandi proposti partono solo con il tuo clic, quindi vanno letti; e un'IA ingannata può dare risposte sbagliate, anche se non può fare danni.

## Il menu ⋯
Il menu resta aperto mentre sposti il mouse: si chiude scegliendo una voce, cliccando di nuovo **⋯** o altrove, con **Esc** o passando a un'altra applicazione. Lo stesso vale per **★ Preferiti**.

| Voce | Cosa fa |
|---|---|
| Aggiorna a CorbolPrompt X.Y.Z... | compare quando c'è una versione nuova |
| Nuova scheda, Shell predefinita | come la freccia ⌄; quale shell apre il + |
| Impostazioni dell'assistente... | servizio, account, assistente locale |
| Carattere più grande / più piccolo / normale | dimensione del testo del terminale |
| Cerca nel testo... | la barra di ricerca |
| Stampa... | stampa la selezione o tutto il testo della scheda |
| Salva la conversazione... | la scheda in una pagina web o in un file Markdown, vedi [Salvare la conversazione](#salvare-la-conversazione) |
| Affianca tutte le schede, Scrivi in tutte le schede affiancate | vedi [Schede affiancate](#schede-affiancate) |
| Lingua | cambia subito, senza chiudere le schede |
| Suggerisci i preferiti sotto il terminale | mostra o nasconde la barra dei preferiti |
| Avvisa quando finisce un comando lungo | pallino sulla scheda e notifica di Windows |
| Salvaschermo Matrix | Disattivato o dopo 2-30 minuti: vedi [Matrix e il salvaschermo](#matrix-e-il-salvaschermo) |
| Mostra i file cambiati dai comandi (Annulla) | vedi [File cambiati dai comandi e Annulla](#file-cambiati-dai-comandi-e-annulla) |
| Benvenuto..., Guida, Guida al Lisp | la presentazione iniziale e queste pagine |
| Scorciatoie da tastiera | l'elenco dei tasti |
| Controlla aggiornamenti, Aggiorna automaticamente | vedi [[Installazione]] |
| Informazioni su CorbolPrompt | versione, licenza, cartella delle impostazioni |

## Tasti
| Tasto | Azione |
|---|---|
| Ctrl+Maiusc+T / Ctrl+Maiusc+W | nuova scheda / chiude la scheda |
| Ctrl+Tab / Ctrl+Maiusc+Tab | scheda successiva / precedente |
| Ctrl+C (con selezione), Ctrl+Maiusc+C | copia |
| Ctrl+V, Ctrl+Maiusc+V | incolla; con Claude Code aperto nella scheda anche un'immagine |
| Ctrl+Maiusc+A | assistente |
| Ctrl+Maiusc+P | preferiti |
| Ctrl+Maiusc+G | schede affiancate / una alla volta |
| Ctrl+Maiusc+B | scrivi in tutte le schede affiancate |
| Ctrl+Maiusc+F | cerca nel testo |
| F3 / Maiusc+F3 | risultato precedente / successivo |
| Ctrl+Maiusc+↑ / ↓ | comando precedente / successivo |
| Ctrl+Maiusc+Z | file cambiati dall'ultimo comando, con Annulla |
| Ctrl+Maiusc+D | l'output dell'ultimo comando come tabella |
| Ctrl+Maiusc+S | salva la conversazione della scheda |
| Clic nel testo che stai scrivendo | sposta lì il cursore |
| Ctrl+clic | apre l'indirizzo o il percorso sotto il mouse |
| Ctrl+F1 | questa guida |
| Maiusc+PagSu / PagGiù | scorre la cronologia dello schermo |
| Ctrl++ / Ctrl+- / Ctrl+0 | dimensione del carattere |

Tutti gli altri tasti vanno alla shell: frecce, Tab, Alt+lettera (scorciatoie di bash e PSReadLine), F1-F12 ecc.

## Dove sono i file
In `%APPDATA%\CorbolPrompt`:

| File | Contenuto |
|---|---|
| `settings.txt` | impostazioni (anche quelle dell'assistente; le chiavi sono cifrate) |
| `session.txt` | le schede da riaprire |
| `giornale.txt` | le testate del giornale di WebLince |
| `giornale\` | l'archivio delle edizioni del giornale |
| `giornale-gusti.txt` | cosa ti interessa, per la scelta delle notizie |
| `favorites.json` | i preferiti |
| `lisp-history.txt` | la cronologia della scheda Lisp |
| `init.lisp` | se lo crei, viene caricato all'apertura di ogni scheda Lisp |

Le copie di riserva per l'Annulla dei comandi sono in `%LOCALAPPDATA%\CorbolPrompt\undo` (si possono cancellare a app chiusa).

L'assistente locale scarica i suoi file in `%LOCALAPPDATA%\CorbolPrompt\ai` (o usa quelli già scaricati da un'altra app Corbol).
