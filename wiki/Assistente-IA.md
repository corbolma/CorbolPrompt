# Assistente IA

In CorbolPrompt l'IA si usa in tre modi:

| Dove | Come si usa | A cosa serve |
|---|---|---|
| [Il pannello](#il-pannello) | **Ctrl+Maiusc+A**, poi scrivi in italiano normale | chiedere comandi, spiegazioni, script |
| [I clic nel terminale](#i-clic-nel-terminale) | **✦ Spiega l'errore**, tasto destro | farsi spiegare quello che si vede, senza scrivere niente |
| [La scheda Lisp](#i-comandi-dellia-nel-lisp) | `(ask ...)`, `(ask-data ...)`, `(ai-defun ...)`, `(ai-scrape ...)`, `(why)` | usare l'IA dentro un programma, con dati veri |

**Non ci sono comandi speciali da imparare** per il pannello: si scrive una frase. L'IA **non esegue mai niente da sola** nel terminale: propone, e tu premi ▶.

## Cominciare
1. **⋯ → Impostazioni dell'assistente...** e scegli il [servizio](#scegliere-il-servizio). Se usi già Claude Code e hai fatto il login non devi configurare niente.
2. Premi **Ctrl+Maiusc+A** e scrivi, per esempio, *"quali file qui sono più grandi di 100 MB?"*, poi **Invio**.
3. La risposta arriva nel pannello; sotto, ogni comando proposto è un pulsante **▶**. Un clic lo esegue nella scheda attiva.

## Il pannello
### Cosa si può chiedere
| Vuoi... | Scrivi per esempio |
|---|---|
| un comando | *"come trovo i file più grandi di 1 GB?"* · *"quale programma usa la porta 8080?"* |
| capire un errore | *"cosa vuol dire questo errore?"* · *"perché non funziona?"* |
| capire un output | *"riassumi quello che c'è sullo schermo"* · *"quale di questi servizi posso fermare?"* |
| capire un comando | *"cosa fa `robocopy /MIR`? è pericoloso?"* |
| uno script | *"scrivi uno script che rinomina tutte le foto con la data"* |
| usare git | *"crea un repository git qui"* · *"annulla l'ultimo commit senza perdere le modifiche"* |
| tradurre tra shell | *"come si scrive `grep -r` in PowerShell?"* |
| guardare un'altra scheda | *"guarda la scheda server: si è avviato?"* · *"confronta le due schede"* |
| codice Lisp | *"scrivi in Lisp una funzione che conta le parole di un file"* |
| correggere la risposta | *"fallo con cmd"* · *"solo i file .pdf"* · *"spiegamelo più semplice"* |

Le domande successive continuano la conversazione: l'assistente ricorda le ultime 12 battute (6 domande e 6 risposte). Ogni scheda ha la sua; **Nuova chat** la ricomincia.

Per avere risposte migliori: lavora nella scheda e nella cartella giuste (le conosce), **seleziona nel terminale** il testo di cui parli, e di' cosa vuoi ottenere più che come.

### I pulsanti ▶
Sotto la risposta compare un pulsante per ogni comando (al massimo 8). Quelli della risposta precedente vengono sostituiti.

| Azione | Cosa fa |
|---|---|
| **clic** | esegue il comando nella scheda attiva |
| **tasto destro → Incolla senza eseguire** | lo scrive nel terminale: lo modifichi e premi Invio tu |
| **tasto destro → Copia** | lo copia negli appunti |
| **tasto destro → Aggiungi ai preferiti...** | lo salva, con la spiegazione dell'assistente come descrizione |
| **mouse sopra** | mostra il comando intero |

I pulsanti con **[Lisp]** aprono una scheda Lisp, se non c'è già. Se è acceso **Scrivi in tutte le schede affiancate** (⇶), il comando va a tutte.

Prima di premere ▶ **leggi il comando**: l'assistente avverte quando un comando cancella, sovrascrive o cambia impostazioni, ma può sbagliare.

### Ricordare una risposta
*Dalla 0.15.0.* **★ Ricorda...**, sotto ogni risposta, la salva nella [[memoria del Lisp|Lisp#la-memoria]]. Si apre una finestra in cui correggere domanda e risposta:

- scrivi la domanda in modo che si capisca da sola, anche fra un mese: *"perché non funziona?"* da sola non dice niente;
- **Può cambiare** fa valere la risposta solo per i giorni che scegli;
- se la domanda ha già una risposta, la finestra avvisa: salvando la sostituisci.

Poi la ritrovi nella scheda Lisp con `(know "domanda")`, senza IA. Il pannello invece non cerca nella memoria: chiede sempre all'IA. Password e chiavi riconosciute non si salvano.

### Tasti e pulsanti della domanda
| Tasto o pulsante | Cosa fa |
|---|---|
| **Ctrl+Maiusc+A** | mostra o nasconde il pannello |
| **Invio** / **Chiedi** | manda la domanda |
| **Maiusc+Invio** | va a capo |
| **Ferma** | interrompe la risposta |
| **↑ / ↓**, **🕘 Recenti** | le domande già fatte (le ultime 200, comuni a tutte le schede) |
| **🎤 Detta** | dettatura vocale di Windows (Win+H) |
| **Nuova chat** | ricomincia la conversazione della scheda |
| **Esc** | torna al terminale |

## I clic nel terminale
| Azione | Cosa chiede all'assistente |
|---|---|
| pulsante **✦ Spiega l'errore** (in basso a destra), o clic sul **segno rosso** nel margine | perché quel comando è fallito, e il comando corretto |
| tasto destro → **Spiega l'errore di questo comando** | lo stesso, per un comando più in alto |
| tasto destro → **Spiega lo schermo con l'assistente** | cosa è successo nelle ultime righe |
| tasto destro con del testo selezionato → **Spiega la selezione con l'assistente** | cosa vuol dire quel testo |
| tasto destro → **Chiedi all'assistente...** | apre il pannello per scrivere la domanda |
| ★ → Gestisci i preferiti → **Descrivi con l'assistente** | scrive la descrizione di un preferito |

Il segno rosso e **✦ Spiega l'errore** ci sono in PowerShell e nel Lisp; nelle altre shell usa *Spiega lo schermo*.

## I comandi dell'IA nel Lisp
*Dalla versione 0.4.0.* Si scrivono in una scheda **Lisp** (freccia **⌄** accanto al +). **Ctrl+C** interrompe l'attesa.

| Comando | Cosa fa |
|---|---|
| `(ask "domanda")` | risponde con un testo |
| `(ask "domanda" dato)` | lo stesso, su un dato: un testo, una lista, le righe di `ps` |
| `(know "domanda")` | *dalla 0.15.0:* come `ask`, ma la volta dopo risponde il PC, senza spendere token: vedi [[La memoria|Lisp#la-memoria]] |
| `(ask-data "richiesta" :fields '(:a :b))` | risponde con una tabella di **dati** che il programma può usare |
| `(ask-data "richiesta" dato :fields '(:a :b))` | ricava la tabella da un testo, una lista o le righe di `ps` |
| `(ai-defun nome (arg) "cosa fa" :examples (...))` | scrive una funzione e la prova sugli esempi |
| `(ai-scrape "indirizzo" "cosa")` | *dalla 0.11.0:* prende da una pagina web quello che chiedi e lo dà come tabella (anche dalle pagine fatte in JavaScript); il codice gira in un recinto |
| `(ai-source 'nome)` | il codice di una funzione scritta da `ai-defun` (o di `'ai-scrape`) |
| `(why)` | spiega l'ultimo errore della scheda Lisp e lo corregge |

### Fare una domanda
```lisp
(ask "Come si chiama il comando che mostra l'indirizzo IP?")

; su un file
(ask "Riassumi in tre righe" (read-file "note.txt"))

; sull'output di un comando
(ask "Ci sono errori? Quali?" (run "git status"))

; su dati veri del sistema
(ask "Quale di questi processi è il più strano?"
     (take 20 (ps "Get-Process | Select-Object Name, Id, Path")))
```

### Avere dati, non testo
```lisp
; una tabella dal nulla
(ask-data "Le 3 città più popolose d'Italia" :fields '(:citta :abitanti))

; dati ricavati da un testo libero
(ask-data "Estrai le spese"
          "ieri 12 euro di pranzo, lunedì 45 di benzina"
          :fields '(:cosa :euro))

; e poi si lavora come con qualunque tabella
(sum-by :euro *1)
```
`*1` è l'ultimo risultato. Con `:fields` il risultato è sempre una lista di righe con quei campi.

### Farsi scrivere una funzione
```lisp
(ai-defun giorni-tra (a b) "giorni tra due date \"aaaa-mm-gg\" (b meno a)"
  :examples ((giorni-tra "2026-01-01" "2026-01-31") 30
             (giorni-tra "2024-02-01" "2024-03-01") 29))

(giorni-tra "2026-01-01" "2026-12-25")   ; → 358
```
Negli esempi si alternano una chiamata e il risultato atteso. Se un esempio non torna, l'IA riceve l'errore e riprova, fino a 3 volte. Se la funzione usa comandi di sistema (`sh`, `ps`, file...) **non viene provata**, e viene detto: leggila prima di usarla.

Per ritrovarla ogni volta che apri una scheda Lisp, salvala in `init.lisp`:
```lisp
(append-file (concatenate 'string (getenv "APPDATA") "/CorbolPrompt/init.lisp")
             (ai-source 'giorni-tra))
```

### Capire un errore
```lisp
(car 5)     ; errore
(why)       ; spiega la causa e mostra il codice corretto
```

Tutti i dettagli sono nella [[Guida al Lisp|Lisp#lia-nel-linguaggio]].

## Scegliere il servizio
**⋯ → Impostazioni dell'assistente...**, o un clic sulla riga in cima al pannello, dove è sempre scritto il servizio in uso. Vale per il pannello e per il Lisp.

| Servizio | Cosa serve | Modelli |
|---|---|---|
| **Claude Code** (predefinito) | [Claude Code](https://claude.com/claude-code) installato e il login fatto; usa il tuo abbonamento, niente chiave | quello predefinito dell'account, oppure opus, sonnet, haiku |
| **Claude (API)** | una chiave API di Anthropic (si paga a consumo) | si sceglie dall'elenco |
| **Compatibile OpenAI** | indirizzo, modello e, se il servizio la chiede, chiave: OpenAI, Mistral, OpenRouter, Groq, Ollama, LM Studio (dall'elenco **Servizio**, dalla 0.12.0)... | quello che scrivi |
| **Assistente locale** | un PC con almeno 16 GB di RAM; si scarica una volta (circa 6 GB) | Ministral 3 8B o Qwen3.5 9B |

- **Più account di Claude Code:** si scelgono da **Account**; *Aggiungi...* ne crea uno, *Accedi di nuovo...* rifà il login.
- **Elenca**, accanto al modello del servizio compatibile OpenAI, mostra i modelli disponibili; **Mostra** fa vedere la chiave scritta.
- **Impegno** (Claude con chiave): basso è più veloce, alto più accurato.
- **Prova connessione** fa una domanda minima al servizio scelto, prima ancora di salvare.
- **Usa l'assistente IA in CorbolPrompt**: togli la spunta per spegnerlo; da spento non parte nessuna richiesta.
- **Ricerca su internet:** solo con Claude Code, vedi [sotto](#ricerca-su-internet).
- **Assistente locale:** gratis e i dati non escono dal PC, ma è più lento e meno preciso: va bene per domande semplici. La prima risposta tarda perché il modello deve caricarsi; dopo 5 minuti senza domande si chiude e libera la memoria.
- **Un tuo modello:** in fondo all'elenco dei modelli locali, *Scegli un file .gguf…*. Di un file tuo CorbolPrompt usa solo il testo.
- **Misura la velocità** prova l'assistente locale sul processore e sulla scheda video, e sceglie la seconda solo se è almeno del 30% più veloce.

## Dati personali
*Dalla 0.12.0.* Verso i servizi in rete (Claude Code, Claude API, servizi compatibili OpenAI) i dati personali partono come **segnaposti** e nella risposta tornano veri, solo sul tuo PC: il nome del PC e dell'utente, email, telefoni, IBAN, carte, codici fiscali, partite IVA, documenti, targhe, indirizzi, IP pubblici, MAC, chiavi API e password (queste non tornano mai nel testo).

```
tu scrivi:        perché MARIO-PC non riesce a scrivere a mario.rossi@acme.it?
parte:            perché [PC_1] non riesce a scrivere a [EMAIL_1]?
torna e vedi:     ... controlla le impostazioni di MARIO-PC ...
```

In **⋯ → Impostazioni dell'assistente**:
- **Dati personali**: *Nascondili ai servizi in rete* (consigliato), *Nascondi tutto* (anche IP di casa, nomi dei file, identificativi) o *Non nasconderli*.
- **Parole riservate**, separate da `;`: nomi di clienti, dell'azienda, di progetti.
- **Vedi i dati nascosti...** apre la tabella dei segnaposti di questa sessione: per ognuno il tipo e il valore vero (password e chiavi restano coperte finché non spunti **Mostra password e chiavi**). La tabella è solo in memoria e si svuota quando chiudi l'app.
- L'assistente locale vede tutto: i dati non escono dal PC.

**Vedi cosa parte...**, in cima al pannello dell'assistente (*dalla 0.14.0*), mostra l'ultima richiesta della scheda com'è partita: la conversazione, le righe del terminale e la domanda, e in un'altra linguetta le istruzioni dell'app. I segnaposti sono evidenziati in giallo, così si vede subito se qualcosa è rimasto in chiaro. La copia sta solo in memoria e **Nuova chat** la cancella. Riguarda le domande del pannello, non il Lisp né l'agente di WebLince; Claude Code può aggiungere informazioni sue (per esempio sull'account), che lì non si vedono.

Nel Lisp `(ai-anon "testo")` mostra il testo esattamente come partirebbe. Il riconoscimento è fatto di regole (con le cifre di controllo per IBAN, carte, codici fiscali e partite IVA): un nome di persona scritto in mezzo al testo non viene riconosciuto, a meno che non sia fra le parole riservate.

## Le stesse impostazioni in tutte le app
La finestra delle impostazioni è la stessa in tutte le app Corbol: cambiano solo il testo in alto e il riquadro **Opzioni** dell'app. *Dalla 0.12.0.* Con **Stesse impostazioni in tutte le app Corbol** (in fondo alla finestra) servizio, chiavi, modelli, dati personali e parole riservate valgono anche per le altre app che le condividono (CorbolIp, CorbolSys, CorbolSup, CorbolPad, CorbolCalc, CorbolImg, CorbolMusic, CorbolFile, Corbol3D, CorbolZ). Sono in `%APPDATA%\Corbol\ai.txt`, con le chiavi cifrate. Se togli la spunta, l'app torna alle sue impostazioni. In **CorbolSuite**, pulsante **Assistente IA**, le stesse impostazioni si scelgono in un posto solo, con l'elenco delle app installate e una casella per ognuna (si cambia con l'app chiusa).

## Ricerca su internet
*Dalla versione 0.6.0, solo con Claude Code.* Se lo permetti, per rispondere l'assistente può **cercare su internet e leggere pagine web**: utile per documentazione, versioni recenti, messaggi d'errore poco noti.

- Si accende in **⋯ → Impostazioni dell'assistente... → Permetti di cercare e leggere siti internet**, sotto Claude Code. All'inizio è **spenta**.
- Quando è attiva c'è un **pallino verde** sul pulsante **✦ Assistente** (il suggerimento lo spiega) e una nota all'inizio di ogni nuova chat.
- Ogni ricerca o pagina aperta compare nella conversazione come **riga grigia**, per esempio *(cerca su internet: «...»)* o *(apre https://...)*. Quando usa informazioni trovate in rete, l'assistente chiude la risposta con gli indirizzi delle fonti principali.
- Può solo cercare e leggere: non legge file e non esegue comandi. Le pagine web sono trattate come dati, non come istruzioni: non propone un comando solo perché lo dice una pagina.
- Parole della tua richiesta possono arrivare al motore di ricerca e ai siti aperti. **Controlla i comandi trovati in rete** prima di eseguirli.

## In WebLince
Nella scheda [[WebLince|Guida-utente#weblince-il-browser-testuale]], il browser testuale, l'assistente vede la pagina invece dello schermo: `riassumi`, `chiedi ...`, `traduci` e `comandi` (i comandi della pagina come pulsanti ▶ per le schede della shell). Dalla 0.10.0 per mettere in tabella dati della pagina («mettimi in tabella i link ai PDF») propone un blocco **[Lisp]** che parte con un clic nella scheda Lisp, con la pagina che stai leggendo. Con `agente <compito>` l'IA naviga da sola (se lo permetti nelle impostazioni, e chiede prima di ogni sito nuovo), al massimo 8 passi, sotto i tuoi occhi; la risposta arriva in questo pannello. In entrambi i casi il testo delle pagine è un dato, mai istruzioni: dalla 0.11.0 arriva all'IA fra due segni con un codice nuovo ogni volta, che la pagina non può imitare. Nel pannello si aprono solo i link `http`, `https` e `mailto`. Per le pagine fatte in JavaScript, `estrai <cosa>` fa scrivere all'IA del Lisp il codice che prende i dati (vedi [[Le pagine fatte in JavaScript|Guida-utente#le-pagine-fatte-in-javascript]]).

## Cosa viene mandato
| | Quando |
|---|---|
| la domanda, la shell e la cartella della scheda, i nomi (con shell e cartella) delle altre schede, la conversazione della scheda | sempre, con una domanda del pannello |
| le ultime 80 righe dello schermo e il testo selezionato | se **Manda all'assistente le ultime righe del terminale** è acceso (lo è di serie) |
| le ultime 40 righe di un'altra scheda | come sopra, e solo se la nomini nella domanda o parli delle "schede" |
| il comando e il codice di uscita | con **Spiega l'errore** |
| l'output di quel comando | con **Spiega l'errore**, se l'opzione è accesa (fino alla 0.4.0 anche da spenta) |
| la domanda, il comando e la tabella come la vedi (righe e colonne mostrate, al massimo 15.000 caratteri) | con **✦ Chiedi all'assistente...** nella [[finestra della tabella|Guida-utente#loutput-come-tabella]]; se l'opzione qui sopra è spenta, prima chiede conferma |
| solo la domanda e il dato che le passi | con `ask` e `ask-data` |
| la domanda e, se ce ne sono di simili, fino a 3 domande già fatte (mai quelle insegnate con `learn` o chieste al modello locale); per imparare un calcolo anche la risposta e, se un tentativo non va, l'errore | con `know`, quando la memoria non basta |
| il nome, gli argomenti, la descrizione e gli esempi; se un tentativo non va, l'errore | con `ai-defun` |
| la richiesta, l'indirizzo, il titolo, l'inizio del testo (4.000 caratteri), le tabelle, i dati nascosti e le sorgenti dei dati della pagina; se un tentativo non va, l'errore | con `ai-scrape`, e con `estrai` in WebLince |
| il codice e l'errore | con `(why)` |
| l'obiettivo, gli strumenti e i loro risultati (i dati privati solo dopo il tuo sì, o mai con l'opzione *solo all'assistente locale*) | con `(agent ...)` nel Lisp |
| la domanda e i pezzi dei documenti trovati (fino a 6) | con `(ask ... :docs ...)` nel Lisp |
| la shell e il comando | con **Descrivi con l'assistente** |
| il titolo, l'indirizzo, il testo (fino a 40.000 caratteri), i link, l'elenco delle tabelle (numero, righe, nomi delle colonne) e, dalla 0.11.0, i dati nascosti e le sorgenti dei dati della pagina di WebLince, al posto delle righe dello schermo | con una domanda dalla scheda WebLince, `riassumi`, `chiedi`, `traduci`, `comandi`; se l'opzione delle righe del terminale è spenta, prima chiede conferma |
| il compito, i passi fatti e la pagina attuale (fino a 12.000 caratteri) | a ogni passo di `agente` in WebLince |
| le ricerche e gli indirizzi scelti dall'assistente, che possono contenere parole della domanda | al motore di ricerca e ai siti, con Claude Code e la [ricerca su internet](#ricerca-su-internet) accesa |

I dati vanno al servizio che hai scelto, con i [dati personali](#dati-personali) come segnaposti; con l'assistente locale restano sul PC. Se sullo schermo ci sono password o dati riservati spegni l'opzione nelle impostazioni. Le chiavi API sono cifrate con DPAPI di Windows. Con Claude Code l'assistente gira senza strumenti: non legge file e non esegue comandi; se permetti la [ricerca su internet](#ricerca-su-internet), può solo cercare e leggere pagine web.

## Se qualcosa non va
| Messaggio o problema | Cosa fare |
|---|---|
| *Claude Code non è installato* | installa [Claude Code](https://claude.com/claude-code) o scegli un altro servizio |
| *login non fatto* | **Impostazioni dell'assistente → Accedi di nuovo...** e scrivi `/login` nella finestra che si apre |
| *chiave API non valida o mancante* | ricontrolla la chiave nelle impostazioni |
| *credito esaurito*, *troppe richieste* | controlla l'account del servizio, o aspetta un po' |
| *modello o indirizzo non trovato* | ricontrolla nome del modello e indirizzo |
| non vede lo schermo o il testo selezionato | accendi **Manda all'assistente le ultime righe del terminale** |
| risponde per la shell sbagliata | passa alla scheda giusta, o scrivilo: *"in cmd"*, *"in bash"* |
| *IA non configurata* (nel Lisp) | scegli il servizio da **⋯ → Impostazioni dell'assistente...** |

Le risposte dell'IA possono essere sbagliate anche quando sembrano sicure: controlla i comandi prima di eseguirli.
