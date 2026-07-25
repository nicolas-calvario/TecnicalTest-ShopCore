# ShopCore API

## Requerimientos

### Plataforma y arquitectura

- ASP.NET Core Web API sobre .NET 10 LTS.
- Arquitectura por capas: `Api`, `Application`, `Domain` e `Infrastructure`.
- Entidades de dominio separadas de los DTOs HTTP.
- Entity Framework Core con SQL Server.
- Swagger / OpenAPI mediante Swashbuckle.
- DataAnnotations para validación.
- xUnit, Moq, `WebApplicationFactory` y Testcontainers.

### Autenticación y autorización

- Autenticación JWT Bearer mediante `Authorization: Bearer <token>`.
- `POST /api/auth/register` recibe `name`, `email`, `password` y `role`.
- `role` es obligatorio y solo admite `Admin` o `Customer`.
- `POST /api/auth/login` recibe `email` y `password` y devuelve un JWT.
- Las contraseñas deben almacenarse mediante hash.
- `Admin` administra productos, inventario y consulta cualquier orden.
- `Customer` consulta el catálogo, crea órdenes y consulta únicamente sus órdenes.
- Los requests no deben aceptar propiedades fuera del contrato.

### Productos

- Campos: `sku`, `name`, `price`, `stock` y `category`.
- `sku` es único.
- `price` y `stock` no pueden ser negativos.
- El catálogo es público y paginado.
- La consulta individual requiere JWT.
- Crear, actualizar, eliminar y ajustar stock requiere `Admin`.
- `PUT /api/products/{id}` requiere `If-Match`.
- `Products.RowVersion` se expone como ETag.
- Un ETag obsoleto devuelve `412 Precondition Failed`.
- La ausencia de `If-Match` devuelve `428 Precondition Required`.

### Órdenes

- Crear una orden requiere rol `Customer` e `Idempotency-Key`.
- La entrada contiene únicamente `productId` y `quantity`.
- Debe existir al menos un item y cada cantidad debe ser positiva.
- No se permiten productos duplicados en la misma orden.
- Los precios y el total se calculan en el servidor.
- La orden, sus items, la idempotencia y el descuento de stock se guardan en una transacción.
- El descuento usa una actualización condicional que impide stock negativo.
- Stock insuficiente devuelve `409 Conflict` con `productId` y `available`.
- Repetir la misma clave y request devuelve la misma orden sin descontar stock nuevamente.
- Reutilizar la clave con otro request devuelve `409 Conflict`.
- `Customer` solo consulta sus órdenes; `Admin` puede consultar cualquiera.

### Persistencia

- Tablas: `Users`, `Products`, `Orders`, `OrderItems` e `IdempotencyRequests`.
- Restricciones e índices deben impedir correos, SKU y claves idempotentes duplicadas.
- `Products.RowVersion` es token de concurrencia.
- La creación de órdenes usa aislamiento `Serializable`.
- La idempotencia se protege mediante el índice único `(UserId, IdempotencyKey)` y locking.
- La base se inicializa mediante el script SQL de `shopcore-database`.

### Errores, documentación y observabilidad

- Validaciones devuelven `400` o `422` con detalle.
- Los errores usan ProblemDetails.
- No exponer stack traces, excepciones internas, hashes, contraseñas, tokens o cadenas de conexión.
- Swagger incluye comentarios XML, ejemplos y botón **Authorize** para JWT Bearer.
- Logging estructurado mediante `ILogger`.
- `GET /health` es público y comprueba la conectividad con SQL Server.
- El uso de IA se documenta en `USO_IA.md`.

### Testing

- Unit tests para dominio, infraestructura y controladores.
- Integration tests con `WebApplicationFactory`.
- Las pruebas de integración usan SQL Server real mediante Testcontainers.
- Docker debe estar disponible al ejecutar la suite completa.

## Criterios de aceptación

- [ ] La solución compila sobre .NET 10 LTS sin errores.
- [ ] La arquitectura mantiene separadas las cuatro capas.
- [ ] Entidades y DTOs están separados.
- [ ] Registro recibe `name`, `email`, `password` y `role`.
- [ ] Registro valida que el rol sea `Admin` o `Customer`.
- [ ] Correo duplicado devuelve `409`.
- [ ] Login válido devuelve un JWT Bearer.
- [ ] Endpoint protegido sin token devuelve `401`.
- [ ] Swagger muestra el botón **Authorize**.
- [ ] Los errores usan ProblemDetails y no exponen datos sensibles.
- [ ] `Customer` no puede crear productos.
- [ ] `Admin` puede crear productos.
- [ ] SKU duplicado devuelve `409`.
- [ ] Precio y stock negativos son rechazados.
- [ ] Consulta individual de producto devuelve el header `ETag`.
- [ ] Actualización sin `If-Match` devuelve `428`.
- [ ] Actualización con ETag válido devuelve `200` y un nuevo ETag.
- [ ] Actualización con ETag obsoleto devuelve `412`.
- [ ] Crear orden sin `Idempotency-Key` devuelve `428`.
- [ ] Orden sin items o con cantidades inválidas devuelve `422`.
- [ ] Orden válida devuelve `201` y calcula el total en el servidor.
- [ ] Stock insuficiente devuelve `409` con detalle de negocio.
- [ ] Repetir una orden con la misma clave no crea otra orden ni descuenta nuevamente.
- [ ] La misma clave con un request diferente devuelve `409`.
- [ ] Un cliente no puede consultar órdenes de otro cliente.
- [ ] Dos órdenes concurrentes sobre el mismo stock no sobrevenden.
- [ ] La orden y el descuento de stock son atómicos.
- [ ] `GET /health` devuelve el estado de SQL Server.
- [ ] Existen unit tests de dominio, infraestructura y controladores.
- [ ] Existen integration tests con `WebApplicationFactory`.
- [ ] La suite completa pasa sin pruebas fallidas.
- [ ] `README.md` indica la versión de .NET y cómo ejecutar el proyecto.
- [ ] `USO_IA.md` documenta el uso de inteligencia artificial.
