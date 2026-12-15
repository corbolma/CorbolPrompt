@echo off
rem Compila ed esegue i test del motore comune dell'IA (tests\AiTests.cs e AiFormTests.cs con CorbolAi.cs, CorbolAiForm.cs e CorbolLink.cs).
rem Nessuna chiamata a servizi veri: un server finto su 127.0.0.1. Il test non entra in CorbolPrompt.exe.
setlocal
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" (
  echo Compilatore csc.exe non trovato.
  exit /b 1
)
cd /d "%~dp0"
"%CSC%" /nologo /codepage:65001 /target:exe /out:tests\AiTests.exe /main:CorbolPrompt.AiTests ^
  /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll /r:System.Web.Extensions.dll /r:System.Security.dll ^
  CorbolAi.cs CorbolAiForm.cs CorbolLink.cs tests\AiTests.cs tests\AiFormTests.cs
if errorlevel 1 (
  echo Compilazione dei test fallita.
  exit /b 1
)
tests\AiTests.exe
