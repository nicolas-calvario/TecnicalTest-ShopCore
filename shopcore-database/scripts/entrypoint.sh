#!/usr/bin/env bash
set -euo pipefail

echo "Iniciando SQL Server..."

# El proceso de configuración espera a que SQL Server acepte conexiones
# y después ejecuta el script de inicialización.
/usr/src/app/configure-db.sh &

exec /opt/mssql/bin/sqlservr
