@echo off
setlocal

cd /d "%~dp0"

where docker >nul 2>&1
if errorlevel 1 (
    echo [ERROR] Docker no esta instalado o no se encuentra en PATH.
    echo Instala Docker Desktop y vuelve a ejecutar este archivo.
    pause
    exit /b 1
)

docker info >nul 2>&1
if errorlevel 1 (
    echo [ERROR] Docker no esta iniciado.
    echo Inicia Docker Desktop y vuelve a ejecutar este archivo.
    pause
    exit /b 1
)

echo [1/3] Construyendo las imagenes...
echo [2/3] Iniciando SQL Server y esperando la inicializacion...
echo [3/3] Iniciando ShopCore API...

docker compose -f docker-compose.yml up -d --build
if errorlevel 1 (
    echo.
    echo [ERROR] No fue posible iniciar ShopCore.
    docker compose -f docker-compose.yml ps
    pause
    exit /b 1
)

echo.
echo Esperando a que la API responda...
powershell.exe -NoProfile -ExecutionPolicy Bypass -Command "$deadline = (Get-Date).AddMinutes(3); do { try { $response = Invoke-RestMethod -Uri 'http://localhost:7137/health' -TimeoutSec 5; if ($response.status -eq 'Healthy') { exit 0 } } catch { }; Start-Sleep -Seconds 2 } while ((Get-Date) -lt $deadline); exit 1"

if errorlevel 1 (
    echo.
    echo [ERROR] Los contenedores iniciaron, pero la API no respondio como Healthy.
    echo Revisa los logs con: docker compose logs
    docker compose -f docker-compose.yml ps
    pause
    exit /b 1
)

echo.
echo ============================================================
echo ShopCore esta listo.
echo API:     http://localhost:7137
echo Swagger: http://localhost:7137/swagger
echo Health:  http://localhost:7137/health
echo ============================================================
echo.
echo Ya puedes realizar peticiones desde Postman.
echo Para detener el entorno ejecuta:
echo docker compose down
echo.
pause

endlocal
