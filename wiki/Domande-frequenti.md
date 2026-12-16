# Domande frequenti

### Windows dice "Windows ha protetto il PC"
È SmartScreen: compare perché l'installer **non è firmato digitalmente** (un certificato di firma ha un costo). Clicca **Ulteriori informazioni → Esegui comunque**.
Puoi verificare che il file sia quello originale confrontando l'hash SHA-256 riportato nelle note della [release](https://github.com/corbolma/CorbolPrompt/releases):
```powershell
Get-FileHash .\CorbolPrompt-Setup-X.Y.Z.exe -Algorithm SHA256
```

### Nel menu della freccia non vedo PowerShell 7, WSL o Git Bash
Compaiono solo se sono installati: PowerShell 7 se `pwsh.exe` è nel PATH o in `C:\Program Files\PowerShell\7`, WSL se c'è `wsl.exe`, Git Bash se c'è `C:\Program Files\Git\bin\bash.exe`. Dopo averli installati riapri CorbolPrompt.

### La scheda WSL si chiude subito o mostra un errore
WSL non ha una distribuzione installata o non è avviabile. Prova in un Prompt dei comandi `wsl --list` e, se serve, `wsl --install`.

### Il nome della scheda non segue la cartella
Con PowerShell e Prompt dei comandi CorbolPrompt modifica il prompt per sapere in che cartella sei. Se il tuo profilo di PowerShell ridefinisce `prompt` dopo l'avvio, o in cmd la variabile `PROMPT` viene cambiata a metà, il nome resta quello di prima. In WSL e Git Bash il nome è il titolo dato dalla shell (di solito `utente@pc: cartella`).

### Ctrl+C non copia
Ctrl+C copia **solo se c'è del testo selezionato**; altrimenti, come in ogni terminale, interrompe il comando in corso. Per essere sicuri di copiare usa **Ctrl+Maiusc+C** o il tasto destro.

### Il carattere è troppo piccolo o troppo grande
**Ctrl++ / Ctrl+-** (o Ctrl+rotellina), **Ctrl+0** per tornare normale; anche dal menu **⋯**. Il carattere del terminale è Cascadia Mono, oppure Consolas se Cascadia non c'è.

### L'assistente dice che Claude Code non è installato o che il login non è fatto
Installa [Claude Code](https://claude.com/claude-code) e fai il login una volta (scrivi `claude` in una scheda e segui le istruzioni). Se hai più abbonamenti, scegli l'account in **⋯ → Impostazioni dell'assistente**. In alternativa usa la chiave API di Claude, un servizio compatibile OpenAI o l'assistente locale.

### Cosa vede l'assistente? Esegue comandi da solo?
Vede la tua domanda, la shell e la cartella della scheda, i nomi delle altre schede e, se l'opzione è accesa, le ultime righe dello schermo e il testo selezionato. **Non esegue niente da solo**: i comandi che propone partono solo quando premi il loro pulsante ▶. Con Claude Code l'assistente gira senza strumenti: non legge file e non esegue comandi; se lo permetti può [[cercare su internet|Assistente-IA#ricerca-su-internet]], e basta. L'elenco completo è in [[Assistente IA|Assistente-IA#cosa-viene-mandato]].

### Un comando ha cancellato o rovinato dei file: posso rimetterli com'erano?
Se il comando è partito in PowerShell, nel Prompt dei comandi o nel Lisp e i file erano nella sua cartella corrente, sì: clic su **± N file** a destra del comando (o **Ctrl+Maiusc+Z** per l'ultimo) e poi **↶ Annulla**. Vedi [[Guida utente|Guida-utente#file-cambiati-dai-comandi-e-annulla]], anche per i limiti.

### Dopo un comando non compare «± N file»
Compare solo se il comando ha cambiato dei file nella **cartella corrente** e solo in PowerShell, nel Prompt dei comandi e nel Lisp (non in WSL e Git Bash). Non compare nella radice di un disco (`C:\`), nella cartella di Windows e se la funzione è spenta (**⋯ → Mostra i file cambiati dai comandi**).

### Come porto l'output di un comando in Excel?
Passa il mouse sul comando e clicca **⊞ tabella** (o **Ctrl+Maiusc+D** per l'ultimo), poi **Copia** e incolla in Excel, oppure **Salva come CSV...**. Prima puoi ordinare, filtrare e nascondere colonne: si copia quello che vedi. Vedi [[Guida utente|Guida-utente#loutput-come-tabella]].

### Nella tabella alcune celle finiscono con «…»
Le ha già tagliate PowerShell sullo schermo, perché la finestra era stretta: la tabella legge solo quello che c'è scritto e non rilancia il comando. Rilancialo con `| Format-Table -AutoSize`, `| Format-List` o `| ConvertTo-Json` e apri la tabella di quello.

### In WebLince una pagina è vuota o diversa da quella del browser
WebLince non esegue JavaScript: le pagine costruite tutte con JavaScript restano vuote, e certi siti mostrano un avviso o un modulo. Dalla 0.11.0 i dati spesso si leggono lo stesso: `dati` mostra quelli che la pagina porta già nell'HTML, `api` trova da dove li prende il JavaScript, `estrai <cosa>` li fa mettere in tabella dall'IA del Lisp (vedi [[Le pagine fatte in JavaScript|Guida-utente#le-pagine-fatte-in-javascript]]). Per vedere la pagina com'è, scrivi `fuori`: si apre nel browser di Windows. Se manca solo una parte, prova `t` (la pagina intera invece del solo contenuto principale).

### L'agente di WebLince può fare danni?
È spento finché non lo accendi nelle impostazioni dell'assistente, e prima di aprire ogni sito nuovo ti chiede il permesso. Può solo leggere pagine web: apre solo indirizzi `http` e `https`, non compila moduli, non entra con password, non scarica e non esegue niente. Fa al massimo 8 passi, si vede tutto quello che fa e Ctrl+C lo ferma. I comandi della risposta partono solo se premi il pulsante. Le pagine che legge sono trattate come dati: se una pagina prova a dargli ordini, è istruito a ignorarli, ma nessuna IA è al sicuro del tutto da queste trappole ("prompt injection"). Per questo chiede prima dei siti nuovi: se l'indirizzo che vuole aprire contiene parole o dati che non ti aspetti, di' no. Controlla comunque i comandi trovati in rete prima di eseguirli.

### Le schede non si sono riaperte
Si riaprono le schede della finestra principale chiusa per ultima. Le finestre aperte con **Apri in CorbolPrompt** su una cartella non cambiano le schede da riaprire. I comandi che erano in corso non vengono rilanciati.

### Come faccio a usare il Lisp per automatizzare?
Vedi la [[Guida al Lisp|Lisp]]: `sh`, `pwsh` e `run` eseguono comandi, `ls`, `read-file`, `write-file` lavorano con i file. Le funzioni che usi sempre mettile in `%APPDATA%\CorbolPrompt\init.lisp`.

### Come spendo meno token con le domande che ripeto?
Nella scheda Lisp usa `(know "domanda")` al posto di `(ask "domanda")`: la prima volta risponde l'IA, poi il PC. Vale anche per i calcoli con valori diversi. Vedi [[La memoria|Lisp#la-memoria]].

### Dove sono impostazioni, preferiti e cronologia?
In `%APPDATA%\CorbolPrompt`; vedi [[Guida utente|Guida-utente#dove-sono-i-file]]. Il menu **⋯ → Informazioni su CorbolPrompt** ha un collegamento alla cartella.
