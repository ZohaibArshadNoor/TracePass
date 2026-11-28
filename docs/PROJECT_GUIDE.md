# TracePass — Complete Project Architecture, Rules, Models & File Guide

This guide explains the full **TracePass** codebase across both the `backend` (.NET 10) and `frontend` (React 19 + TypeScript + Tailwind CSS) branches so you can review every layer, understand how everything connects, and prepare your Pull Requests into `master` before starting the **AI Service (Phases 9–10)**.

---

## 1. Startup Exception Fix (`Jwt:SecretKey` & `InitialAdmin`)

### Why the Exception Happened
At startup, `TracePass.Api/Program.cs` (lines 77–96) validates that `Jwt:Issuer`, `Jwt:Audience`, and `Jwt:SecretKey` (>= 32 bytes) are present, and `IdentitySeeder.cs` requires `InitialAdmin:Email`, `InitialAdmin:Password`, `InitialAdmin:FirstName`, and `InitialAdmin:LastName`.

In git, `appsettings.json` and `appsettings.*.json` are intentionally **ignored by `.gitignore`** so secrets are never committed. Because `dotnet user-secrets` was empty on your machine, `Jwt:SecretKey` evaluated to `null`, throwing `System.InvalidOperationException: JWT issuer, audience, and secret key must be configured` at `Program.cs:line 88`.

### How It Was Fixed
1. **`dotnet user-secrets`** and **`appsettings.Development.json`** (both local-only and gitignored) now define:
   - `Jwt:SecretKey` (64+ byte local development signing key)
   - `InitialAdmin`:
     - **Email:** `admin@tracepass.local`
     - **Password:** `TracePass!Admin2026`
2. Verified by launching `TracePass.Api` on `http://localhost:5088` (`launchSettings.json` `http` profile) and hitting `GET /health` → `{"status":"healthy","database":"connected"}`.
3. `TracePass/frontend/vite.config.ts` was also aligned to proxy `/api` to `http://localhost:5088` by default.

---

## 2. Core Architectural & Security Rules

1. **Deterministic Compliance Authority (`.NET` Only)**
   - All validation, state-machine transitions, compliance rule evaluation, and approval/publish decisions live strictly in `TracePass.Domain`, `TracePass.Application`, and `TracePass.Infrastructure`.
   - The React frontend, upcoming FastAPI AI service, and n8n workflows **never** approve, reject, or decide compliance.
2. **DTO Boundary**
   - API controllers never return Entity Framework Core entities directly. Every endpoint accepts/returns dedicated Request/Response DTOs in `TracePass.Application`.
3. **Append-Only Audit & Compliance Trails**
   - `AuditLog`, `ComplianceCheck`, and `ComplianceReview` are strictly append-only. `AuditLogService.StageEntry(...)` stages audit entries on the active `DbContext` so they commit in the **exact same database transaction** as the domain change.
4. **Organization-Scoped Authorization**
   - `ICurrentUser` / `CurrentUser` resolves `UserId`, roles, and `OrganizationId` from the authenticated JWT and `ApplicationDbContext`.
   - Manufacturers see/edit only their own organization's products; Suppliers see products they supply materials for and manage their own certificates; Auditors and Administrators can inspect across organizations; Distributors/Buyers see published passports and their own shipments.
5. **Public Passport Sanitization**
   - `PublicPassportDto` (`/api/public/passports/{code}`) exposes only public-safe product, composition, verified certification, supply-chain stage, and recall-status fields. Internal IDs, emails, phone numbers, registration numbers, reviewer comments, and file keys are excluded and verified by unit test.
6. **Strict File Upload Security**
   - `FileValidationRules` enforces PDF/JPG/PNG extensions, 10 MB max size, declared content-type matching, magic-byte inspection (`%PDF-`, `FF D8 FF`, `89 50 4E 47`), SHA-256 hashing, and non-public randomized storage via `IFileStorage`.

---

## 3. Extended Project Directory Hierarchy

```text
TracePass Project/
├── AGENTS.md                                 # Mandatory rules & guidelines for AI agents
├── context.md                                # Living roadmap, status, and domain overview
├── TracePass Documents/                      # Product blueprints & Word requirements specs
│   ├── Plan.md                               # Detailed 12-phase architecture & build plan
│   ├── TracePass_Requirements_Modified.docx
│   └── TracePass_Generic.docx
├── TracePass Memory Graphs/                  # Obsidian knowledge vault
└── TracePass/                                # Active Git repository
    ├── .env.example                          # Docker PostgreSQL env template
    ├── .gitignore                            # Ignores bin/obj, node_modules, dist, .env, appsettings*.json
    ├── docker-compose.yml                    # Local PostgreSQL container config
    ├── docs/
    │   └── PROJECT_GUIDE.md                  # THIS FILE
    ├── backend/
    │   ├── TracePass.slnx                    # .NET 10 solution file
    │   ├── src/
    │   │   ├── TracePass.Domain/             # Pure entities, enums, exceptions, domain rules (0 external deps)
    │   │   │   ├── Entities/                 # All domain entities & enums
    │   │   │   ├── Exceptions/               # DomainRuleException
    │   │   │   └── Rules/                    # PassportStateMachine, CompositionRules, FileValidationRules
    │   │   ├── TracePass.Application/        # Service interfaces, DTOs, FluentValidation, IRuleEvaluator
    │   │   │   ├── AuditLogs/                # IAuditLogService, IAuditLogQueryService, AuditLogDto
    │   │   │   ├── Authentication/           # Login/refresh/me contracts & validators
    │   │   │   ├── Certificates/             # IFileStorage, ICertificateService, DTOs, validators
    │   │   │   ├── Common/                   # ICurrentUser, PagedRequest, PagedResult<T>
    │   │   │   ├── Compliance/               # Evaluators/, RuleEngineContracts, IComplianceService, DTOs
    │   │   │   ├── Materials/                # IMaterialService, DTOs, validators
    │   │   │   ├── Operations/               # Notifications, Recalls, Incidents, Dashboard, PDF, Email interfaces
    │   │   │   ├── Organizations/            # IOrganizationService, DTOs, validator
    │   │   │   ├── Passports/                # IProductService, QR/Code generator interfaces, DTOs
    │   │   │   ├── Public/                   # IPublicPassportService, PublicPassportDto
    │   │   │   ├── Suppliers/                # ISupplierService, DTOs, validators
    │   │   │   ├── Traceability/             # ITimelineMergeService, ITraceabilityService, DTOs
    │   │   │   └── Users/                    # IUserManagementService, DTOs, validator
    │   │   ├── TracePass.Infrastructure/     # EF Core DbContext, migrations, Identity, services, seeders
    │   │   │   ├── Configuration/            # JwtSettings
    │   │   │   ├── Data/                     # ApplicationDbContext, Migrations/, Seeding/
    │   │   │   ├── Identity/                 # ApplicationUser, RefreshToken, TracePassRoles
    │   │   │   ├── Security/                 # CurrentUser
    │   │   │   └── Services/                 # Concrete implementations of all Application services
    │   │   └── TracePass.Api/                # ASP.NET Core Web API entry point
    │   │       ├── Controllers/              # Thin REST controllers (17 controllers)
    │   │       ├── Middleware/               # ExceptionHandlingMiddleware
    │   │       ├── Properties/               # launchSettings.json (http://localhost:5088, https://localhost:7220)
    │   │       └── Program.cs                # DI, JWT auth, policies, CORS, rate limiting, seeders, Swagger
    │   └── tests/
    │       ├── TracePass.UnitTests/          # xUnit tests for rules, generators, timeline, evaluators, public DTO, PDF
    │       └── TracePass.IntegrationTests/   # Integration test project scaffold
    └── frontend/                             # React 19 + TypeScript + Vite + Tailwind CSS v4 SPA
        ├── index.html                        # Loads Plus Jakarta Sans & Inter fonts
        ├── package.json                      # Dependencies & scripts
        ├── vite.config.ts                    # Tailwind plugin & /api -> http://localhost:5088 proxy
        └── src/
            ├── api/                          # Typed HTTP client & TypeScript contracts matching .NET DTOs
            ├── app/                          # AuthContext & useAuth hook
            ├── components/                   # AppShell (forest sidebar + bell), DataTable, StatusBadge
            └── features/                     # Feature pages mapped to every backend module
                ├── admin/                    # OrganizationsUsersPage
                ├── audit/                    # AuditLogsPage
                ├── auth/                     # LoginPage
                ├── catalog/                  # CatalogPage (Materials & Suppliers)
                ├── certificates/             # CertificatesPage
                ├── compliance/               # AuditorReviewPage, ComplianceRulesPage
                ├── dashboard/                # DashboardPage
                ├── passports/                # PassportsListPage, CreatePassportWizardPage, PassportDetailPage
                ├── public/                   # PublicPassportPage (/p/:code)
                ├── recalls/                  # RecallsIncidentsPage
                └── traceability/             # TraceabilityPage
```

---

## 4. Backend Reference — Models, Rules, Services & Controllers

### 4.1 Domain Models & Pure Rules (`TracePass.Domain`)

| File | Entities / Symbols | Purpose |
|---|---|---|
| `Entities/Organization.cs`, `OrganizationType.cs` | `Organization`, `OrganizationType` (`Manufacturer`, `Supplier`, `Distributor`, `Buyer`, `AuditFirm`, `Other`) | Supply-chain companies, verification state (`IsVerified`), active status. |
| `Entities/Material.cs`, `MaterialCategory.cs` | `Material`, `MaterialCategory` (`Fibre`, `Yarn`, `Fabric`, `Dye`, `Trim`, `Packaging`) | Master catalog of textile raw materials and origin countries. |
| `Entities/SupplierProfile.cs`, `SupplierMaterialCategory.cs` | `SupplierProfile`, `SupplierMaterialCategory` | Supplier rating, notes, and supported material categories join table. |
| `Entities/PassportEnums.cs` | `PassportStatus`, `ComplianceStatus`, `ClaimType`, `AuditSource` | Core lifecycle and compliance status enums. |
| `Entities/Product.cs` | `Product` | Core DPP record (`PassportCode`, `StyleNumber`, `Name`, `Category`, `Brand`, `ManufacturerOrgId`, `PassportStatus`, `ComplianceStatus`). |
| `Entities/ProductBatch.cs` | `ProductBatch` | Production batches (`BatchNo`, `ProductionOrderNo`, `ManufactureDate`, `ProductionLocation`, `Quantity`). |
| `Entities/ProductMaterial.cs` | `ProductMaterial` | Links `Product` ↔ `Material` ↔ `SupplierOrg` with `Percentage`. |
| `Entities/ProductClaim.cs` | `ProductClaim` | Sustainability/compliance claims (`OrganicCotton`, `RecycledContent`, `RestrictedSubstancesFree`, etc.). |
| `Entities/SustainabilityInfo.cs` | `SustainabilityInfo` | Optional carbon kg/unit, recycled content %, recyclability notes. |
| `Entities/QrCode.cs` | `QrCode` | Stores generated public passport URL (`{BaseUrl}/p/{PassportCode}`). |
| `Entities/AuditLog.cs` | `AuditLog` | Append-only audit trail (`UserId`, `Source`, `Action`, `EntityType`, `EntityId`, `OldValue`, `NewValue`). |
| `Entities/TraceabilityEntities.cs` | `SupplyChainEvent`, `SupplyChainEventType`, `Shipment`, `ShipmentStatus` | 12 textile production stages (`FibreSourced` → `Received`) and inter-org shipments. |
| `Entities/EvidenceEntities.cs` | `StoredFile`, `Certificate`, `SupportingDocument`, `CertType`, `VerificationStatus` | Uploaded evidence files (with SHA-256) and GOTS/OEKO-TEX/GRS certificates. |
| `Entities/ComplianceEntities.cs` | `ComplianceRule`, `ComplianceRequirement`, `ComplianceCheckRun`, `ComplianceCheck`, `ComplianceReview` | Rules, requirements, append-only check runs/checks, and append-only auditor reviews. |
| `Entities/OperationsEntities.cs` | `Recall`, `RecallNotice`, `Incident`, `Notification` | Product/batch recalls, org notices, incidents, and in-app notifications. |
| `Exceptions/DomainRuleException.cs` | `DomainRuleException` | Structured domain error with machine-readable `Code` (mapped to HTTP 400 by middleware). |
| `Rules/PassportStateMachine.cs` | `PassportStateMachine` | Enforces allowed moves: `Draft→Submitted→UnderReview→(Approved \| CorrectionsRequested \| Draft)`, `Approved→Published→Archived`, and blocks publishing unless compliant. |
| `Rules/CompositionRules.cs` | `CompositionRules` | Validates every material percentage `(0, 100]` and requires `Fibre` percentages to sum to exactly `100%`. |
| `Rules/FileValidationRules.cs` | `FileValidationRules`, `CertificateExpiryRules` | Validates PDF/JPG/PNG extensions, content type, magic bytes, 10 MB limit, and expiry windows (30 days default). |

### 4.2 Compliance Rule Evaluators (`TracePass.Application/Compliance/Evaluators/RuleEvaluators.cs`)
Every rule in `ComplianceRules` maps by `RuleType` to a pure `IRuleEvaluator` evaluating a `ProductComplianceSnapshot`:

1. **`RequiredFieldsEvaluator`** (`RequiredFields`) — Ensures configured mandatory fields (`Name`, `StyleNumber`, `Category`, `Brand`, `Description`) are populated.
2. **`CompositionTotals100Evaluator`** (`CompositionTotals100`) — Verifies fibre materials exist and sum to `100%`.
3. **`RequiredCertificateEvaluator`** (`RequiredCertificate`) — Requires a verified, non-expired certificate of configured `certType`.
4. **`CertificateValidEvaluator`** (`CertificateValid`) — Fails if any linked certificate is expired; warns if expiring within `warnDaysBeforeExpiry` (default `30` days).
5. **`ClaimNeedsEvidenceEvaluator`** (`ClaimNeedsEvidence`) — Verifies declared claims (`OrganicCotton` → `GOTS`, `RecycledContent` → `GRS`, `RestrictedSubstancesFree` → `OekoTex100`) have verified valid certificates.
6. **`SupplierVerifiedEvaluator`** (`SupplierVerified`) — Requires every linked supplier organization to have `IsVerified == true`.
7. **`OriginDeclaredEvaluator`** (`OriginDeclared`) — Requires `OriginCountry` on all `Fibre` and `Fabric` materials.
8. **`TimelineConsistentEvaluator`** (`TimelineConsistent`) — Rejects shipments received before shipped or dispatch before fibre sourcing; warns if timeline is empty.

### 4.3 Infrastructure Services & Persistence (`TracePass.Infrastructure`)

| Service / File | Role |
|---|---|
| `Data/ApplicationDbContext.cs` | Identity + all 21 domain tables, unique indexes, foreign keys, string enum conversions. |
| `Data/Migrations/` | 9 EF Core migrations (all applied to your Neon PostgreSQL database). |
| `Data/Seeding/IdentitySeeder.cs` | Seeds 6 roles (`Administrator`, `Manufacturer`, `Supplier`, `Distributor`, `Buyer`, `Auditor`) and initial Admin user. |
| `Data/Seeding/MasterDataSeeder.cs` | Seeds realistic Pakistani textile materials (organic cotton, recycled polyester, reactive dyes, trims) and `Indus Valley Spinning Mills`. |
| `Data/Seeding/ComplianceRuleSeeder.cs` | Seeds 10 active compliance rules covering all 8 evaluator types. |
| `Services/TracePassAuthenticationService.cs` | JWT access token generation (15 min) + SHA-256 hashed rotating `RefreshToken` (`httpOnly` cookie). |
| `Services/OrganizationService.cs` & `UserManagementService.cs` | Organization CRUD/verify and Admin user provisioning. |
| `Services/MaterialService.cs` & `SupplierService.cs` | Paginated master catalog and supplier profile management. |
| `Services/AuditLogService.cs` & `AuditLogQueryService.cs` | Transactional audit staging (`StageEntry`) and read-only filtered audit query. |
| `Services/PassportCodeGenerator.cs` & `QrCodeImageGenerator.cs` | Crypto-random `TP-XXXXXX` codes and PNG QR generation via `QRCoder`. |
| `Services/ProductService.cs` | Org-scoped passport CRUD, composition/claims/sustainability/batches, submit & publish lifecycle. |
| `Services/TimelineMergeService.cs` & `TraceabilityService.cs` | Event/shipment creation, receipt recording, and pure chronological timeline merging. |
| `Services/LocalFileStorage.cs` & `CertificateService.cs` | Randomized disk storage, duplicate certificate checks, auditor verify/reject, authorized downloads. |
| `Services/ComplianceService.cs` | Builds product snapshots, executes active evaluators, appends `ComplianceCheckRun`/`ComplianceCheck`/`ComplianceReview`, enforces blocking-failure guard, dispatches notifications. |
| `Services/PublicPassportService.cs` | Projects sanitized `PublicPassportDto` for `Published` products and checks `Open` recalls. |
| `Services/NotificationService.cs` & `SmtpEmailSender.cs` | User/role/org in-app notifications and optional SMTP email delivery. |
| `Services/RecallService.cs` & `IncidentService.cs` | Traces affected manufacturers, suppliers, and shipment partners on recall; tracks acknowledgements and incidents. |
| `Services/DashboardService.cs` & `PdfReportService.cs` | Aggregates role-scoped KPIs/charts and renders A4 Passport & Compliance PDFs via `QuestPDF`. |

### 4.4 API Controllers & Routes (`TracePass.Api`)

| Controller | Base Route | Key Endpoints & Auth |
|---|---|---|
| `AuthController` | `/api/auth` | `POST login`, `POST refresh`, `POST logout`, `GET me` |
| `AdminController` | `/api/admin` | `GET dashboard` (`AdministratorOnly`) |
| `OrganizationsController` | `/api/organizations` | `GET`, `POST`, `PUT`, `POST {id}/verify`, `POST {id}/deactivate` |
| `UsersController` | `/api/users` | `GET`, `POST` (`AdministratorOnly`) |
| `MaterialsController` | `/api/materials` | `GET` (paged), `POST`/`PUT`/`DELETE` (`AdministratorOnly`) |
| `SuppliersController` | `/api/suppliers` | `GET` (paged), `GET {orgId}`, `POST`, `PUT` |
| `ProductsController` | `/api/products` | `GET`, `POST`, `PUT`, `PUT materials\|claims\|sustainability`, `POST/PUT/DELETE batches`, `POST submit\|publish`, `GET qr\|qr/download`, `GET timeline` |
| `EventsController` | `/api/events` | `GET` (paged & filtered), `POST` (`SupplyChainActor`) |
| `ShipmentsController` | `/api/shipments` | `GET` (paged), `POST`, `POST {id}/receive` (`SupplyChainActor`) |
| `CertificatesController` | `/api/certificates` | `GET`, `POST` (multipart), `POST verify\|reject` (`AuditorOrAdmin`), `GET {id}/file` |
| `DocumentsController` | `/api/documents` | `GET`, `POST` (multipart), `GET {id}/file` |
| `ComplianceController` | `/api/compliance` | `GET rules`, `PUT rules/{id}` (`AdministratorOnly`), `POST products/{id}/run`, `GET products/{id}/history`, `POST reviews` (`AuditorOrAdmin`) |
| `PublicPassportsController` | `/api/public/passports` | `GET {code}` (`[AllowAnonymous]`, rate-limited 60 req/min) |
| `NotificationsController` | `/api/notifications` | `GET`, `GET unread-count`, `POST {id}/read`, `POST read-all` |
| `RecallsController` | `/api/recalls` | `GET`, `GET {id}`, `POST` (`ManufacturerAuditorOrAdmin`), `POST {id}/acknowledge`, `POST {id}/close` |
| `IncidentsController` | `/api/incidents` | `GET`, `POST`, `POST {id}/assign`, `POST {id}/resolve` (`AuditorOrAdmin`) |
| `DashboardController` | `/api` | `GET dashboard/summary`, `GET reports/products/{id}/passport-pdf`, `GET reports/products/{id}/compliance-pdf` |
| `AuditLogsController` | `/api/audit-logs` | `GET` (`AuditorOrAdmin`, read-only paged & filtered) |

---

## 5. Frontend Architecture (`TracePass/frontend/src/`)

- **`api/client.ts` & `api/types.ts`:** Fetch wrapper storing the short-lived JWT access token **in memory** (not `localStorage`), automatically retrying `401` once via `POST /api/auth/refresh` (`credentials: 'include'` for the `httpOnly` cookie), plus `apiDownloadBlob` for QR PNGs, certificates, and QuestPDF downloads.
- **`app/AuthContext.tsx` & `app/useAuth.ts`:** Restores session silently on page reload via refresh cookie and exposes `login`, `logout`, `user`, and `isLoading`.
- **`components/AppShell.tsx`:** Deep forest-green sidebar (`#0F2922`) with role-filtered navigation, organization badge, live unread notification bell dropdown, and sign-out control.
- **`components/DataTable.tsx` & `StatusBadge.tsx`:** Reusable server-side paginated table and semantic pill badges.
- **Feature Pages (`features/*`):** 14 routed views covering Login, Dashboard (Recharts Donut + Area Chart + Action Queues), Passports List, 4-Step Create Wizard, Passport Detail (stepper, QR/PDF export, 5 tabs), Supply-Chain Traceability, Certificates Upload & Verification, Auditor Split-View Review, Compliance Rules, Recalls & Incidents, Materials & Suppliers, Organizations & Users, Audit Log, and the mobile-first Public QR Passport (`/p/:code`).

---

## 6. Branch & PR Workflow Before Starting the AI Layer

1. **Merge `backend` → `master`** (via GitHub PR) — contains Phases 0–8 .NET Clean Architecture API, migrations, and 40 unit tests.
2. **Merge `frontend` → `master`** (via GitHub PR) — contains the React 19 UI (`Phases 1–8`) and this guide.
3. **Create an `ai-service` branch from `master`** for **Phase 9–10 (`TracePass/ai-service/` FastAPI)**:
   - `POST /extract/certificate` (`pdfplumber` + Tesseract OCR + structured LLM output)
   - `POST /explain/check` (grounded plain-language rule explanations)
   - `POST /risk/supplier` (scikit-learn supplier risk model on synthetic history)
   - `POST /agent/intake` (bounded <= 8 step compliance intake agent calling `/internal/*` endpoints on the .NET API)
