# ShopCore API

API REST desarrollada con **ASP.NET Core Web API sobre .NET 10 LTS**.

Los requerimientos funcionales y criterios de aceptación están en [AGENTS.md](AGENTS.md).

## Estructura

```text
ShopCore/
├── src/
│   ├── ShopCore.Api/
│   ├── ShopCore.Application/
│   ├── ShopCore.Domain/
│   └── ShopCore.Infrastructure/
└── tests/
    ├── ShopCore.UnitTests/
    └── ShopCore.IntegrationTests/
```

## Requisitos locales

- Docker Desktop o un motor compatible con Docker Compose.

## Inicio rápido

Después de clonar el repositorio, inicia Docker Desktop y ejecuta:

```text
iniciar-shopcore.cmd
```

El archivo construye las imágenes, inicia SQL Server, espera su inicialización, inicia la API y comprueba el endpoint de salud.

Direcciones:

- API: `http://localhost:7137`
- Swagger: `http://localhost:7137/swagger`
- Health check: `http://localhost:7137/health`

No es necesario instalar el SDK de .NET ni SQL Server para este modo de ejecución.

Para detener el entorno:

```powershell
docker compose down
```

Los datos permanecen en el volumen `shopcore-data`. Para eliminarlos:

```powershell
docker compose down -v
```

## Desarrollo local

Para ejecutar sin contenerizar la API se requiere el SDK de .NET 10:

```powershell
dotnet restore ShopCore\ShopCore.slnx --source https://api.nuget.org/v3/index.json
dotnet run --project ShopCore\src\ShopCore.Api\ShopCore.Api.csproj
```

La documentación específica del contenedor de base de datos está en `shopcore-database/README.md`.

## Ejecutar las pruebas

Docker debe estar activo para las integration tests:

```powershell
dotnet test ShopCore\ShopCore.slnx -c Release
```

## Autenticación en Swagger

1. Ejecuta `POST /api/auth/login`.
2. Copia `accessToken`.
3. Selecciona **Authorize**.
4. Introduce el token JWT.

## Uso de IA

El uso de inteligencia artificial está documentado en [USO_IA.md](USO_IA.md).
