@echo off
setlocal

echo ============================================================
echo  Security Monitor - Script de Publicacion v3.0
echo ============================================================
echo.
echo  Proyectos que se publicaran:
echo    [1] Soldier Service         -^> Publish\SoldierService\
echo    [2] Soldier Config Tool     -^> Publish\SoldierConfig\
echo    [3] Commander Desktop (WPF) -^> Publish\Commander\
echo    [4] Commander Web (IIS)     -^> Publish\CommanderWeb\
echo.

echo [Limpiando] Eliminando publicaciones anteriores...
if exist "Publish\SoldierService"  rmdir /S /Q "Publish\SoldierService"
if exist "Publish\SoldierConfig"   rmdir /S /Q "Publish\SoldierConfig"
if exist "Publish\Commander"       rmdir /S /Q "Publish\Commander"
if exist "Publish\CommanderWeb"    rmdir /S /Q "Publish\CommanderWeb"

mkdir "Publish\SoldierService"
mkdir "Publish\SoldierConfig"
mkdir "Publish\Commander"
mkdir "Publish\CommanderWeb"
mkdir "Publish\CommanderWeb\logs"

echo.
echo [1/4] Publicando Soldier Service (Agente Windows)...
dotnet publish SecurityMonitor.Soldier\SecurityMonitor.Soldier.csproj ^
  -c Release ^
  -r win-x64 ^
  --self-contained true ^
  -p:PublishSingleFile=true ^
  -p:PublishTrimmed=false ^
  -o "Publish\SoldierService"
if %errorlevel% neq 0 goto :error

echo.
echo [2/4] Publicando Soldier Config Tool...
dotnet publish SecurityMonitor.Soldier.Config\SecurityMonitor.Soldier.Config.csproj ^
  -c Release ^
  -r win-x64 ^
  --self-contained true ^
  -p:PublishSingleFile=false ^
  -o "Publish\SoldierConfig"
if %errorlevel% neq 0 goto :error

echo.
echo [3/4] Publicando Commander Desktop (WPF)...
dotnet publish SecurityMonitor.Commander.Desktop\SecurityMonitor.Commander.Desktop.csproj ^
  -c Release ^
  -r win-x64 ^
  --self-contained true ^
  -p:PublishSingleFile=false ^
  -o "Publish\Commander"
if %errorlevel% neq 0 goto :error

echo.
echo [4/4] Publicando Commander Web para IIS (ASP.NET Core)...
dotnet publish SecurityMonitor.Commander\SecurityMonitor.Commander.csproj ^
  -c Release ^
  -r win-x64 ^
  --self-contained true ^
  -p:PublishReadyToRun=true ^
  -p:PublishSingleFile=false ^
  -p:PublishTrimmed=false ^
  -o "Publish\CommanderWeb"
if %errorlevel% neq 0 goto :error

echo.
echo ============================================================
echo  Publicacion completada exitosamente!
echo ============================================================
echo.
echo  NOTA: El equipo destino necesita .NET 8.0 Hosting Bundle:
echo  https://dotnet.microsoft.com/download/dotnet/8.0
echo.
echo  Para desplegar Commander Web en IIS:
echo  1. Copiar la carpeta Publish\CommanderWeb\ al servidor
echo  2. En IIS: Agregar Sitio Web apuntando a esa carpeta
echo  3. Pool de Aplicaciones: .NET CLR = "Sin codigo administrado"
echo  4. Asegurarse de que ASP.NET Core Module V2 este instalado
echo  5. El sitio escuchara en el puerto configurado en appsettings.json
echo     (por defecto puerto 5001)
echo.
timeout /t 2 >nul
exit /b 0

:error
echo.
echo ============================================================
echo  ERROR: Fallo en la publicacion. Revisa los mensajes arriba.
echo ============================================================
pause
exit /b 1
