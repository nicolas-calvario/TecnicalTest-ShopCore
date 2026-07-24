#!/usr/bin/env bash
set -euo pipefail

SQLCMD="/opt/mssql-tools18/bin/sqlcmd"
SERVER="localhost"
USER="sa"
PASSWORD="${MSSQL_SA_PASSWORD:?MSSQL_SA_PASSWORD no está configurada}"
DATABASE_NAME="${DB_NAME:-ShopCoreDb}"
INIT_SCRIPT="/usr/src/app/init-shopcore.sql"

MAX_ATTEMPTS=60
SLEEP_SECONDS=2

echo "Esperando a que SQL Server esté disponible..."

for ((attempt=1; attempt<=MAX_ATTEMPTS; attempt++)); do
    if "${SQLCMD}" \
        -S "${SERVER}" \
        -U "${USER}" \
        -P "${PASSWORD}" \
        -C \
        -b \
        -Q "IF DB_ID(N'${DATABASE_NAME}') IS NULL SELECT 1 ELSE EXEC(N'USE [${DATABASE_NAME}]; SELECT 1;');" \
        >/dev/null 2>&1; then
        echo "SQL Server está disponible."
        break
    fi

    if [[ "${attempt}" -eq "${MAX_ATTEMPTS}" ]]; then
        echo "SQL Server no estuvo disponible después de ${MAX_ATTEMPTS} intentos."
        exit 1
    fi

    echo "Intento ${attempt}/${MAX_ATTEMPTS}: SQL Server aún no responde."
    sleep "${SLEEP_SECONDS}"
done

if [[ ! -f "${INIT_SCRIPT}" ]]; then
    echo "No se encontró el script ${INIT_SCRIPT}."
    exit 1
fi

echo "Ejecutando inicialización de ${DATABASE_NAME}..."

"${SQLCMD}" \
    -S "${SERVER}" \
    -U "${USER}" \
    -P "${PASSWORD}" \
    -C \
    -b \
    -i "${INIT_SCRIPT}"

echo "Inicialización de ${DATABASE_NAME} completada."
