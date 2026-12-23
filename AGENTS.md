# AGENTS

## 1. Context and Objective

**CarStop-API** is the backend platform for **CarStop**, a smart parking management, digital payments, and urban mobility ecosystem operating in Brazil. It connects mobile drivers, private parking lot owners and operators, and municipal street parking authorities (*Secretarias de Transporte*) equipped with IoT occupancy sensors.

This project is a **complete architectural rebuild** of a legacy Elysia/TypeScript backend into **ASP.NET Core (C#)** following **Clean Architecture** principles, backed by **MySQL** for persistent relational storage and **Redis** for low-latency caching and real-time ephemeral state.

- **Contract Baseline (`docs/swagger.json`)**: The `docs/swagger.json` file is the OpenAPI 3.0.3 specification exported from the legacy API (125 operations). Treat it as the functional and wire-contract reference for endpoints, payloads, query filters, and status codes during the rebuild.
- **Primary Goals**:
  - Enforce strict separation of concerns across `Domain`, `Application`, `Infrastructure`, and `WebApi` layers.
  - Maintain feature parity and API compatibility for both the **Management Web Portal** (Admin, Owner, Operator) and the **Mobile Driver App**.
  - Leverage **MySQL** for ACID transactional integrity (payments, voucher redemptions, onboarding approvals, parking sessions) and **Redis** for high-frequency GPS journey pings/TTLs, parking availability caching, and transient tokens.

---

## 2. Stack and Architecture

### Tech Stack

- **Runtime & Web Framework**: C# / ASP.NET Core Web API
- **Persistent Database**: MySQL (via Entity Framework Core with code-first migrations)
- **Distributed Cache & Ephemeral State**: Redis (`StackExchange.Redis` / `IDistributedCache`)
- **Real-Time Messaging**: WebSockets (real-time payment confirmation events pushed to clients)
- **Authentication & Authorization**: Dual-context authentication (Backoffice Sessions/JWT + Mobile App User Auth) with Role-Based Access Control (RBAC)
- **External Integrations**:
  - **Asaas Payment Gateway**: PIX QR Code billing, credit card tokenization and charges, inbound payment webhooks, and outbound transfer validation webhooks
  - **Mail / SMTP Service**: Partner waiting-list approval credentials and password recovery emails
  - **INDIGO Ticket Scraper**: Automated HTTP/HTML extraction of external parking ticket metadata from URLs or ticket codes
- **API Documentation**: OpenAPI / Swagger

### Structure

```text
docs/
└── swagger.json     # Legacy OpenAPI 3.0.3 contract baseline (125 operations)
src/
├── Domain/          # Enterprise core: Entities, Value Objects, Enums, Domain Exceptions, and Repository interfaces (zero external dependencies)
├── Application/     # Use cases, Commands/Queries, DTOs, Validators, Mappers, and Service abstractions (depends only on Domain)
├── Infrastructure/  # External concerns: EF Core MySQL DbContext & Migrations, Repositories, Redis cache/tracking stores, Asaas client, SMTP mail, INDIGO scraper, Auth/JWT
└── WebApi/          # Presentation layer: ASP.NET Core Controllers/Endpoints, Middleware, Auth policies, WebSocket handlers, DI configuration, and Program.cs
```

### Layer Dependency Rules

- **Dependency Direction**: `WebApi` -> `Application` -> `Domain` and `Infrastructure` -> `Application` -> `Domain` (`WebApi` references `Infrastructure` **only** at the composition root in `Program.cs` for Dependency Injection wiring).
- **`Domain`**: Pure C#. Must never reference EF Core, Redis, ASP.NET Core, HTTP clients, or serialization libraries. Encapsulates invariants (grace periods, voucher minute deductions, journey state transitions).
- **`Application`**: Orchestrates business use cases via interfaces defined in `Domain` or `Application` (e.g., `IPaymentGateway`, `IJourneyTrackingStore`, `IEmailService`). Validates inputs and maps Domain models to DTOs.
- **`Infrastructure`**: Implements persistence (MySQL repositories, EF Core `IEntityTypeConfiguration<T>`), Redis caching/TTL stores, and third-party adapters (Asaas, SMTP, Web Scraper).
- **`WebApi`**: Thin controllers/endpoints responsible strictly for HTTP routing, model binding, auth policy enforcement, WebSocket lifecycle, and standardized HTTP responses.

---

## 3. Actors, Roles, and Authentication Contexts

The platform separates identities into **two distinct authentication realms** plus public/machine consumers:

### 3.1 Backoffice / Portal Users (`User`)
Authenticated via `/sessions/login` and inspected via `/sessions/me`, `/users/me`, and `/account`. Controlled by the `UserRole` enum:
- **`admin`**: Full platform control. Manages all private parking lots (`/admin/parkingLots`), backoffice users (`/admin/user`), partner waiting-list approvals/rejections (`/waitList/*`), municipal public parking spots (`/publicParkingLots`), transport departments (`/transportDepartments`), promotional campaigns and vouchers (`/admin/campaigns`, `/admin/vouchers`), mobile app user moderation including soft/force delete (`/app/users/*`), tickets, records, and financial/traffic dashboards (`/dashboard/*`).
- **`client` (Owner)**: Private parking lot owner. Creates, updates, and deletes their own parking lots (`/client/parkingLots`) and manages operator accounts assigned to their lots (`/client/user/{id}`).
- **`user` (Operator)**: On-site parking attendant. Updates operational settings of an assigned lot (`/user/parkingLot/{id}` — tariffs, grace period, operating schedule), performs manual vehicle entry/exit (`/recordsParking/manual/*`), searches active records by ID or license plate, and logs manual journey payments (`PIX`, `CREDIT_CARD`, `VOUCHER`, `CASH`).

### 3.2 Mobile Driver Users (`AppUser`)
Registered via `POST /app/users` and authenticated via `/app/users/login` and `/app/users/logout` (with `/app/users/forgot-password` and `/app/users/reset-password`).
- Manages personal profile (`/app/users/me`, supporting soft-delete self-deactivation), registered vehicles (`/app/users/me/vehicles/{vehiclePlate}`), tokenized credit cards (`/cards/*`), campaign browsing and voucher code redemption (`/app/users/campaigns`, `/app/users/vouchers/*`), PIX/credit card payments (`/payment/*`), and live GPS route/parking journeys (`/tracking/*`).

### 3.3 Public, IoT, and Webhook Consumers
- **Partner Onboarding**: Public submission to `/waitList`.
- **Map Discovery**: Public listing of active private (`/public/parkingLots`) and municipal (`/public/publicParkingLots`) parking spots with computed `isOpenNow` and `freeLots`.
- **IoT Street Sensors**: Occupancy updates via `GET /public/sensors` and `PUT /public/sensors`.
- **Barrier / Progressive Parking Flows**: Unauthenticated plate attachment, active record check, orphan cleanup, and vehicle exit (`/public/recordsParking/*`, `DELETE /recordsParking/public/{id}`).
- **Asaas Webhooks**: Payment confirmation (`POST /webhook/payment`) and transfer validation (`POST /webhook/validation`).

---

## 4. Core Domain Model

### 4.1 Entities and Aggregates

| Entity | Key Attributes & Domain Rules |
| :--- | :--- |
| **`User`** | Backoffice account: `Id`, `Role` (`admin \| client \| user`), `Name`, `Cpf` (11 chars), `Telephone`, `Cep` (8), `Address`, `Number`, `Neighborhood`, `State` (2-char UF), `City`, `Email`, `PasswordHash`, `PixKey?`, `CreatedAt`. Associated with owned or operated `ParkingLot`s. |
| **`ParkingLot`** | Private facility: `Id`, `Name`, `Cnpj?` (14), `OwnerId?`, `Image?`, `Email?`, `Telephone?`, capacity (`TotalLots`, `CoveredLots`, `UncoveredLots`, computed `FreeLots`), tariffs (`FirstHourPrice?`, `AdditionalHourPrice?`, `PriceWeek?`, `PriceMonth?`), grace period (`HasGracePeriod`, `GracePeriodMinutes?`), geolocation & address (`Cep`, `Address`, `Number`, `Neighborhood`, `State`, `City`, `Latitude`, `Longitude`), `OperatingSchedule` (`[{ day: 0..6, open: "HH:mm", close: "HH:mm" }]`), feature flags (`HasDoorman`, `HasParkingBarrier`, `HasCamera`, `HasCameraPayment`, `AcceptsVouchers`, `HasVallet`, `HasWash`, `HasAccessibility`, `HasTransfer`, `HasSecurity`), `Status`, `Tier`, `CreatedAt`. |
| **`WaitListEntry`** | Partner onboarding application containing applicant personal/address data (`Profile`: `client \| user`, `Cpf`, `PixKey`, `TermAccept`) and proposed parking lot details (address, `Cnpj`, capacity, tariffs, grace period, amenities, `CameraPayment`, `OperatingSchedule`). |
| **`AppUser`** | Driver account: `Id`, `Name`, `Email`, `Telephone`, `PasswordHash`, `Image?`, `CreatedAt`, `DeletedAt?` (supports soft delete and hard/force delete). Owns `Vehicle`s, `CreditCard`s, and `UserVoucher`s. |
| **`Vehicle`** | Driver vehicle: `VehiclePlate` (natural identifier per user), `Branding`, `Model`, `Color`, `Image?`. |
| **`CreditCard`** | Tokenized card: `Id`, `AppUserId`, `CreditCardBrand`, `CardNickname`, `IsDefault`, `AsaasCreditCardToken`. **Never persist raw card numbers or CVV.** |
| **`TransportDepartment`** | Municipal authority (*Secretaria*): `Id`, `Cnpj`, `Name`, `PixKey?`, `BankAccount?` (`Agencia`, `Conta`), `ContactName?`, `Telephone`, `Email`, `City`, `State`, `Price`, `OperationalSchedule`. |
| **`PublicParkingLot`** | Street parking spot: `Id`, `TransportDepartmentId`, `Address`, `Number`, `Cep`, `Latitude`, `Longitude`, `Status` (bool), `OperationalSchedule` (`WeeklySchedule` + `Holidays`), computed `IsOpenNow`. |
| **`Sensor`** | IoT vacancy hardware: `Id`, `Status` (bool), `Latitude?`, `Longitude?`. |
| **`RecordParking`** | Vehicle parking session: `Id`, `Carplate?` (nullable on progressive barrier entry), `ParkingLotId`, `AppUserId?`, `PaymentId?`, `EntryTime`, `ExitTime?`, `IsActive`, `Type` (`public \| private`), `Origin` (`app \| site`), `CreatedAt`. |
| **`Payment`** | Financial transaction: `Id`, `AsaasId?`, `AppUserId?`, `ParkingLotId`, `UserVoucherId?`, `CreditCardId?`, `BillingType`, `Status`, `Duration`, `Value`, `TotalValue`, `ExitDeadline?`, vehicle snapshot (`Plate`, `Model`, `Color`), `CreatedAt`. |
| **`Campaign` & `Voucher`** | `Campaign` (`Id`, `Title`, `Description?`, `StartDate`, `EndDate`, `IsActive`); `Voucher` (`Id`, `CampaignId`, `Name`/`Code`, `Description?`, `ValidityDays`, `MinutesOffered`); `UserVoucher` (`Id`, `UserId`, `CampaignId`, `VoucherId?`, `Status`, `RedeemedAt?`, `ExpiresAt`, `MinutesGranted`, `MinutesUsed`). |
| **`Journey`** | Real-time GPS route & parking tracking: `Id`, `AppUserId`, `ParkingLotId`, `RecordParkingId?`, `PaymentId?`, `Carplate?`, `Status`, `StartLatitude/Longitude`, `CurrentLatitude/Longitude`, `DestinationLatitude/Longitude`, `DistanceMeters`, `EtaMinutes`, `GeofenceRadiusMeters`, `IsArrivedGeofence`, `LastPingAt`, `StartedAt`, `ArrivedAt`, `CompletedAt`. |
| **`Ticket`** | Scraped/external parking ticket (e.g., INDIGO): `Id`, `ParkingLotId?`, `LicensePlate?`, `VehicleType?`, `Value?`, `EntryAt?`, `ExitAt?`, `ValidityDate?`, `DurationLabel?`, `Source`, `Url`, `OriginalCode`. |
| **`Image`** | Stored media metadata: `Uuid` (PK), `Hash`, `Mimetype`, `CreatedAt`, `CreatedBy?`. |

### 4.2 Domain Enumerations

- **`UserRole`**: `admin`, `client`, `user`
- **`ParkingLotStatus`**: `default`, `pending` *(legacy wire value: `"peding"`)*, `deleted`
- **`ParkingLotTier`**: `info`, `bronze`, `silver`, `gold`, `franchisee`
- **`RecordParkingType`**: `public`, `private`
- **`RecordParkingOrigin`**: `app`, `site`
- **`PaymentBillingType`**: `PIX`, `CREDIT_CARD`, `VOUCHER`, `CASH`
- **`PaymentStatus`**: `pending`, `paid`, `overdue`, `cancel`
- **`JourneyStatus`**: `ROUTING`, `ARRIVED`, `PARKED`, `PAYMENT_PENDING`, `COMPLETED`, `CANCELLED`, `SIGNAL_LOST`
- **`JourneyConfirmationAction`**: `CONFIRM_PARKED`, `CONFIRM_PAYMENT`, `CANCEL`

---

## 5. API Modules and Key Business Workflows

| Module | Route Prefixes | Core Responsibilities & Business Rules |
| :--- | :--- | :--- |
| **Private Parking Lots** | `/parkingLots`, `/public/parkingLots`, `/admin/parkingLots`, `/client/parkingLots`, `/user/parkingLot` | Paginated & state-filtered listing, detail lookup, computed `freeLots` & `isOpenNow`, multipart/JSON creation (with image upload), and role-scoped updates (Admins/Owners edit full lot; Operators edit tariffs, grace period, and schedule). |
| **Public Parking & Sensors** | `/publicParkingLots`, `/transportDepartments`, `/public/publicParkingLots`, `/public/sensors` | Admin CRUD for *Secretarias* and public street spots; public active listing with holiday/weekly schedule evaluation; IoT sensor status updates (`204 No Content`). |
| **Backoffice Users & Auth** | `/sessions`, `/users`, `/account`, `/admin/user`, `/client/user` | Login/session inspection, CPF lookup (`/users/cpf/{cpf}`), optional `withParkingLot` eager loading, parking feature config (`/users/parking-config` -> `hasTickets`, `hasRecords`), self-service profile & password updates. |
| **Partner Waiting List** | `/waitList` | Onboarding CRUD. **Approval (`POST /waitList/approve/{id}`)**: receives `{ latitude, longitude }`, atomically creates `User` + `ParkingLot`, generates `tempPassword`, removes/marks waitlist entry, and sends welcome email. Rejection via `DELETE /waitList/denie/{id}`. |
| **Mobile App Users & Vehicles** | `/app/users` | Public signup, app login/logout, password reset token flow, `/me` profile (returns user, vehicles, active parking state, and masked/tokenized credit cards), vehicle CRUD by `vehiclePlate`, soft delete (`DELETE /app/users/{id}`) and force delete (`/force`). |
| **Parking Records** | `/recordsParking`, `/public/recordsParking` | **Progressive Entry**: `POST /recordsParking` allows omitting `carplate` (gate barrier / OCR fallback); plate must be attached via `PATCH /public/recordsParking/{id}` (allowed only while active & unpaid) before exit. Supports search by numeric ID or alphanumeric plate (`/search/{identifier}`), manual operator entry/exit, orphan record cleanup, exit duration calculation (`totalMinutes`, `totalHours`), and `json`/`csv` export. |
| **Payments, Cards & Webhooks** | `/payment`, `/cards`, `/webhook` | Card tokenization via Asaas (`/cards/addCard`, `/setDefaultCard/{id}`, `/delete/{id}`); PIX QR code (`/payment/pix`) and credit card (`/payment/credit`) checkout with optional `userVoucherId` discount and `exitDeadline` calculation; overstay check (`/payment/check-previous` -> `extraMinutes`, `extraCharge`); Asaas webhook (`POST /webhook/payment`) updating payment status and pushing WebSocket notifications; Asaas transfer webhook (`POST /webhook/validation`). |
| **Campaigns & Vouchers** | `/admin/campaigns`, `/admin/vouchers`, `/app/users/campaigns`, `/app/users/vouchers` | Admin CRUD for date-bounded campaigns and vouchers offering free minutes (`minutesOffered`, `validityDays`). App users browse active campaigns, check `alreadyRedeemed`, and redeem codes (`POST /app/users/vouchers/redeem`) creating a `UserVoucher` with `expiresAt`, `minutesGranted`, and `minutesUsed`. |
| **Journey & Geofence Tracking** | `/tracking` | Starts route (`POST /tracking/route/start` -> `etaMinutes`, `distanceMeters`), processes periodic GPS pings (`POST /tracking/{journeyId}/ping` returning `ttl` and `lastPingAt`), detects geofence/explicit arrival (`/arrive` linking `recordParkingId`), handles driver confirmation (`user-confirmation`), active lot monitor (`GET /tracking/active`), and operator manual payment (`manual-payment`). |
| **Tickets & Web Scraping** | `/tickets`, `/getInfo/scrape` | Scrapes external INDIGO ticket URLs or codes (`POST /getInfo/scrape`), persists `Ticket` linked to `parkingLotId`, supports paginated list, update, delete, and `json`/`csv` export. |
| **Analytics Dashboard** | `/dashboard/revenue`, `/dashboard/traffic` | Financial breakdown (`totalRevenue`, `netRevenue`, `parkingNetRevenue`, `platformNetRevenue`, `avgTicketPrice`, `totalTransactions`, `platformFee`, `asaasFee`, daily `history`) and entry/exit traffic series filtered by `period`, `days`, `parkingLotId`, and date range. |
| **Images** | `/images` | Upload (`POST /images/`), metadata listing (`GET /images/`), and binary/stream retrieval by UUID (`GET /images/{uuid}`). |

---

## 6. Data Storage (MySQL) and Caching (Redis) Strategy

### 6.1 MySQL (Persistent Storage)
- **Monetary & Coordinate Precision**: Use `DECIMAL(10, 2)` for currency/tariffs/fees and `DECIMAL(10, 7)` / `DECIMAL(11, 7)` for `Latitude` and `Longitude` — never `FLOAT`/`DOUBLE`.
- **Transactional Boundaries**: Wrap multi-aggregate mutations in explicit database transactions (`UnitOfWork` / `DbContext.Database.BeginTransactionAsync`):
  - Waiting list approval (`User` + `ParkingLot` creation + `WaitListEntry` removal).
  - Payment creation/webhook confirmation (`Payment` + `UserVoucher.MinutesUsed` + `RecordParking` / `Journey` status).
- **Indexing & Constraints**:
  - Unique constraints on `User.Email`, `User.Cpf`, `AppUser.Email`, `Image.Uuid`, and `(AppUserId, VehiclePlate)`.
  - Composite indexes on `RecordParking(ParkingLotId, IsActive, Carplate)`, `Payment(AsaasId)`, and `RecordParking(EntryTime, ExitTime)` for dashboard and active-lookup queries.
- **JSON Columns**: Store structured schedules (`OperatingSchedule`, `OperationalSchedule`) as typed JSON columns mapped via EF Core value converters/`OwnsMany`/`ToJson()`.
- **Soft Deletes**: Apply EF Core Global Query Filters (`HasQueryFilter`) for soft-deleted `AppUser` (`DeletedAt == null`) and `ParkingLot` (`Status != Deleted`), bypassing with `IgnoreQueryFilters()` only on admin force-delete or audit queries.

### 6.2 Redis (Caching & Real-Time Ephemeral State)
- **Live Journey Tracking & Heartbeat TTL**:
  - Store active journey telemetry (`currentLatitude`, `currentLongitude`, `speed`, `lastPingAt`) in Redis with an expiring heartbeat key (e.g., `tracking:journey:{journeyId}:heartbeat`).
  - Refresh TTL on `POST /tracking/{journeyId}/ping`; when the TTL expires without arrival or cancellation, transition or surface the journey as `SIGNAL_LOST`.
  - Maintain per-lot active journey sets (`tracking:lot:{parkingLotId}:active`) for fast `GET /tracking/active` polling by parking lot dashboards.
- **Read-Through / Cache-Aside Discovery**:
  - Cache high-traffic public discovery responses (`/public/parkingLots`, `/public/publicParkingLots`) and real-time `freeLots` counters with short TTLs and targeted invalidation on vehicle entry/exit, sensor updates (`PUT /public/sensors`), or lot edits.
- **Transient Tokens & Idempotency**:
  - Store password-reset tokens (`/app/users/forgot-password`), session revocation/logout blacklists, and Asaas webhook event idempotency keys (`webhook:asaas:{eventId}`) in Redis with bounded TTLs.

---

## 7. Coding and Migration Conventions

- **C# & ASP.NET Core Idioms**:
  - Enable `<Nullable>enable</Nullable>` and `<ImplicitUsings>enable</ImplicitUsings>` across all `.csproj` projects.
  - Propagate `CancellationToken` through every async controller action, application handler, EF Core query, Redis command, and external HTTP call.
  - Use `AsNoTracking()` on all read-only EF Core queries (listings, exports, dashboards).
  - Never expose Domain entities directly in `WebApi`; always project to typed Request/Response DTOs (`record` types recommended).
- **Wire Compatibility & Legacy Quirks (`docs/swagger.json`)**:
  - Standard error payloads across legacy endpoints return `{ "message": "string" }` with appropriate HTTP status codes (`400`, `401`, `403`, `404`, `409`, `422`, `500`).
  - Standard paginated responses use `{ data, page, limit, total, totalPages }` (or `{ data, pagination: { page, pageSize, total, totalPages } }` on `/recordsParking`); check `docs/swagger.json` per route when preserving client compatibility.
  - Watch for legacy naming quirks preserved in existing mobile/web clients — such as `DELETE /waitList/denie/{id}`, `"peding"` in `ParkingLot.status`, and PascalCase properties (`Id`, `Code`, `Image`, `Date`, `Value`) alongside camelCase (`asaasId`, `exitDeadline`) in `POST /payment/pix`. Use `[JsonPropertyName("...")]` on WebApi DTOs so C# domain code stays clean and properly spelled while maintaining wire compatibility where required.
- **Security**:
  - Hash all user passwords with a modern adaptive algorithm (Argon2id or BCrypt/PBKDF2 via ASP.NET Core `IPasswordHasher<T>`).
  - Enforce ownership checks in `Application` use cases so `client` (Owner) and `user` (Operator) roles can never read or mutate `ParkingLot`, `RecordParking`, `User`, or `Dashboard` resources belonging to other owners.
  - Validate Asaas webhook authenticity tokens before mutating payment or transfer state.

---

## 8. Git Commit Automation

- Commit automatically after completing each micro-step (e.g., entity/configuration, service/handler, controller/endpoint, tests) **ONLY** after build/analyzers (lint) and tests pass (`dotnet build` and `dotnet test`).
- Stage only files inside your assigned file lane (e.g., `git add src/Domain/<Module> src/Application/<Module> src/Infrastructure/<Module> src/WebApi/Controllers/<Module> tests/CarStop.Tests/<Module>`). Never use `git add -A`.
- Follow Conventional Commits strictly: `<type>(<scope>): <imperative summary>`
  - Allowed types: `feat`, `fix`, `refactor`, `test`, `chore`, `docs`
  - Example: `feat(users): implement POST /admin/user endpoint`
- Keep commits atomic (one logical change per commit). Never wait until the entire module is finished to make a single commit.
