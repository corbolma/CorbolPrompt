**Italiano** · [English](English)

# CorbolPrompt

**CorbolPrompt** è un terminale a schede per Windows 10/11 con un assistente IA e un interprete Lisp integrato. In ogni scheda gira una shell vera:

- **PowerShell 7** e **Windows PowerShell**
- **Prompt dei comandi** (cmd)
- **WSL** (Linux) e **Git Bash**, se installati
- **Lisp (CorbolPrompt)**: un piccolo Common Lisp scritto per l'app
- **WebLince**: un browser web testuale

Funzionano colori, programmi a schermo intero (vi, less, edit...), cronologia scorrevole, copia e incolla. In più:

- **assistente IA**: spiega errori e output e propone comandi, che esegui tu con un clic (Claude Code, API Claude, servizi compatibili OpenAI o un modello locale sul PC); con Claude Code, se lo permetti, può anche cercare su internet
- **annulla dei comandi**: accanto a ogni comando i file che ha creato, modificato o eliminato nella cartella, con **↶ Annulla** e le differenze
- **ogni output diventa una tabella**: l'output di un comando (PowerShell, `dir`, `tasklist`, JSON, CSV...) in una griglia da ordinare, filtrare, copiare in Excel, mettere in un grafico, mandare al Lisp o all'assistente, senza rilanciarlo
- **WebLince**, un browser testuale come Lynx in una scheda: link numerati, ricerca, solo il contenuto principale; l'assistente riassume, risponde e traduce la pagina, e un **agente** può navigare da solo per un compito, sotto i tuoi occhi; dalle pagine fatte in JavaScript prende i dati senza eseguire il JavaScript; `giornale` prepara un quotidiano con le notizie di oggi, scelte e riassunte secondo i tuoi gusti
- **preferiti**: i comandi da riusare, con descrizione, suggeriti in base alla shell della scheda
- **Apri in CorbolPrompt** nel menu del tasto destro delle cartelle di Esplora file
- le schede si riaprono alla riapertura, nelle loro cartelle
- aggiornamenti da GitHub, con verifica dello SHA-256

Interfaccia in **italiano e inglese**; altre lingue si aggiungono con un file di testo.

**[⬇ Scarica l'ultima versione](https://github.com/corbolma/CorbolPrompt/releases/latest)**

## Pagine
- [[Installazione]]: come installare, aggiornare e disinstallare
- [[Guida utente|Guida-utente]]: schede, terminale, assistente, preferiti, WebLince, tasti
- [[Assistente IA|Assistente-IA]]: cosa si può chiedere, i comandi dell'IA, i servizi, cosa viene mandato
- [[Guida al Lisp|Lisp]]: il linguaggio della scheda Lisp, con esempi
- [[Domande frequenti|Domande-frequenti]]: SmartScreen, caratteri, shell che non compaiono...
- [[Compilare e rilasciare|Compilare-e-rilasciare]]: per chi vuole modificare il codice

Hai trovato un problema o hai un'idea? [Apri una segnalazione](https://github.com/corbolma/CorbolPrompt/issues).
