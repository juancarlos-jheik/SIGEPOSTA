@echo off
REM ============================================================================
REM  SIGEPOSTA - Compila con el compilador de C# que YA trae Windows y ejecuta.
REM  No necesita Visual Studio ni instalar nada (solo SQL Server LocalDB/Express).
REM ============================================================================
setlocal
cd /d "%~dp0"

set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" (
    echo No se encontro el compilador de .NET Framework 4.x en este equipo.
    echo Instale .NET Framework 4.8 o abra SIGEPOSTA.sln con Visual Studio.
    pause
    exit /b 1
)

if not exist bin mkdir bin
echo Compilando SIGEPOSTA...
"%CSC%" /nologo /target:winexe /out:bin\SIGEPOSTA.exe /resource:Database\SIGEPOSTA.sql,SIGEPOSTA.sql ^
  /r:System.dll /r:System.Core.dll /r:System.Data.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Xml.dll ^
  /recurse:Negocio\*.cs /recurse:Seguridad\*.cs /recurse:Datos\*.cs /recurse:Respaldo\*.cs /recurse:Presentacion\*.cs
if errorlevel 1 (
    echo.
    echo *** La compilacion fallo. Revise los mensajes de arriba. ***
    pause
    exit /b 1
)
echo Compilacion correcta. Abriendo SIGEPOSTA...
start "" "bin\SIGEPOSTA.exe"
