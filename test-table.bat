@echo off
rem Compila ed esegue i test di "ogni output diventa una tabella" (tests\TableTests.cs) insieme a TableParse.cs, TableForm.cs e TableChart.cs.
rem Il test non entra in CorbolPrompt.exe. Lanciarlo dopo ogni modifica a TableParse.cs e prima di ogni versione.
rem "test-table.bat mostra" stampa cosa si riconosce in ogni caso di tests\tables\.
rem "test-table.bat foto cartella" salva anche le immagini della finestra nella cartella.
setlocal
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" (
  echo Compilatore csc.exe non trovato.
  exit /b 1
)
cd /d "%~dp0"
"%CSC%" /nologo /codepage:65001 /target:exe /out:tests\TableTests.exe /main:CorbolPrompt.TableTests ^
  /r:System.Core.dll /r:System.Web.Extensions.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll ^
  TableParse.cs TableForm.cs TableChart.cs Lang.cs tests\TableTests.cs
if errorlevel 1 (
  echo Compilazione dei test fallita.
  exit /b 1
)
tests\TableTests.exe %*
