@echo off
rem Compila ed esegue i test dell'Annulla dei comandi (tests\UndoTests.cs) insieme a Undo.cs.
rem Il test non entra in CorbolPrompt.exe. Lanciarlo dopo ogni modifica a Undo.cs e prima di ogni versione.
setlocal
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" (
  echo Compilatore csc.exe non trovato.
  exit /b 1
)
cd /d "%~dp0"
"%CSC%" /nologo /codepage:65001 /target:exe /out:tests\UndoTests.exe /main:CorbolPrompt.UndoTests ^
  /r:System.Core.dll /r:Microsoft.VisualBasic.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll ^
  Undo.cs UndoForm.cs Terminal.cs Lang.cs tests\UndoTests.cs
if errorlevel 1 (
  echo Compilazione dei test fallita.
  exit /b 1
)
tests\UndoTests.exe
