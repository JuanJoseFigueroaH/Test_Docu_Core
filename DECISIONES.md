# DocuCore — Decisiones Arquitecturales

> 24 decisiones. Cada una: Decisión → Justificación → Compromiso aceptado.

## AD-001 Hexagonal Architecture Única
Un solo hexágono para todo el backend. Contexto acotado único; separar por módulo duplicaría abstracciones sin beneficio.

## AD-002 MediatR para CQRS
MediatR como dispatcher con pipeline behaviors (validación, logging, rendimiento). Maduro, con licencia Apache 2.0. Migrable a dispatcher propio si se necesita.

## AD-003 EAV Tipado (TextValue, NumberValue, DateValue, OptionId)
Columnas tipadas con índices filtrados en SQL Server. Alternativas descartadas: JSON (pobre indexación), EAV clásico (todo strings), tablas dinámicas (DDL en runtime). Más JOINs que JSON pero correcto y performante para Req B.

## AD-004 Consecutivos con UPDLOCK + ROWLOCK por Fila
Tabla `RecordCounters` con `UPDLOCK+ROWLOCK` en la misma transacción que el INSERT del expediente. Serializa solo por RecordType; paralelo entre tipos. Cero duplicados/gaps bajo 50 concurrentes (Req A).

## AD-005 Versionado Inmutable con FieldKey Estable
Cada evolución crea nueva versión; expedientes referencian su versión de creación permanentemente. FieldKey permite búsqueda cross-versión (Req C).

## AD-006 ProblemDetails (RFC 9457)
Todos los errores API retornan ProblemDetails JSON. Estándar de industria, legible por máquinas.

## AD-007 Redis Solo como Caché
Redis exclusivamente para caché. Todas las escrituras van primero a SQL Server — nunca fuente de verdad.

## AD-008 Objetos SQL en Migraciones EF Core
SPs, vistas y funciones creados vía `migrationBuilder.Sql()`. Archivos `.sql` standalone como documentación. Migraciones son la fuente única de verdad del esquema.

## AD-009 PK Compuesta para RecordFieldValues
`(RecordId, FieldDefinitionId)` — impone un valor por campo por expediente a nivel de base de datos.

## AD-010 Central Package Management
`Directory.Packages.props` centraliza versiones NuGet. Sin drift entre proyectos src y test.

## AD-011 EntityState Explícito para Evolución de Agregados
`TrackNewVersion()` marca entidades nuevas como `Added`. EF Core puede inferir `Modified` para hijos nuevos en grafos ya rastreados, causando `DbUpdateConcurrencyException`.

## AD-012 Azure SQL Edge para Tests en ARM64
Testcontainers usa Azure SQL Edge (nativo ARM64, ~15s startup) en vez de SQL Server 2022 (emulación x86, ~2min). CI en x86 debe usar la imagen completa.

## AD-013 Serialización con Tipo Runtime para ValidationProblemDetails
`JsonSerializer.Serialize(pd, pd.GetType(), opts)` preserva el diccionario `Errors` que se pierde con serialización estática como `ProblemDetails` base.

## AD-014 Validación de Campos vía Strategy Pattern
Un `IFieldValidator` por FieldType (Text, Number, Date, Boolean, List) resuelto por factory DI. Singletons sin estado. OCP: nuevos tipos sin modificar existentes. Independiente de cultura.

## AD-015 RecordDto Enriquecido con Metadatos de Tipo/Versión
`RecordMapper.ToDto()` resuelve labels, tipos y opciones en tiempo de lectura. Evita desnormalización manteniendo escrituras simples.

## AD-016 ADO.NET Dynamic SQL para Búsqueda Avanzada (Req B)
SQL dinámico parametrizado con operadores/columnas de whitelist. COUNT + página en un solo round-trip vía `NextResultAsync`. Índices covering `(FieldDefinitionId, TypedValue) INCLUDE (RecordId)`. Alternativas descartadas: EF Core (no compone JOINs EAV), Dapper (sin beneficio material), SP (difícil evolución con filtros variables). Mediana 1691ms en Docker/ARM; esperado <500ms en SQL Server 2022 dedicado.

## AD-017 Asignación Transaccional de Consecutivos (Req A)
`usp_AllocateRecordSequence` con `UPDLOCK+ROWLOCK` + OUTPUT clause, dentro de transacción EF Core explícita (SP + Record INSERT + field values + idempotency). `IExecutionStrategy.ExecuteAsync` para compatibilidad con reintentos. ~5-15ms/req, ~65-200 rec/s por tipo.

## AD-018 Versionado Inmutable con Ciclo Draft/Publish (Req C)
Draft → Published → Superseded. Una sola versión Published y un solo Draft por RecordType. Expedientes referencian su versión permanentemente. Sin migración automática de datos. RowVersion previene publicaciones concurrentes. Alternativas descartadas: mutación in-place (pierde contexto histórico), copy-on-write con diff (merge complejo), Event Sourcing (complejidad masiva). Overhead: ~25KB/versión, negligible.

## AD-019 Documentos: Consistencia Two-Phase Storage
(1) Guardar en temp, (2) commit DB, (3) mover a permanente, (4) actualizar StorageStatus. StorageKey generado por servidor (GUID). Validación PDF con PdfPig (magic bytes + estructura + páginas). SHA-256. Límite 20 MiB. No incluye antimalware (control de producción). Alternativas descartadas: single-phase (archivos huérfanos), outbox (delay), saga (race conditions).

## AD-020 Redis Cache Aside con Protección Stampede
TTLs: tipos 60min, versiones inmutables 24h, listas 30min. Nunca caché para punteros de versión actual ni resultados de búsqueda. `SemaphoreSlim` per-key (per-proceso). Invalidación post-commit vía SCAN prefix. Fallback graceful: Redis caído no rompe funcionalidad.

## AD-021 Seguridad, Observabilidad y Resiliencia
JWT HMAC-SHA256 con 3 usuarios evaluadores (Admin/Editor/Reader). Controles implementados: FluentValidation, SQL injection prevention, path traversal prevention, rate limiting (500 req/10s), security headers OWASP, correlation IDs, OpenTelemetry tracing+metrics, Serilog estructurado, health checks (live/ready). Controles de producción no implementados: TLS, WAF, antimalware, secret management, distributed rate limiting.

## AD-022 Alineación Frontend–Backend
Auditoría sistemática corrigió todos los modelos TypeScript contra DTOs C# reales. Auth, RecordType, Record, Document, Search, Versioning — todos los componentes actualizados. Verificado: `ng build` OK, 82/82 Vitest, ESLint 0 errores.

## AD-023 Estrategia de Testing Frontend
Vitest para lógica pura (82 tests, <5s), Playwright para E2E (5 specs). Sin TestBed por fricción JIT con Vitest 5 + Angular 22. Total proyecto: 487+ tests.

## AD-024 Docker Compose Single-Command
`docker compose up --build` levanta 5 servicios: SQL Server 2022, Redis 7, .NET 8 API, Angular/nginx, migrations/seed. Cadena de dependencias con health checks. EF migrations en startup del API. Seed idempotente. 200K records como perfil separado. Usuario non-root. nginx como gateway. No production-ready: contraseñas por defecto, sin TLS, sin secret management.
