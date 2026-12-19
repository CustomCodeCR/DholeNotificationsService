## [2.1.5] - 2026-12-19

- Suppress obsolete manual-opening events and pending SMTP deliveries. Render confirmed automatic-opening and existing-case linkage in corporate layout.

## [2.1.4] - 2026-12-15

- Align component and native build metadata with coordinated Dhole 7.9.5 recovery; preserve existing application behavior and require CI/staging before production promotion.

## [2.1.3] - 2026-12-14

- Report actual notification dispatch and Redis stream cycle readiness with bounded local evidence, including failures and idle cycles. Reuse existing native health checks. CI/staging pending.

## [2.1.2] - 2026-12-13

- Align HTTP/1 and HTTP/2 request header limits with the bounded 128 KiB granular JWT budget used by Gateway and Auth. Retain all existing authorization, realtime and request body limits. CI/staging pending.

## [2.1.1] - 2026-12-13 (reconciliation candidate)

- Preserve master verified build, artifact, lease, production branch and SLO safeguards; restore dedicated production PR build/test workflow. Retain granular NotificationsHub and owner ACL, SMTP safeguards, and release provenance. CI and coordinated staging pending.

## [2.1.0] - 2026-12-12 (partial candidate; not deployable)

- Batch 40: require the Notifications-specific machine route inventory capability and explicit authentication; deny human, legacy, wildcard and conflicting subject claims. Preserve inbox, message, template and SignalR contracts. Coordinated Gateway CI and authenticated staging pending.

## [2.0.0] - 2026-12-12 (partial candidate; not deployable)

- Require independent SignalR ticket, negotiate, transport, subscribe and unsubscribe scopes; retain resource-owner checks and close connections on authentication expiration.

- Require separate personal inbox list, unread-count, read and read-all scopes while retaining recipient identity constraints; no change to SignalR transport or delivery.

- Require six independent administrative message and history endpoint scopes; preserve credential delivery and recipient-owned inbox until separately migrated. Retain existing REST and realtime contracts.

- Require granular signature list and subscription scopes for the fixed Content module SignalR topic, retaining owner REST validation for delivery.
- Add independent list/detail/create/edit/activation/delete permissions for notification templates; existing REST contracts unchanged; Auth and Web migration required.
- Breaking Courier realtime authorization candidate: require explicit list and subscription scopes on module join and delivery while preserving per-resource REST ACL, invalidation and existing other module behavior. Coordinated Auth/Courier/Web release and staging pending.

## [1.12.2] - 2026-12-09

- PATCH: El interruptor general de SMTP prevalece sobre la excepción histórica de prealertas; verificación de configuración staging antes de recrear los servicios. CI y staging pendientes.

## [1.12.1] - 2026-12-09

- PATCH: permitir habilitación específica de correo para prealertas operativas sin habilitar correos comerciales en staging; mantiene validación SMTP, idempotencia y protección contra reenvíos ambiguos. CI y staging pendientes.

## [1.12.0] - 2026-12-07 (candidate)

- Render access buttons from explicit system grants, using a closed system-code mapping and configured HTTPS URLs. No untrusted caller URLs. Legacy callers retain ERP links; Cloud/X4 require configuration.

## [1.11.2] - 2026-12-07 (candidate)

- Reuse the shared CorporateEmailLayout and inline white Castro Fallas logo for direct access-credentials emails; preserve the configured access URL and SMTP delivery without persisting temporary passwords. Add first-login steps and an encoded access button. System-specific routing remains pending authoritative Auth grants.

## [1.11.1] - 2026-12-05

- Require a single valid PDF for Courier assignment emails, including test assignments; reject missing or invalid attachments before SMTP and set explicit non-inline base64 MIME attachment encoding. Other notification types retain existing behavior.

## [1.11.0] - 2026-12-04 · DH-20261204-SIGNATURES-ONLY-2000

- Support fixed, owner-authorized corporate signature list invalidations through the existing NotificationsHub and Redis streams.
- Master 1.11.0 promoted the authenticated relay and fixed subscription with production approval interlocks and existing notification APIs.

## [1.10.0] - 2026-12-04

- Register Courier Redis resource stream and owner-authorized locker/sequence resources in existing NotificationsHub. Preserve fail-closed runtime flags and all previous audiences. CI/staging pending.

## [1.9.6] - 2026-12-03

- Relay owner-targeted profile invalidations via the existing private SignalR notification channel without creating inbox entries. No preference or image payload.

## [1.9.5] - 2026-12-01

- Selectively backport hosted exact-image builds, verified artifact download with retry, host lease, dedicated runner and SLO telemetry. Preserve master business baseline and runtime gates.

## [1.9.4] - 2026-12-01

- Offload staging image build and existing predeploy tests to GitHub-hosted CI, verify exact commit artifacts and retain existing host lease and runtime validation. Candidate only; production unchanged.

## [1.9.3] - 2026-12-01

- Route staging/production jobs to dedicated runner pools, coordinate shared host deployment leases and remove per-deploy image pruning. Preserve health checks, migrations and runtime contracts.

## [1.9.2] - 2026-12-01

- Use persistent local base-image and BuildKit cache on automatic staging deployments; refresh upstream base images on manual runs. Bound infrastructure clone and pre-deployment image builds, preserve existing tests and migration checks, and record end-to-end 300-second SLO including runner queue when available.

## [1.9.1] - 2026-11-23 (DH-20261123-EMAIL-BRAND-433 · identidad Castro Fallas en correos)

- PATCH: reemplaza verde por rojo corporativo #A80E18 en la plantilla compartida de Notifications, con títulos y textos en tonos neutros.
- Integra logo blanco Castro Fallas en PNG mediante CID con recurso embebido y MIME image/png; no requiere cargar imágenes remotas.
- Mantiene la funcionalidad actual de enlaces, adjuntos, seguridad SMTP y deduplicación; agrega pruebas de plantilla y recurso embebido.
- Global 1.121.1; CI/staging pendientes; master requiere validación previa.

## [1.9.0] - 2026-11-23 (DH-20261123-EMAIL-TEMPLATES-432 · Plantilla corporativa de correo)

- MINOR: formato HTML corporativo común para correos de Notifications (Pricing, CRM, operaciones y demás eventos), con título, contexto, enlaces y pie consistentes para Outlook y Gmail.
- Preserva documentos HTML completos ya diseñados, conserva los adjuntos y evita encapsulados múltiples en reintentos.
- Mantiene separados los avisos de sistema y los correos; agrega pruebas de escape HTML, links e idempotencia.
- Global 1.121.0. Compilación, CI y pruebas de staging pendientes; producción no autorizada.

## [1.8.0] - 2026-11-20 (DH-20261120-VERSION-NOTICES-361 · sincronización de configuración de avisos)

- MINOR: consume los eventos persistentes `auth.version_update_notifications.changed` por Redis Streams y envía invalidaciones ligeras a través del bus existente de SignalR, exclusivamente al grupo validado del usuario.
- El cambio global genera eventos individuales en Auth; Notifications no utiliza `Clients.All`, no registra mensajes de configuración en la bandeja ni revela preferencias de terceros.
- Reintentos idempotentes con ID estable; reconexiones y eventos perdidos recuperables mediante consulta autenticada periódica de Auth desde DholeWeb.
- DholeNotificationsService 1.7.0 → 1.8.0; DholeAuthService 1.17.0; DholeWeb y DholeSystem 1.107.0. Pruebas CI y E2E staging pendientes, producción no autorizada.

## [1.7.0] - 2026-11-14 (API Manager discovery)

- MINOR: catálogo autenticado de rutas REST de Notifications para Dhole API Manager, solo metadatos y sin entregar notificaciones.
- Global Dhole 1.56.0; mantiene SignalR y notificaciones.

## [1.6.1] - 2026-11-11

- PATCH DH-20261111-PRICING-OPENING-ATTACHMENTS-084: amplía a 30 el límite de archivos adjuntos para correos de apertura de trámite, conservando validación de nombre, contenido, SMTP y protección contra reintentos ambiguos.
- Coordinado con DholePricingService 1.10.1 y DholeSystem 1.25.1; CI/staging pendientes, sin cambio a REST, realtime ni esquema de datos.

# Changelog

## [1.6.0] - 2026-11-10

- MINOR DH-20261110-CRM-LEAD-DUPLICATE-083: Formatea y entrega notificaciones crm.lead.duplicate.v1 con el prospecto y vendedor responsable, preservando el procesamiento idempotente de Redis Streams.
- Ecosistema Dhole 1.25.0; validaciones CI y staging pendientes. Sin despliegue de producción aprobado.

## [1.5.0] - 2026-11-09 (candidate: realtime crítico Auth/Notifications)

- MINOR: reenviar los eventos auth.security.changed.v1 hacia el grupo validado del usuario en el NotificationsHub existente, sin crear hubs paralelos ni propagar credenciales. Validación estricta de producer/usuario/sesión y pruebas de seguridad.
- Ecosistema candidato 1.17.0, release `DH-20261109-RT-CRITICAL-056`. Sin merge a develop/master, despliegue o certificación WSS multiusuario. CI y staging pendientes.


## [1.4.1] - 2026-11-09

- PATCH: allow one fixed metadata-only config.catalog-list subscription in existing NotificationsHub. Owner ACL validates authenticated access to the Config catalog select; arbitrary identifiers remain rejected and no record data is broadcast.
- Staging workflow uses DholeSystem/develop. Ecosystem 1.15.2; production unchanged.


## [1.4.0] - 2026-11-09 (NotificationsHub universal realtime pilot; candidate)

- MINOR: Reuse existing NotificationsHub and ticket transport for secured resource subscriptions, Redis stream invalidation relay and traditional notificationReceived delivery; not staged or audited yet.
- Ecosystem candidate 1.14.0 / 16 Dhole repositories, release `rt-20261107-01` in isolated branch `feature/rt-notificationshub-20261109-01`.
- Staging deployment, operational audit and final integration remain pending. Production flags OFF.


## [1.3.6] - 2026-11-08 (Dhole realtime coordinated hardening)

- PATCH 1.13.15 ecosystem release alignment with F2/F6 AOF read-only checks and F10 branch-preservation fix. Service candidate unchanged; realtime flags OFF and gates F6–F10 not formally approved.



## [1.3.5] - 2026-11-08 (F9 candidate)

- PATCH de versionamiento universal Dhole 1.13.14. Excepción F3 limitada a revisión de código con pruebas TLS/WSS aisladas; sin aprobación de staging, cambios funcionales ni despliegue.



## [1.3.4] - 2026-11-08 (release candidato F3)

- Actualización PATCH de metadatos y versión global 1.13.13 asociada al ensayo automático HTTPS/WSS de Gateway, sin cambios funcionales adicionales; ramas principales intactas.



## [1.3.3] - 2026-11-08 (F6/F9 staging-audit candidate)

- Sincroniza Dhole Realtime `rt-20261107-01` a versión global `1.13.12` tras incorporar auditoría real de persistencia en staging. PATCH 1.3.2 → 1.3.3; no modifica rutas, eventos, datos, contratos REST ni flags. No se fusiona hasta completar gates formales.



## [1.3.2] - 2026-11-08 (candidato F9, sin publicar)

- Sincroniza release global `rt-20261107-01` a `1.13.11` tras resolver los hallazgos de CI de Config, Reports y Gateway. Bump PATCH de DholeNotificationsService `1.3.1` a `1.3.2`, sin modificar REST, eventos, precios ni datos; flags realtime OFF y PR F9 aún DRAFT.



## [1.3.1] - 2026-11-08 (candidato F9, sin publicación)

- Sincroniza metadatos de versión global del batch Dhole Realtime `rt-20261107-01` a `1.13.10`; actualización PATCH independiente de DholeNotificationsService `1.3.0` → `1.3.1`. No cambia contratos REST, datos, lógica de negocio ni flags; requiere gates F0–F8 y CI de SHA final antes de merge.



## [1.3.0] - 2026-11-08 (candidato F6.03, SIN PUBLICAR)

- Preserva el Hub de notificaciones SignalR existente y el inbox REST persistente; no duplica NotificationHub con el Gateway universal.
- Endurece asociación de conexiones a grupos autenticados de usuarios Guid válidos; prohíbe grupos de audiencia construidos desde claims arbitrarios.
- Relay Redis Pub/Sub a SignalR usa canal acotado y procesamiento secuencial, sin tareas fire-and-forget; ante saturación el inbox REST sigue siendo fuente autoritativa.
- Pruebas de aislamiento de destinatarios y rechazo de notificaciones inválidas con CI aislado, pendiente de gate real F6.03.
- Versión componente 1.2.1 -> 1.3.0, ecosistema global candidato 1.13.0; sin despliegues ni escritura en develop/master.


## [1.2.1] - 2026-11-05

- Consolida SemVer por componente y despliegues automáticos a staging/producción por push.
- Sincroniza versión nativa y manifiesto del release global Dhole.


### Notas conservadas de master


- Actualiza versión SemVer del componente y metadatos del ecosistema Dhole 1.3.1.
- Garantiza despliegues por push en master/develop y preserva las comprobaciones CI.


## [1.2.0] - 2026-11-05

- Incorporates universal Dhole SemVer policy with GitHub Actions checks.
- Synchronizes service assembly metadata with the ecosystem version.
- Adds permanent Codex instructions and coordinated release requirements.
