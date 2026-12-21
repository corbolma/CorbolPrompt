@echo off
rem Compila ed esegue i test di Lince, il browser testuale (tests\LinceTests.cs), insieme ai sorgenti dell'app.
rem Il test non entra in CorbolPrompt.exe. Lanciarlo dopo ogni modifica a Lince.cs o LinceHtml.cs e prima di ogni versione.
rem "test-lince.bat mostra pagina.html [larghezza] [tutto] [indirizzo]" stampa come Lince disegna un file HTML;
rem "test-lince.bat lisp \"(web-table ...)\"" valuta un'espressione Lisp; "test-lince.bat rete" prova anche in rete.
setlocal
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" (
  echo Compilatore csc.exe non trovato.
  exit /b 1
)
cd /d "%~dp0"
"%CSC%" /nologo /codepage:65001 /target:exe /out:tests\LinceTests.exe /main:CorbolPrompt.LinceTests /nowarn:0162,0168,0169,0219,0414,0649 ^
  /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll /r:System.Numerics.dll ^
  /r:System.Web.Extensions.dll /r:System.Security.dll /r:Microsoft.VisualBasic.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll ^
  CorbolPrompt.cs Tabs.cs Pty.cs Terminal.cs TermView.cs ClickMove.cs Matrix.cs Lisp.cs LispLib.cs LispData.cs LispAi.cs LispAgent.cs LispDocs.cs LispBrain.cs LispBrainFn.cs LispBrainMap.cs Docs.cs LispWin.cs LispHelp.cs LispRepl.cs Assistant.cs Favorites.cs Welcome.cs Ai.cs AiLocal.cs Lang.cs Updater.cs Version.cs CorbolLink.cs CorbolAi.cs CorbolAiForm.cs AiHost.cs AiSent.cs Remember.cs Undo.cs UndoForm.cs TableParse.cs TableForm.cs TableChart.cs SaveTab.cs Lince.cs LinceHtml.cs LinceNews.cs LinceEdition.cs LinceAgent.cs ^
  tests\LinceTests.cs
if errorlevel 1 (
  echo Compilazione dei test fallita.
  exit /b 1
)
tests\LinceTests.exe %*
