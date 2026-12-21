@echo off
rem Compila ed esegue i test di "Salva la conversazione" (tests/SaveTests.cs) insieme a SaveTab.cs.
rem Il test non entra in CorbolPrompt.exe. Lanciarlo dopo ogni modifica a SaveTab.cs e prima di ogni versione.
rem "test-save.bat pagina conversazione.jsonl uscita.html" converte una conversazione vera di Claude Code.
setlocal
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" (
  echo Compilatore csc.exe non trovato.
  exit /b 1
)
cd /d "%~dp0"
"%CSC%" /nologo /codepage:65001 /target:exe /out:tests\SaveTests.exe /main:CorbolPrompt.SaveTests ^
  /r:System.Core.dll /r:System.Web.Extensions.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:Microsoft.VisualBasic.dll ^
  SaveTab.cs Terminal.cs ClickMove.cs Undo.cs Lang.cs tests\SaveTests.cs
if errorlevel 1 (
  echo Compilazione dei test fallita.
  exit /b 1
)
tests\SaveTests.exe %*
