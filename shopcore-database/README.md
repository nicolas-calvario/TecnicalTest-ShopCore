# ShopCore SQL Server con Docker

Este entorno levanta SQL Server 2022 Developer y ejecuta automáticamente el script `init-shopcore.sql`.

## Estructura

```text
shopcore-database-docker/
├── Dockerfile
├── docker-compose.yml
├── .env
└── scripts/
    ├── entrypoint.sh
    ├── configure-db.sh
    └── init-shopcore.sql
```

## 1. Revisa la contraseña:

```env
MSSQL_SA_PASSWORD=N1c0l45!
DB_NAME=ShopCoreDb
SQLSERVER_PORT=1450
```

## 2. Construir e iniciar

```powershell
docker compose up -d --build
```

## 3. Revisar estado

```powershell
docker compose ps
docker compose logs -f shopcore-sqlserver
```

Cuando termine la inicialización aparecerá:

```text
Inicialización de ShopCoreDb completada.
```

## 4. Conexión desde SQL Server Management Studio

```text
Servidor: localhost,1450
Autenticación: SQL Server Authentication
Usuario: sa
Contraseña: valor de MSSQL_SA_PASSWORD
Trust Server Certificate: True
```

## 5. Cadena de conexión para ASP.NET Core

```json
{
  "ConnectionStrings": {
    "ShopCoreDatabase": "Server=localhost,1450;Database=ShopCoreDb;User Id=sa;Password=N1c0l45!;TrustServerCertificate=True;Encrypt=False"
  }
}
```

Si la API también se ejecuta en Docker y comparte la red `shopcore-network`, usa:

```json
{
  "ConnectionStrings": {
    "ShopCoreDatabase": "Server=shopcore-sqlserver,1450;Database=ShopCoreDb;User Id=sa;Password=N1c0l45!;TrustServerCertificate=True;Encrypt=False"
  }
}
```

## Reiniciar sin perder datos

```powershell
docker compose down
docker compose up -d
```

## Eliminar completamente la base

Esto elimina el volumen y todos los datos:

```powershell
docker compose down -v
```

Después:

```powershell
docker compose up -d --build
```

## Consideraciones

- El script SQL es no destructivo.
- Si el volumen ya contiene la base, el script vuelve a ejecutarse, pero solo crea objetos faltantes.
- Los usuarios deben crearse mediante `POST /api/auth/register`, porque la aplicación debe generar el hash de contraseña.
