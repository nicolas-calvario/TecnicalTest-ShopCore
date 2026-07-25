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

### Productos incluidos para pruebas

El script de inicialización agrega dos productos de demostración exclusivamente para facilitar pruebas manuales desde Swagger o Postman:

| SKU | Nombre | Precio | Stock | Categoría |
|---|---|---:|---:|---|
| `SKU-001` | Teclado | 499.00 | 50 | Periféricos |
| `SKU-002` | Mouse | 299.00 | 100 | Periféricos |

La inserción es idempotente: el script no vuelve a crear un producto si su SKU ya existe. Estos registros no representan datos productivos.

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

## Extras

### Reservas de stock

Los clientes pueden reservar inventario durante 15 minutos:

```http
POST /api/order-reservations
Idempotency-Key: reserve-001

{
  "items": [
    { "productId": "11111111-1111-1111-1111-111111111111", "quantity": 2 }
  ]
}
```

Una reserva activa se confirma o cancela con:

```http
GET    /api/order-reservations?status=Active&limit=20&cursor={nextCursor}
POST   /api/order-reservations/{id}/confirm
DELETE /api/order-reservations/{id}
GET    /api/order-reservations/{id}
```

El listado devuelve exclusivamente las reservaciones del `Customer` autenticado. La confirmación requiere otro `Idempotency-Key`. Un proceso en segundo plano expira las reservas vencidas y devuelve el stock exactamente una vez.

### Outbox y webhook

Cada orden confirmada inserta un evento `order.confirmed` en `OutboxMessages` dentro de la misma transacción. Otro proceso lo entrega con reintentos y los headers `X-ShopCore-Event`, `X-ShopCore-Delivery` y `X-ShopCore-Signature`.

Configura el destino antes de iniciar Docker:

```powershell
$env:ORDER_CONFIRMED_WEBHOOK_URL="https://example.com/webhooks/orders"
$env:WEBHOOK_SIGNING_SECRET="un-secreto-seguro"
iniciar-shopcore.cmd
```

Si no se configura una URL, los eventos permanecen pendientes en el outbox.

### Paginación por cursor

El catálogo y las órdenes usan cursores opacos:

```http
GET /api/products?limit=20&cursor={nextCursor}&category=Peripherals
GET /api/orders?limit=20&cursor={nextCursor}&status=Confirmed
```

Las respuestas contienen `items`, `nextCursor` y `hasMore`. El cursor queda asociado a los filtros y al usuario que lo generó.

## Uso de IA

El uso de inteligencia artificial está documentado en [USO_IA.md](USO_IA.md).
