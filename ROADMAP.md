# CarStop-API — Parallel Multi-Agent Rebuild Roadmap

This roadmap coordinates the complete rebuild of **CarStop-API** into **ASP.NET Core (C#)** using **Clean Architecture**, **MySQL**, and **Redis**. It is structured so **multiple autonomous AI agents (or engineers) can work concurrently** in isolated vertical slices without merge conflicts or circular blockers.

- **Architecture & Coding Rules**: [AGENTS.md](./AGENTS.md)
- **Wire-Contract Baseline (125 Operations)**: [docs/swagger.json](./docs/swagger.json)

---

## 1. Execution Topology & Dependency Graph

Work is divided into a **single sequential foundation gate (`Phase 0`)**, followed by **three parallel execution waves (`12 Workstreams`)** covering all **125 OpenAPI operations**, and a final **convergence phase (`Phase 4`)**.

```mermaid
flowchart TD
    P0["Phase 0: WS-00 Foundation, Auth Plumbing & Domain/Schema Baseline"]

    subgraph W1["Wave 1 — Core Identity, Facilities, Promo & Media (6 Parallel Agents | 78 Endpoints)"]
        WS01["WS-01: Media & SMTP Mail (3)"]
        WS02["WS-02: Backoffice Auth & Users (16)"]
        WS03["WS-03: Private Parking Lots (10)"]
        WS04["WS-04: Municipal Parking & Sensors (15)"]
        WS05["WS-05: Mobile App Users & Vehicles (17)"]
        WS07["WS-07: Campaigns & Vouchers (17)"]
    end

    subgraph W2["Wave 2 — Transactional Flows & External Integrations (4 Parallel Agents | 36 Endpoints)"]
        WS06["WS-06: Partner Waiting List (8)"]
        WS08["WS-08: Parking Records & Barrier Flows (12)"]
        WS09["WS-09: Payments, Cards, Asaas & WS (10)"]
        WS11["WS-11: Tickets & INDIGO Scraper (6)"]
    end

    subgraph W3["Wave 3 — Real-Time Telemetry & Analytics (2 Parallel Agents | 11 Endpoints)"]
        WS10["WS-10: GPS Journey & Geofence Tracking (9)"]
        WS12["WS-12: Revenue & Traffic Dashboard (2)"]
    end

    P4["Phase 4: Contract Parity Verification, E2E Tests & Hardening"]

    P0 --> WS01 & WS02 & WS03 & WS04 & WS05 & WS07
    WS01 & WS02 & WS03 --> WS06
    WS03 & WS04 & WS05 --> WS08
    WS03 & WS05 & WS07 & WS08 --> WS09
    WS03 --> WS11
    WS03 & WS05 & WS08 & WS09 --> WS10
    WS03 & WS08 & WS09 --> WS12
    WS04 & WS06 & WS10 & WS11 & WS12 --> P4
```

> [!TIP]
> Because `Phase 0` freezes the core `Domain` entities, shared interfaces, and initial EF Core MySQL schema, advanced agent swarms using mocked/stubbed cross-module interfaces (`IEmailService`, `IParkingAvailabilityCache`, `IPaymentNotificationHub`) can even start **Wave 2** and **Wave 3** workstreams immediately after `Phase 0`, running integration wiring once upstream Wave 1 tracks merge.

---

## 2. Multi-Agent Coordination Protocol (Conflict-Free Rules)

Every agent assigned to a workstream (`WS-XX`) **must** follow these rules to guarantee zero git merge conflicts:

### 2.1 Strict Vertical-Slice Directory Ownership
After `Phase 0` merges, each agent creates/edits files **only** inside its assigned `<Module>` directories:

```text
src/
├── Domain/<Module>/                         # Module-specific domain services, specifications, or value objects
├── Application/<Module>/                    # Commands, Queries, Handlers, DTOs, Validators
├── Infrastructure/<Module>/                 # Repositories, Redis stores, External HTTP adapters, ModuleInstaller
└── WebApi/Controllers/<Module>/             # Thin ASP.NET Core Controllers & wire-compatible Request/Response contracts
tests/
└── CarStop.Tests/<Module>/                  # Unit & integration tests scoped to the module
```

### 2.2 Zero-Touch Composition Root (`IModuleInstaller`)
- **Never edit `Program.cs` or shared `DependencyInjection.cs` inside `WS-01`..`WS-12`.**
- `Phase 0` introduces an assembly-scanned `IModuleInstaller` interface (`void Install(IServiceCollection services, IConfiguration configuration)`). Each workstream registers its own handlers, repositories, and adapters in `src/Infrastructure/<Module>/<Module>Installer.cs`.

### 2.3 EF Core & Database Migration Discipline
- `Phase 0` defines all 15 core `Domain` aggregates/enums from [AGENTS.md](./AGENTS.md), configures `modelBuilder.ApplyConfigurationsFromAssembly(...)` in `CarStopDbContext`, and commits the **baseline initial MySQL migration** (`InitialCreate`).
- Feature agents query entities via `CarStopDbContext.Set<TEntity>()` inside their module repositories and **must not** regenerate `CarStopDbContextModelSnapshot.cs` concurrently. If a schema refinement is needed, document it in the PR and generate migrations only during a coordinated Wave sync checkpoint.

### 2.4 Redis Key Namespace Isolation
Each workstream owns a dedicated Redis key prefix to prevent key collisions:

| Prefix | Owner Workstream | Purpose & TTL Strategy |
| :--- | :--- | :--- |
| `auth:backoffice:blacklist:{jti}` | `WS-02` | Revoked backoffice session/JWT tokens (TTL = remaining token lifetime) |
| `cache:lots:public` / `cache:lots:{id}:free` | `WS-03`, `WS-08` | Public private-lot discovery list & live `freeLots` counter |
| `cache:public-lots:active` | `WS-04` | Active municipal spots & sensor-backed availability |
| `auth:app:reset:{token}` / `auth:app:blacklist:{jti}` | `WS-05` | Mobile password-reset tokens (15–30 min TTL) & logout revocation |
| `webhook:asaas:{eventId}` | `WS-09` | Asaas webhook event idempotency lock (24–72h TTL) |
| `tracking:journey:{journeyId}:heartbeat` | `WS-10` | Live GPS telemetry (`lat`, `lng`, `speed`, `lastPingAt`) + expiration TTL (`SIGNAL_LOST`) |
| `tracking:lot:{parkingLotId}:active` | `WS-10` | Set of active journey IDs per parking lot for fast dashboard polling |
| `cache:dashboard:{lotId}:{metric}:{hash}` | `WS-12` | Short-TTL (1–5 min) read-through cache for revenue and traffic aggregations |

### 2.5 Branching, Worktrees & Verification Command
- **Branch naming**: `feat/ws-<number>-<slug>` (e.g., `feat/ws-03-private-parking-lots`), ideally in isolated git worktrees (`workspace: "share"` or `"branch"`).
- **Pre-merge check**: Every agent must verify clean compilation and scoped tests (`dotnet build && dotnet test --filter FullyQualifiedName~<Module>`) and match HTTP status codes, pagination shapes, and property casing in [docs/swagger.json](./docs/swagger.json).

---

## 3. Phase 0 — Foundation & Domain/Schema Baseline (Sequential Gate)

### `WS-00` — Solution Scaffolding, Cross-Cutting Plumbing & Schema Freeze
- **Concurrency**: Single Lead/Architect Agent (blocks Wave 1).
- **Owned Paths**: Solution root (`CarStop.sln`, `Directory.Build.props`, `docker-compose.yml`), `src/Domain/Common/`, `src/Domain/Entities/`, `src/Domain/Enums/`, `src/Application/Common/`, `src/Infrastructure/Common/`, `src/Infrastructure/Persistence/`, `src/WebApi/Program.cs`, `src/WebApi/Middleware/`.
- **Checklist**:
  - [ ] Initialize `.NET` solution with `Domain`, `Application`, `Infrastructure`, `WebApi`, and `CarStop.Tests` projects enforcing strict Clean Architecture project references.
  - [ ] Add `docker-compose.yml` provisioning **MySQL 8.0** and **Redis 7** with health checks.
  - [ ] Implement `IModuleInstaller` auto-discovery, `IUnitOfWork`, `IDateTimeProvider`, `ICacheService` (`StackExchange.Redis`), and global exception middleware returning legacy-compatible `{ "message": "string" }` JSON responses.
  - [ ] Configure **Dual-Realm Authentication & RBAC Policies**:
    - Backoffice realm (`UserRole`: `admin`, `client`, `user`) + `ICurrentBackofficeUser`.
    - Mobile App realm (`AppUser`) + `ICurrentAppUser`.
  - [ ] Define cross-module `Application` service interfaces (with default no-op/in-memory dev stubs): `IEmailService`, `IImageStorageService`, `IParkingAvailabilityCache`, `IPaymentNotificationHub`.
  - [ ] Implement all 15 `Domain` entities and 9 enums specified in [AGENTS.md](./AGENTS.md#4-core-domain-model), EF Core `IEntityTypeConfiguration<T>` classes (`DECIMAL(10,2)` for money, `DECIMAL(10,7)`/`(11,7)` for coordinates, JSON columns for schedules, global soft-delete filters on `AppUser` and `ParkingLot`, required indexes), and generate the baseline `InitialCreate` migration.

---

## 4. Wave 1 — Core Identity, Facilities, Promo & Media (6 Parallel Agents)

All 6 workstreams below unlock immediately once `WS-00` is merged and can run **100% simultaneously**.

### `WS-01` — Media Storage & Transactional Mail (`Images`) — *3 Endpoints*
- **Module Folder**: `Images` (+ `Infrastructure/Mail` & `Infrastructure/Storage`)
- **Dependencies**: `WS-00`
- **Scope**: Replace the `WS-00` stubs with production `SmtpEmailService` (`IEmailService`) and binary/disk/object `ImageStorageService` (`IImageStorageService`), plus UUID-based image upload, hash deduplication, and binary stream serving.
- **Endpoints ([docs/swagger.json](./docs/swagger.json))**:
  - [ ] `GET /images/` — List stored image metadata (`uuid`, `hash`, `mimetype`, `createdAt`, `createdBy`)
  - [ ] `POST /images/` — Multipart file upload returning `201 { uuid }`
  - [ ] `GET /images/{uuid}` — Stream image payload with stored `mimetype`

### `WS-02` — Backoffice Auth, Sessions, Account & Users (`BackofficeIdentity`) — *16 Endpoints*
- **Module Folder**: `BackofficeIdentity`
- **Dependencies**: `WS-00`
- **Scope**: Backoffice login/session JWT issuance, Redis token revocation, self-service account & password updates, CPF lookup, eager-loaded `withParkingLot` queries, parking feature flags (`hasTickets`, `hasRecords`), admin user CRUD, and owner (`client`) management of assigned lot operators (`user`).
- **Endpoints ([docs/swagger.json](./docs/swagger.json))**:
  - [ ] `POST /sessions/login`, `GET /sessions/me`
  - [ ] `GET /account`, `PATCH /account`, `PATCH /account/password`
  - [ ] `GET /users` (`?withParkingLot=`), `GET /users/{id}`, `GET /users/cpf/{cpf}`, `GET /users/me`, `GET /users/parking-config`
  - [ ] `POST /admin/user` (`?parkingId=`), `PATCH /admin/user/{id}`, `DELETE /admin/user/{id}`
  - [ ] `POST /client/user/{id}`, `PATCH /client/user/{id}`, `DELETE /client/user/{id}` (enforce lot ownership!)

### `WS-03` — Private Parking Lots & Discovery Cache (`PrivateParkingLots`) — *10 Endpoints*
- **Module Folder**: `PrivateParkingLots`
- **Dependencies**: `WS-00` (consumes `IImageStorageService` abstraction)
- **Scope**: Paginated & state-filtered lot queries, computed `isOpenNow` (from `OperatingSchedule`) and `freeLots` (`TotalLots - active records`, cached in Redis via `IParkingAvailabilityCache`), JSON + `multipart/form-data` creation/updates, role-scoped mutations (Admin: all fields; Owner: own lots; Operator: tariffs, grace period, and schedule only), and `[JsonPropertyName]` handling for legacy `"peding"` status wire values.
- **Endpoints ([docs/swagger.json](./docs/swagger.json))**:
  - [ ] `GET /parkingLots` (`?page=&limit=&state=`), `GET /parkingLots/{id}`
  - [ ] `GET /public/parkingLots` (Redis-cached public map discovery with `isOpenNow`, `freeLots`, `priceRange`)
  - [ ] `POST /admin/parkingLots`, `PATCH /admin/parkingLots/{id}`, `DELETE /admin/parkingLots/{id}`
  - [ ] `POST /client/parkingLots`, `PATCH /client/parkingLots/{id}`, `DELETE /client/parkingLots/{id}`
  - [ ] `PATCH /user/parkingLot/{id}`

### `WS-04` — Municipal Public Parking, Transport Departments & Sensors (`MunicipalParking`) — *15 Endpoints*
- **Module Folder**: `MunicipalParking`
- **Dependencies**: `WS-00`
- **Scope**: Admin CRUD for *Secretarias de Transporte* (`TransportDepartment`) and public street spots (`PublicParkingLot`), weekly + holiday `OperationalSchedule` open-status evaluator, Redis caching of active public spots, and high-throughput IoT sensor status ingestion (`204 No Content` + cache invalidation).
- **Endpoints ([docs/swagger.json](./docs/swagger.json))**:
  - [ ] `GET /transportDepartments`, `POST /transportDepartments`, `GET /transportDepartments/{id}`, `PATCH /transportDepartments/{id}`, `DELETE /transportDepartments/{id}`
  - [ ] `GET /publicParkingLots`, `POST /publicParkingLots`, `GET /publicParkingLots/{id}`, `PATCH /publicParkingLots/{id}`, `DELETE /publicParkingLots/{id}`
  - [ ] `GET /public/publicParkingLots`, `GET /public/publicParkingLots/{id}`, `PATCH /public/publicParkingLots/{id}`
  - [ ] `GET /public/sensors`, `PUT /public/sensors`

### `WS-05` — Mobile Driver Auth, Profiles & Vehicles (`AppUsers`) — *17 Endpoints*
- **Module Folder**: `AppUsers`
- **Dependencies**: `WS-00` (consumes `IEmailService` & `IImageStorageService` abstractions)
- **Scope**: Public driver signup (with optional initial vehicles), mobile login/logout with Redis token revocation, Redis-backed password-reset token generation & verification, `/app/users/me` composite profile (user info, vehicles, active parking state, masked credit cards), vehicle CRUD keyed by `(AppUserId, VehiclePlate)`, self soft-delete, and admin soft/force delete (`IgnoreQueryFilters()`).
- **Endpoints ([docs/swagger.json](./docs/swagger.json))**:
  - [ ] `POST /app/users`
  - [ ] `POST /app/users/login`, `POST /app/users/logout`, `POST /app/users/forgot-password`, `POST /app/users/reset-password`, `GET /public/reset-password`
  - [ ] `GET /app/users/me`, `PATCH /app/users/me`, `DELETE /app/users/me`
  - [ ] `POST /app/users/me/vehicles`, `PATCH /app/users/me/vehicles/{vehiclePlate}`, `DELETE /app/users/me/vehicles/{vehiclePlate}`
  - [ ] `GET /app/users`, `GET /app/users/{id}`, `PATCH /app/users/{id}`, `DELETE /app/users/{id}`, `DELETE /app/users/{id}/force`

### `WS-07` — Promotional Campaigns & Vouchers (`CampaignsAndVouchers`) — *17 Endpoints*
- **Module Folder**: `CampaignsAndVouchers`
- **Dependencies**: `WS-00`
- **Scope**: Admin CRUD for date-bounded promotional campaigns and minute-granting vouchers (`validityDays`, `minutesOffered`), plus driver browsing (`isCurrentlyActive`, `alreadyRedeemed`) and atomic voucher code redemption (`POST /app/users/vouchers/redeem`) creating `UserVoucher` records with `expiresAt`, `minutesGranted`, and `minutesUsed`.
- **Endpoints ([docs/swagger.json](./docs/swagger.json))**:
  - [ ] `POST /admin/campaigns`, `GET /admin/campaigns`, `GET /admin/campaigns/{id}`, `PUT /admin/campaigns/{id}`, `DELETE /admin/campaigns/{id}`
  - [ ] `POST /admin/vouchers/{campaignId}`, `GET /admin/vouchers/{campaignId}`, `GET /admin/vouchers`, `GET /admin/vouchers/{campaignId}/{id}`, `PUT /admin/vouchers/{campaignId}/{id}`, `DELETE /admin/vouchers/{campaignId}/{id}`
  - [ ] `GET /app/users/campaigns`, `GET /app/users/campaigns/{id}`
  - [ ] `GET /app/users/vouchers/available`, `POST /app/users/vouchers/redeem`, `GET /app/users/vouchers`, `GET /app/users/vouchers/{id}`

---

## 5. Wave 2 — Transactional Flows & External Integrations (4 Parallel Agents)

### `WS-06` — Partner Onboarding Waiting List (`WaitList`) — *8 Endpoints*
- **Module Folder**: `WaitList`
- **Dependencies**: `WS-00` (integrates cleanly with `WS-01` SMTP mail, `WS-02` `User`, `WS-03` `ParkingLot`)
- **Scope**: Public partner application submission, admin paginated review & partial edits, **transactional approval** (`POST /waitList/approve/{id}` accepting `{ latitude, longitude }` -> atomically creates `User` + `ParkingLot`, generates `tempPassword`, removes waitlist entry, and sends welcome email), rejection (`DELETE /waitList/denie/{id}` — preserve legacy spelling!), and mail diagnostics.
- **Endpoints ([docs/swagger.json](./docs/swagger.json))**:
  - [ ] `GET /waitList`, `POST /waitList`, `GET /waitList/{id}`, `PATCH /waitList/{id}`, `DELETE /waitList/{id}`
  - [ ] `POST /waitList/approve/{id}`, `DELETE /waitList/denie/{id}`
  - [ ] `GET /waitList/debug/mail`

### `WS-08` — Parking Sessions & Progressive Barrier Flows (`ParkingRecords`) — *12 Endpoints*
- **Module Folder**: `ParkingRecords`
- **Dependencies**: `WS-00`, `WS-03` (`IParkingAvailabilityCache` invalidation)
- **Scope**: Vehicle entry/exit lifecycle (`public | private`, `app | site`), **progressive barrier/OCR entry** (nullable `carplate` on entry, attached via `PATCH /public/recordsParking/{id}` only while active & unpaid, required prior to exit), unauthenticated exit computing `totalMinutes` & `totalHours`, unpaid orphan record cleanup, dual-mode search by numeric ID or license plate (`/search/{identifier}`), operator manual entry/exit, `{ data, pagination: { page, pageSize, total, totalPages } }` envelope, and streaming `json`/`csv` export.
- **Endpoints ([docs/swagger.json](./docs/swagger.json))**:
  - [ ] `POST /recordsParking`, `GET /recordsParking`, `PUT /recordsParking/{id}`, `DELETE /recordsParking/{id}`
  - [ ] `GET /recordsParking/export`, `GET /recordsParking/search/{identifier}`
  - [ ] `POST /recordsParking/manual/{id}`, `PATCH /recordsParking/manual/exit/{id}`
  - [ ] `GET /public/recordsParking/active`, `PATCH /public/recordsParking/{id}`, `PATCH /public/recordsParking/{id}/exit`, `DELETE /recordsParking/public/{id}`

### `WS-09` — Payments, Tokenized Cards, Asaas Webhooks & WebSockets (`PaymentsAndBilling`) — *10 Endpoints*
- **Module Folder**: `PaymentsAndBilling` (+ `WebApi/WebSockets`)
- **Dependencies**: `WS-00`, `WS-05`, `WS-07`, `WS-08`
- **Scope**: Typed `HttpClient` adapter for **Asaas API**, credit card tokenization (persisting only brand, nickname, default flag, and Asaas token — **never raw PAN/CVV**), PIX QR Code billing (preserving mixed PascalCase/camelCase wire fields `Id`, `Code`, `Image`, `Date`, `Value`, `asaasId`, `exitDeadline`) and credit card charges, atomic `UserVoucher` minute deduction & `exitDeadline` calculation, grace-period overstay check (`extraMinutes`, `extraCharge`), Redis-idempotent Asaas payment webhook updating MySQL + pushing real-time WebSocket payment events (`IPaymentNotificationHub`), Asaas transfer validation webhook, and WebSocket test endpoint.
- **Endpoints ([docs/swagger.json](./docs/swagger.json))**:
  - [ ] `POST /cards/addCard`, `POST /cards/setDefaultCard/{id}`, `DELETE /cards/delete/{id}`
  - [ ] `POST /payment/pix`, `POST /payment/credit`, `POST /payment/check-previous`, `GET /payment/history`
  - [ ] `POST /webhook/payment`, `POST /webhook/validation`, `GET /public/test-payment-ws`

### `WS-11` — External Tickets & INDIGO Web Scraper (`TicketsAndScraper`) — *6 Endpoints*
- **Module Folder**: `TicketsAndScraper`
- **Dependencies**: `WS-00`, `WS-03`
- **Scope**: Resilient HTTP/HTML scraper service (`POST /getInfo/scrape` supporting `url` or `code` with timeout/retry handling and `408`/`503` mapping) extracting external INDIGO ticket fields, persisting `Ticket` optionally linked to `parkingLotId`, paginated filtering, updates, deletion, and `json`/`csv` export.
- **Endpoints ([docs/swagger.json](./docs/swagger.json))**:
  - [ ] `POST /getInfo/scrape`
  - [ ] `GET /tickets/list`, `GET /tickets/{id}`, `PUT /tickets/{id}`, `DELETE /tickets/{id}`, `GET /tickets/export`

---

## 6. Wave 3 — Real-Time Telemetry & Analytics (2 Parallel Agents)

### `WS-10` — Real-Time GPS Journey & Geofence Tracking (`JourneyTracking`) — *9 Endpoints*
- **Module Folder**: `JourneyTracking`
- **Dependencies**: `WS-00`, `WS-03`, `WS-08`, `WS-09`
- **Scope**: `Journey` state machine (`ROUTING -> ARRIVED -> PARKED -> PAYMENT_PENDING -> COMPLETED | CANCELLED | SIGNAL_LOST`), Haversine/route distance & ETA computation, high-frequency Redis GPS ping store (`POST /tracking/{journeyId}/ping` refreshing heartbeat TTL and returning `{ ttl, lastPingAt }`), lazy/background TTL expiration surfacing `SIGNAL_LOST`, geofence & explicit arrival linking `RecordParking`, driver action confirmations (`CONFIRM_PARKED`, `CONFIRM_PAYMENT`, `CANCEL`), Redis-accelerated active lot monitor (`GET /tracking/active`), and operator manual payment (`PIX | CREDIT_CARD | VOUCHER | CASH`).
- **Endpoints ([docs/swagger.json](./docs/swagger.json))**:
  - [ ] `POST /tracking/route/start`, `POST /tracking/route/arrive`, `POST /tracking/{journeyId}/arrive`, `POST /tracking/route/cancel`
  - [ ] `POST /tracking/{journeyId}/ping`, `POST /tracking/{journeyId}/user-confirmation`
  - [ ] `GET /tracking/active`, `POST /tracking/{journeyId}/manual-payment`, `GET /tracking/debug/status`

### `WS-12` — Financial & Traffic Analytics Dashboard (`AnalyticsDashboard`) — *2 Endpoints*
- **Module Folder**: `AnalyticsDashboard`
- **Dependencies**: `WS-00`, `WS-03`, `WS-08`, `WS-09`
- **Scope**: Read-only `AsNoTracking()` MySQL aggregation queries with short-TTL Redis caching and strict owner/operator lot-scoping (`Admin` views platform-wide or per-lot; `Client`/`Operator` restricted to owned/assigned `parkingLotId`). Computes gross `totalRevenue`, `asaasFee`, `platformFee`, `netRevenue`, `parkingNetRevenue`, `platformNetRevenue`, `avgTicketPrice`, `totalTransactions`, daily `history` series, and period-bucketed vehicle entry/exit histograms.
- **Endpoints ([docs/swagger.json](./docs/swagger.json))**:
  - [ ] `GET /dashboard/revenue` (`?period=&days=&parkingLotId=&startDate=&endDate=`)
  - [ ] `GET /dashboard/traffic` (`?period=&parkingLotId=&startDate=&endDate=`)

---

## 7. Phase 4 — Convergence, Contract Parity & Production Hardening

- **Concurrency**: 1–2 QA / Integration Agents after Waves 1–3 merge.
- **Checklist**:
  - [ ] **100% Contract Parity Audit**: Automated test harness comparing generated ASP.NET Core OpenAPI routes against all **125 operations** in [docs/swagger.json](./docs/swagger.json) (HTTP verbs, route templates, query parameters, status codes, pagination envelopes, and legacy wire quirks).
  - [ ] **Transactional & Concurrency Integration Tests**: Testcontainers suite against real **MySQL** and **Redis** verifying waitlist approval atomicity, concurrent voucher redemption prevention, progressive barrier entry-to-exit lifecycle, Asaas webhook idempotency + WebSocket push, and Redis ping TTL expiration (`SIGNAL_LOST`).
  - [ ] **RBAC & Multi-Tenant Isolation Audit**: Verify that `client` (Owner), `user` (Operator), and `AppUser` tokens cannot read or mutate resources across tenant/user boundaries (`401` vs `403` enforcement).
  - [ ] **Observability & Deployment Readiness**: Structured logging, `/health` readiness probes (MySQL + Redis), rate limiting on public/auth/scraping endpoints, and container build (`Dockerfile`).

---

## 8. Workstream Summary & Coverage Matrix

| Workstream | Wave | Module Directory | Endpoints | Primary Storage & External Dependencies |
| :--- | :---: | :--- | :---: | :--- |
| **`WS-00`** | Phase 0 | `Common`, `Persistence` | 0 *(Foundation)* | Solution, Auth Policies, EF Core Baseline Migration, Redis Multiplexer |
| **`WS-01`** | Wave 1 | `Images` | 3 | MySQL (`Image`), File/Blob Storage, SMTP Mail (`IEmailService`) |
| **`WS-02`** | Wave 1 | `BackofficeIdentity` | 16 | MySQL (`User`), Redis (session blacklist) |
| **`WS-03`** | Wave 1 | `PrivateParkingLots` | 10 | MySQL (`ParkingLot`), Redis (`freeLots` & public discovery cache) |
| **`WS-04`** | Wave 1 | `MunicipalParking` | 15 | MySQL (`TransportDepartment`, `PublicParkingLot`, `Sensor`), Redis |
| **`WS-05`** | Wave 1 | `AppUsers` | 17 | MySQL (`AppUser`, `Vehicle`), Redis (reset tokens & logout blacklist) |
| **`WS-07`** | Wave 1 | `CampaignsAndVouchers` | 17 | MySQL (`Campaign`, `Voucher`, `UserVoucher`) |
| **`WS-06`** | Wave 2 | `WaitList` | 8 | MySQL (`WaitListEntry`, `User`, `ParkingLot` transaction), SMTP |
| **`WS-08`** | Wave 2 | `ParkingRecords` | 12 | MySQL (`RecordParking`), Redis (`freeLots` invalidation), CSV/JSON |
| **`WS-09`** | Wave 2 | `PaymentsAndBilling` | 10 | MySQL (`Payment`, `CreditCard`), Redis (webhook idempotency), Asaas, WS |
| **`WS-11`** | Wave 2 | `TicketsAndScraper` | 6 | MySQL (`Ticket`), HTTP/HTML INDIGO Scraper, CSV/JSON |
| **`WS-10`** | Wave 3 | `JourneyTracking` | 9 | MySQL (`Journey`), Redis (GPS ping heartbeat TTL & active lot sets) |
| **`WS-12`** | Wave 3 | `AnalyticsDashboard` | 2 | MySQL (`AsNoTracking` aggregations), Redis (short-TTL metric cache) |
| **Total** | — | **12 Feature Modules** | **125 / 125** | **100% parity with [docs/swagger.json](./docs/swagger.json)** |
