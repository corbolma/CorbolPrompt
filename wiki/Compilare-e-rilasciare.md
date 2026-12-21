# Compilare e rilasciare

CorbolPrompt è scritto in C# 5 per .NET Framework 4.x e si compila con il compilatore `csc.exe` incluso in Windows: **non serve installare niente** (né Visual Studio né l'SDK .NET).

## Compilare
```
build.bat
```
crea `CorbolPrompt.exe` nella cartella del progetto. Se manca l'icona `corbolprompt.ico`, la genera `make-icon.ps1`.

Test: `test-lisp.bat` (il Lisp, `tests\LispTests.cs`) e `test-undo.bat` (l'Annulla dei comandi, `tests\UndoTests.cs`) e `test-table.bat` (l'output come tabella, `tests\TableTests.cs` con gli output di prova in `tests\tables\`; `test-table.bat mostra` stampa cosa si riconosce in ogni caso) e `test-save.bat` (`SaveTab.cs`) e `test-lince.bat` (WebLince, `tests\LinceTests.cs`, con un server web locale e un'IA finta per l'agente; `test-lince.bat mostra pagina.html [larghezza]` stampa come WebLince disegna una pagina, `test-lince.bat lisp "(...)"` valuta un'espressione, `test-lince.bat rete` prova anche DuckDuckGo e Wikipedia). Non entrano nell'exe; vanno lanciati dopo ogni modifica alle parti che provano e prima di ogni versione.

## I file
| File | Contenuto |
|---|---|
| `CorbolPrompt.cs` | avvio, impostazioni, finestra principale, schede, pannello dell'assistente, menu |
| `Pty.cs` | shell disponibili e sessioni nella console virtuale di Windows (ConPTY) |
| `Terminal.cs` | emulatore VT/xterm: schermo, cronologia, colori, sequenze di escape |
| `TermView.cs` | disegno del terminale, tastiera, selezione, copia e incolla |
| `Tabs.cs` | barra delle schede |
| `Lisp.cs`, `LispLib.cs`, `LispData.cs`, `LispAi.cs`, `LispWin.cs` | l'interprete Lisp e le sue funzioni (`LispData.cs`: JSON, `ps`, tabelle, grafici; `LispAi.cs`: `ask`, `ai-defun`, `why`; `LispWin.cs`: appunti, `notify`, `http-get`, `watch`, `choose-file`) |
| `LispBrain.cs`, `LispBrainFn.cs` | la memoria del Lisp: `know`, `learn`, `forget`, `brain`; `LispBrainFn.cs`: le funzioni imparate e il Lisp chiuso in cui girano |
| `LispBrainMap.cs` | `(brain-map)`: la scena della memoria per CorbolZ |
| `Remember.cs` | **★ Ricorda...** sotto le risposte dell'assistente |
| `LispRepl.cs` | la riga di comando della scheda Lisp |
| `LispHelp.cs` | l'aiuto mentre si scrive: gli argomenti delle funzioni e il nome suggerito |
| `Assistant.cs` | istruzioni per l'assistente e lettura delle risposte (blocchi di codice → pulsanti ▶) |
| `Ai.cs`, `AiLocal.cs` | servizi dell'assistente (Claude Code, API, compatibili OpenAI, locale) e impostazioni |
| `Favorites.cs` | preferiti e finestra per gestirli |
| `Undo.cs`, `UndoForm.cs` | Annulla dei comandi: copia di riserva della cartella, confronto a fine comando, annullamento; finestra dei cambiamenti e delle differenze |
| `ClickMove.cs` | il clic che sposta il cursore nel testo che si scrive (`test-click.bat`) |
| `SaveTab.cs` | salvare la conversazione: file di Claude Code, Markdown in HTML, schermo a colori |
| `TableParse.cs`, `TableForm.cs`, `TableChart.cs` | l'output come tabella: riconoscimento delle colonne e dei tipi; finestra della tabella; grafico a barre |
| `LinceEdition.cs` | la scelta delle notizie e i riassunti con l'IA, i gusti dell'utente, l'archivio delle edizioni |
| `LinceNews.cs` | il giornale di WebLince: testate, feed RSS e Atom, pagina delle notizie |
| `Lince.cs`, `LinceHtml.cs`, `LinceAgent.cs` | WebLince, il browser testuale: scaricamento e comandi della scheda; lettura dell'HTML e disegno della pagina (link numerati, tabelle); l'agente |
| `Welcome.cs` | presentazione del primo avvio e collegamenti alla guida |
| `Updater.cs`, `Setup.cs` | aggiornamenti da GitHub e installer |
| `Lang.cs`, `lang\` | lingue dell'interfaccia |
| `Version.cs` | versione |

Per le prove: la variabile d'ambiente `CORBOLPROMPT_PTYLOG=<file>` scrive in quel file l'output grezzo della console virtuale.

## Rilasciare una versione
1. `build-installer.bat patch` (oppure `minor`, `major`, o una versione esplicita `1.2.0`): aggiorna `Version.cs`, compila e crea `dist\CorbolPrompt-Setup-X.Y.Z.exe`, poi stampa lo **SHA-256**.
2. Scrivi le note della release in italiano e in inglese e aggiungi la riga `SHA-256: \`...\``: l'aggiornamento automatico scarica l'installer solo se l'hash corrisponde.
3. Tag e release:
   ```
   git tag vX.Y.Z
   git push origin main vX.Y.Z
   gh release create vX.Y.Z dist\CorbolPrompt-Setup-X.Y.Z.exe --title "CorbolPrompt X.Y.Z" --notes-file dist\notes-X.Y.Z.md
   ```

## Pubblicare la wiki
Le pagine della wiki sono in `wiki\`. Dopo averle modificate:
```
powershell -ExecutionPolicy Bypass -File publish-wiki.ps1
```
copia nella [wiki di GitHub](https://github.com/corbolma/CorbolPrompt/wiki) le pagine nuove o cambiate e toglie quelle eliminate (se è già tutto uguale non fa nulla).

## Traduzioni
I testi sono scritti nel codice in italiano e inglese (`L.T("italiano", "English")`). Per un'altra lingua:
1. `powershell -ExecutionPolicy Bypass -File lang-check.ps1` aggiorna `lang\_template.txt` con tutti i testi;
2. copialo in `lang\<codice>.txt` (es. `de.txt`, `fr.txt`) e scrivi la traduzione dopo ` = `;
3. ricompila: il file viene incorporato nell'exe e la lingua compare in **⋯ → Lingua**.

`lang-check.ps1` segnala anche i testi mancanti, quelli non più usati e i segnaposto `{0}` sbagliati.
