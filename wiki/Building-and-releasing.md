# Building and releasing

CorbolPrompt is written in C# 5 for .NET Framework 4.x and is compiled with the `csc.exe` compiler included in Windows: **nothing to install** (neither Visual Studio nor the .NET SDK).

## Build
```
build.bat
```
creates `CorbolPrompt.exe` in the project folder. If the `corbolprompt.ico` icon is missing, `make-icon.ps1` generates it.

Tests: `test-lisp.bat` (Lisp, `tests\LispTests.cs`) and `test-undo.bat` (command Undo, `tests\UndoTests.cs`) and `test-table.bat` (output as a table, `tests\TableTests.cs` with the sample outputs in `tests\tables\`; `test-table.bat mostra` prints what is recognized in each case) and `test-save.bat` (`SaveTab.cs`) and `test-lince.bat` (WebLince, `tests\LinceTests.cs`, with a local web server and a fake AI for the agent; `test-lince.bat mostra page.html [width]` prints how WebLince draws a page, `test-lince.bat lisp "(...)"` evaluates an expression, `test-lince.bat rete` also tries DuckDuckGo and Wikipedia). They are not part of the exe; run them after changing the parts they test and before every release.

## The files
| File | Content |
|---|---|
| `CorbolPrompt.cs` | startup, settings, main window, tabs, assistant panel, menus |
| `Pty.cs` | available shells and sessions in the Windows virtual console (ConPTY) |
| `Terminal.cs` | VT/xterm emulator: screen, history, colors, escape sequences |
| `TermView.cs` | terminal drawing, keyboard, selection, copy and paste |
| `Tabs.cs` | tab bar |
| `Lisp.cs`, `LispLib.cs`, `LispData.cs`, `LispAi.cs`, `LispWin.cs` | the Lisp interpreter and its functions (`LispData.cs`: JSON, `ps`, tables, charts; `LispAi.cs`: `ask`, `ai-defun`, `why`; `LispWin.cs`: clipboard, `notify`, `http-get`, `watch`, `choose-file`) |
| `LispBrain.cs`, `LispBrainFn.cs` | the Lisp memory: `know`, `learn`, `forget`, `brain`; `LispBrainFn.cs`: the learned functions and the closed Lisp they run in |
| `LispBrainMap.cs` | `(brain-map)`: the scene of the memory for CorbolZ |
| `Remember.cs` | **★ Remember...** below the assistant's answers |
| `LispRepl.cs` | the command line of the Lisp tab |
| `LispHelp.cs` | help while typing: function arguments and the suggested name |
| `Assistant.cs` | instructions for the assistant and reading its answers (code blocks → ▶ buttons) |
| `Ai.cs`, `AiLocal.cs` | assistant services (Claude Code, API, OpenAI-compatible, local) and settings |
| `Favorites.cs` | favorites and the window to manage them |
| `Undo.cs`, `UndoForm.cs` | command Undo: backup copy of the folder, comparison when the command ends, undo; changes and differences windows |
| `ClickMove.cs` | the click that moves the cursor in the text being typed (`test-click.bat`) |
| `SaveTab.cs` | saving the conversation: Claude Code files, Markdown to HTML, screen with colors |
| `TableParse.cs`, `TableForm.cs`, `TableChart.cs` | output as a table: recognizing columns and types; table window; bar chart |
| `LinceEdition.cs` | the AI's choice and summaries of the news, the user's tastes, the archive of editions |
| `LinceNews.cs` | WebLince's newspaper: sources, RSS and Atom feeds, news page |
| `Lince.cs`, `LinceHtml.cs`, `LinceAgent.cs` | WebLince, the text browser: downloading and the tab's commands; reading HTML and drawing the page (numbered links, tables); the agent |
| `Welcome.cs` | first-run tour and links to the guide |
| `Updater.cs`, `Setup.cs` | updates from GitHub and installer |
| `Lang.cs`, `lang\` | interface languages |
| `Version.cs` | version |

For testing: the environment variable `CORBOLPROMPT_PTYLOG=<file>` writes the raw output of the virtual console to that file.

## Releasing a version
1. `build-installer.bat patch` (or `minor`, `major`, or an explicit version `1.2.0`): updates `Version.cs`, builds and creates `dist\CorbolPrompt-Setup-X.Y.Z.exe`, then prints the **SHA-256**.
2. Write the release notes in Italian and English and add the line `SHA-256: \`...\``: the automatic update downloads the installer only if the hash matches.
3. Tag and release:
   ```
   git tag vX.Y.Z
   git push origin main vX.Y.Z
   gh release create vX.Y.Z dist\CorbolPrompt-Setup-X.Y.Z.exe --title "CorbolPrompt X.Y.Z" --notes-file dist\notes-X.Y.Z.md
   ```

## Publishing the wiki
The wiki pages are in `wiki\`. After editing them:
```
powershell -ExecutionPolicy Bypass -File publish-wiki.ps1
```
copies new or changed pages to the [GitHub wiki](https://github.com/corbolma/CorbolPrompt/wiki) and removes deleted ones (if everything is already the same it does nothing).

## Translations
The texts are written in the code in Italian and English (`L.T("italiano", "English")`). For another language:
1. `powershell -ExecutionPolicy Bypass -File lang-check.ps1` updates `lang\_template.txt` with all the texts;
2. copy it to `lang\<code>.txt` (e.g. `de.txt`, `fr.txt`) and write the translation after ` = `;
3. rebuild: the file is embedded in the exe and the language appears in **⋯ → Language**.

`lang-check.ps1` also reports missing texts, texts no longer used and wrong `{0}` placeholders.
