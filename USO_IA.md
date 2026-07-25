# Uso de inteligencia artificial

## Alcance de uso

Utilicé un asistente de programación basado en IA como herramienta de apoyo durante algunas actividades de análisis y revisión. La aceptación de los cambios fue mi responsabilidad como desarrollador.

## Actividades apoyadas por IA

La IA se utilizó principalmente para:

- Contrastar la implementación con los requerimientos del reto.
- Proponer e implementar casos de prueba adicionales y escenarios límite.
- Revisar la implementación de JWT, Swagger, ETag, idempotencia y concurrencia.
- Generar borradores de documentación técnica.
- Ayudar a localizar inconsistencias entre contratos, código y pruebas.
- Verificar si se cubren todos los requerimientos planteados.

Las sugerencias se revisaron antes de incorporarse. Cuando una propuesta no correspondía con el alcance o con las decisiones del proyecto, se modificó o descartó.

## Prompts

Los prompts se enfocaron en solicitar una segunda revisión técnica sobre trabajo previamente definido o implementado:

```text
Revisa la especificación de AGENTS.md y contrástala con la solución ShopCore.
Señala desviaciones funcionales, riesgos de seguridad o inconsistencias de contrato.
Entrega observaciones priorizadas para que pueda evaluarlas antes de modificar el código.
```

```text
Revisa la cobertura de pruebas existente y señala qué escenarios obligatorios aún
no están cubiertos: autenticación, autorización, ETag/If-Match, idempotencia,
stock insuficiente, propiedad de órdenes y concurrencia.
```

```text
Propón casos unitarios para los controladores de autenticación, productos, órdenes
y health check. Incluye resultados HTTP, headers relevantes y propagación de
identidad, roles y comandos hacia la capa de aplicación.
```

```text
Audita la estrategia transaccional de creación de órdenes. Revisa el nivel de
aislamiento, el locking de Idempotency-Key y la actualización condicional de stock.
Indica cualquier escenario que pudiera causar sobreventa o procesamiento duplicado.
```

```text
Revisa el manejo global de errores y confirma que las excepciones de negocio se
representen con ProblemDetails, sin exponer stack traces, credenciales, tokens,
cadenas de conexión o detalles internos.
```

## Decisiones y trabajo realizado por el desarrollador

Como desarrollador fui responsable de:

- Interpretar los requerimientos y definir el alcance final.
- Diseñar y mantener la arquitectura por capas.
- Definir entidades, DTOs, contratos y modelo de persistencia.
- Decidir la estrategia de autenticación y autorización.
- Implementar y revisar la lógica de negocio.
- Evaluar las sugerencias recibidas antes de aplicarlas.
- Corregir propuestas que no coincidían con el contrato vigente.
- Ejecutar la aplicación y revisar su comportamiento.
- Validar los resultados de compilación y de las pruebas.
- Aprobar la versión final del código y la documentación.

## Correcciones realizadas durante la revisión

Durante el desarrollo identifiqué y corregí, con apoyo del análisis de la herramienta:

- La falta de generación del archivo XML utilizado por Swagger.
- La configuración inicial de la base usada por las integration tests.
- La estructura y cobertura de los proyectos de pruebas.
- La dependencia accidental de un feed NuGet privado.
- Información duplicada o contradictoria en la documentación.

## Validación

La validación final fue realizada por el desarrollador mediante:

- Revisión del código y de los contratos HTTP.
- Compilación de la solución.
- Ejecución de unit tests.
- Ejecución de integration tests sobre SQL Server.
- Verificación de JWT, roles y propiedad de recursos.
- Revisión de ProblemDetails, ETag e idempotencia.
- Pruebas de concurrencia para comprobar que el stock no quede negativo.

La IA se utilizó como apoyo y segunda revisión; la responsabilidad técnica y la autoría final del proyecto corresponden al desarrollador.
