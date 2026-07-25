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

- SDK de .NET 10.
- Docker Desktop o un motor compatible con Docker Compose.

## Iniciar SQL Server

```powershell
cd shopcore-database
docker compose up -d --build
cd ..
```

La documentación específica de la base de datos está en `shopcore-database/README.md`.

## Ejecutar la API

```powershell
dotnet restore ShopCore\ShopCore.slnx --source https://api.nuget.org/v3/index.json
dotnet run --project ShopCore\src\ShopCore.Api\ShopCore.Api.csproj
```

Direcciones predeterminadas:

- Swagger: `https://localhost:7137/swagger`
- API HTTP: `http://localhost:5136`
- Health check: `https://localhost:7137/health`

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
