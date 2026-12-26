# HealLink

HealLink is a **Clean Architecture ASP.NET Core Web API** for a subscription-based healthcare platform that connects **patients** with **doctors**. It models the full journey of a subscription: account creation and verification, doctor onboarding and admin approval, medical history and guardian management, subscription requests and renewals, and payment authorization/capture/refund through Stripe.

> **Made in February 2025** as a personal training and portfolio project. This repository is published as a clean, secret-free release of the codebase, with all credentials removed, dependencies aligned, and a **0 errors / 0 warnings** build.

---

## Contents

- [Motivation](#motivation)
- [Why? (Design Goals & Decisions)](#why-design-goals--decisions)
- [What HealLink Does](#what-heallink-does)
- [Architecture](#architecture)
- [Domain Model](#domain-model)
- [Tech Stack](#tech-stack)
- [Getting Started](#getting-started)
- [API Overview](#api-overview)
- [Project Notes](#project-notes)
- [Skills & Concepts Applied](#skills--concepts-applied)

---

## Motivation

Healthcare platforms are a good domain to practice engineering on because they combine several non-trivial concerns at once: identity and role-based access, sensitive personal data, stateful business workflows (requests -> acceptance -> subscription -> renewal/cancellation), and money movement with external payment providers. Simple CRUD tutorials rarely force you to deal with those together.

HealLink was built in **February 2025** as a portfolio/CV project with two goals:

1. **Learn by building a complete, realistic backend** rather than a collection of isolated exercises - from domain invariants and validation pipelines to JWT authentication, EF Core migrations, SMTP email delivery, and Stripe payment intents.
2. **Demonstrate production-minded habits** in a portfolio piece: clear layer boundaries, explicit error handling instead of throwing exceptions for expected business failures, transactional writes with compensating actions on failure, nullable-safe code that compiles cleanly, and disciplined secret management.

The result is a codebase that shows *how* decisions are made, not just *what* libraries were used.

---

## Why? (Design Goals & Decisions)

| Decision | Reason |
| --- | --- |
| **Clean Architecture with six projects** (`Common`, `Domain`, `Application`, `Infrastructure`, `Contracts`, `Api`) | Keep business rules independent of EF Core, ASP.NET Core, Stripe, and SMTP. Dependencies point inward: `Api -> Application/Infrastructure/Contracts -> Domain -> Common`. |
| **CQRS with MediatR** | Each use case is one command or query with one handler and one request/response contract. This makes features easy to locate, reason about, and test without a fat service layer. |
| **Validation & authorization as MediatR pipeline behaviors** | FluentValidation rules and role checks run centrally before handlers, so handlers stay focused on business logic instead of repeating guards. |
| **`ResultOf<T>` instead of exceptions for expected failures** | Business failures (not found, conflict, invalid state, payment declined) are values, not crashes. Handlers return `ResultOf<T>`, and controllers map it to HTTP status codes and Problem Details via `Match`. This keeps control flow explicit and makes failure cases visible in the type signature. |
| **Rich domain entities with private setters** | State changes go through methods such as `Doctor.Approve`, `DoctorRequest.Accept`, `Payment.MarkAsCaptured`, and `PatientDoctorSubscription.RenewSubscription`. Invalid transitions throw domain exceptions or are blocked by explicit checks instead of allowing arbitrary property mutation. |
| **Unit of Work + explicit transactions** | Multi-entity changes (e.g. accepting a request updates the payment, subscription, and request) are committed together. If the database transaction fails after a Stripe capture, a compensating refund is issued and recorded. |
| **Smart enums for plans and types** | `DoctorSubscriptionPlan`, `RequestType`, `PaymentStatus`, `MedicalHistoryType`, and `Role` are typed value objects rather than magic integers scattered across the codebase. |
| **Configuration template instead of committed secrets** | `appsettings.json` is ignored by Git; `appsettings.example.json` documents every required key. Nothing sensitive ships with the repository. |

---

## What HealLink Does

### 1. Identity, roles & onboarding
- **Registration** creates a `User` with a BCrypt-hashed password and the `Patient` role by default.
- **Email confirmation** uses time-limited, single-use `UserToken` records (`EmailConfirmation` type) sent over SMTP with MailKit.
- **Login** validates credentials and issues a signed JWT containing the user's id, email, role, and display name.
- **Refresh tokens** allow renewing access without re-entering credentials; used refresh tokens are marked as used to prevent replay.
- **Password reset** issues a reset token by email and updates the password hash.
- **Profile updates** change display name, full name, photo path, and email.
- **Admin workflows**: an admin can approve a doctor's application and change a user's role to `Doctor`. The acting admin's id is captured from the current-user context for auditing.

### 2. Doctors & subscriptions
- Doctors maintain their professional data (specialization, bio, pricing/availability fields) and can view their subscription history.
- Subscription plans are modeled with a price and duration in days (e.g. weekly/monthly plans via `DoctorSubscriptionPlan`).
- A `PatientDoctorSubscription` tracks the patient, doctor, start date, expiry date, and chat messages attached to the subscription.

### 3. Patients, medical history & guardians
- Patients can add, list (with pagination and optional type filtering), and delete medical history records.
- Guardians can be added, listed for a patient, and removed.
- `Prescription` and `Medication` entities are part of the domain model for future prescription workflows.

### 4. Subscription requests & payment lifecycle
The core workflow ties domain state and payments together:

1. **Create request** (`Initial` or `Renewal`): the patient selects a doctor and plan, and Stripe authorizes the payment with `capture_method: manual` - funds are held, not yet charged.
2. **Business checks on acceptance**:
   - An `Initial` request is rejected if an active subscription already exists for that patient/doctor pair.
   - A `Renewal` request requires an existing subscription; the subscription is extended by the plan duration.
3. **Doctor accepts**: Stripe captures the authorized payment intent, the payment is marked as captured, the request is accepted, and the subscription is created or renewed - all inside one database transaction.
4. **Compensating refund**: if that transaction fails after capture, the payment is refunded through Stripe and a `RefundItem` is persisted.
5. **Reject or cancel**: the payment intent is cancelled, the request is marked cancelled/rejected, and the payment status is updated. Failed cancellations are recorded explicitly (`MarkAsFailedToCancel`).

### 5. Cross-cutting behaviour
- **JWT bearer authentication** with a configurable signing key, issuer, audience, and lifetime.
- **Authorization behavior** reads the current user from `ICurrentUserProvider` (backed by `IHttpContextAccessor`) and enforces role requirements on protected commands/queries.
- **Problem Details** for consistent error responses; validation errors are converted into model-state Validation Problems.
- **Swagger / OpenAPI** in Development, **CORS** policy, and global exception handling.
- **EF Core migrations** with explicit entity configurations and audit-log support (`AuditLog`, `IAuditable`).

---

## Architecture

```
HealLink.Api  -->  HealLink.Contracts -->  healLink.Application -->  HealLink.Domain -->  Common
     |                                              ^                      ^
     +----------------> HealLink.Infrastructure -----+                      |
                              +---------------------------------------------+
```

| Project | Responsibility |
| --- | --- |
| `Common` | `ResultOf<T>`, `Done`, `DoneStatus`, `Error` / `ErrorType`, `ApiResponse<T>`, audit abstractions, serialization helpers, user-context contracts |
| `HealLink.Domain` | Entities, smart enums, value objects, and domain invariants with no external framework dependencies |
| `healLink.Application` | CQRS commands/queries, handlers, FluentValidation validators, MediatR pipeline behaviors, repository & service interfaces |
| `HealLink.Infrastructure` | EF Core `HealLinkDbContext`, entity configurations, migrations, repositories, `EfUnitOfWork`, JWT token generator, BCrypt hasher, SMTP email service, Stripe payment service |
| `HealLink.Contracts` | Request/response DTOs and mapping extensions between API and application |
| `HealLink.Api` | Controllers, DI composition in `Program.cs`, Swagger, CORS, exception handling, `CurrentUserProvider` |

### Request lifecycle

```
HTTP request
  -> Controller builds a command/query from the contract DTO
  -> MediatR pipeline: ValidationBehavior -> AuthorizationBehavior
  -> Handler calls domain methods + repositories + external services
  -> Handler returns ResultOf<T> (value or list of Error)
  -> ApiController.Match / MapResult converts it to 2xx, ValidationProblem, or Problem Details
```

### The Result pattern

All handlers and controllers use `Common.ResultOf.ResultOf<T>` for explicit, value-based error handling:

- `ResultOf<T>.FromValue(value[, status])` or implicit conversion from `T` for success
- `ResultOf<T>.FromError(error)` / `FromErrors(errors)` or implicit conversion from `Error` / `List<Error>` for failure
- `IsDone`, `IsFailure`, `Errors`, `Value`, and `Match(onValue, onError)` for branching
- `Done.Default` and `DoneStatus` for commands that return no payload
- `ApiController.MapResult`, `Problem`, and `ValidationError` translate results into HTTP responses

`Error` factories (`Error.NotFound`, `Error.Conflict`, `Error.Validation`, `Error.Failure`, `Error.Unauthorized`) carry a code, description, and `ErrorType`, which determines the HTTP status code.

---

## Domain Model

| Area | Entities | Notes |
| --- | --- | --- |
| Identity | `User`, `Admin`, `Doctor`, `Patient`, `UserToken` | Roles via smart enums; tokens have type and expiry |
| Patient data | `MedicalHistory`, `PatientGuardian`, `Prescription`, `Medication` | Medical history typed via `MedicalHistoryType` |
| Subscriptions | `PatientDoctorSubscription`, `PatientDoctorSubscriptionChatMessage` | Expiry-driven active/renewal rules, per-subscription messages |
| Requests | `DoctorRequest`, `DoctorSubscriptionPlan`, `RequestType` | Initial vs. renewal, pending/accepted/rejected/cancelled state |
| Payments | `Payment`, `RefundItem`, `PaymentStatus` | Tracks Stripe payment intent id, amount, status, and refunds |
| Cross-cutting | `AuditLog`, `IAuditable`, `DomainContext` | Entity change tracking helpers |

---

## Tech Stack

- **.NET 10 / ASP.NET Core 10**
- **Entity Framework Core 10** with SQL Server (Code First migrations)
- **MediatR 13** (CQRS + pipeline behaviors) and **FluentValidation 12**
- **JWT Bearer authentication** (`System.IdentityModel.Tokens.Jwt`, `Microsoft.AspNetCore.Authentication.JwtBearer`) and **BCrypt.Net-Next**
- **Stripe.net** for payment authorization, manual capture, cancellation, and refunds
- **MailKit** for SMTP email delivery
- **Ardalis.SmartEnum** for domain smart enums
- **Swashbuckle.AspNetCore** for Swagger / OpenAPI

---

## Getting Started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- SQL Server (LocalDB, Express, or full SQL Server)
- Optional: Stripe test keys, an SMTP account (e.g. Gmail app password), and Cloudinary credentials for the integrations you want to exercise

### 1. Restore

```bash
git clone https://github.com/ahmed-kh56/HealLink.git
cd HealLink
dotnet restore HealLink.sln
```

### 2. Configure settings

`HealLink/appsettings.json` is ignored by Git and ships with no secrets. Copy the template and fill in your own values:

```bash
copy HealLink\appsettings.example.json HealLink\appsettings.json
```

Or on macOS/Linux:

```bash
cp HealLink/appsettings.example.json HealLink/appsettings.json
```

| Section | Keys | Purpose |
| --- | --- | --- |
| `ConnectionStrings:DefaultConnection` | SQL Server connection string | Database connection |
| `JwtSettings` | `Key` (at least 32 bytes), `Issuer`, `Audience`, `TokenExpirationInMinutes` | JWT signing and validation |
| `EmailSettings` | `Host`, `Port`, `EnableSsl`, `UserName`, `Password`, `From` | Confirmation and reset emails |
| `StripeSettings` | `SecretKey`, `PublishableKey`, `Currency` | Payment intents, capture, and refunds |
| `CloudinarySettings` | `CloudName`, `ApiKey`, `ApiSecret` | Media storage configuration |

> **Security:** never commit real keys or connection strings. If a key was ever exposed, rotate/revoke it with the provider. `appsettings.json`, `appsettings.*.local.json`, and `.env*` are ignored by `.gitignore`; `appsettings.example.json` is the only committed configuration template.

### 3. Apply database migrations

```bash
dotnet ef database update --project HealLink.Infrastructure --startup-project HealLink
```

### 4. Build and run

```bash
dotnet build HealLink.sln
dotnet run --project HealLink
```

The application starts in Development with Swagger UI at the root URL (`http://localhost:5000` by default; see `HealLink/Properties/launchSettings.json`). It can also start with placeholder settings, but endpoints that touch the database, SMTP, or Stripe require the corresponding configuration.

Sample HTTP requests with placeholder values live in `tests/` (`.http` files for the VS Code / Visual Studio REST Client). Set `jwtToken`, `password`, and `resetToken` in your client's variables before sending authenticated requests.

---

## API Overview

| Controller | Base route | Main endpoints |
| --- | --- | --- |
| `AuthenticationController` | `/Authentication` | `POST register`, `POST login`, `POST Tokens`, `POST ConfirmEmail`, `POST ResetPassword`, `POST loginWithRefrshToken`, `POST UpdateProfileData` |
| `AdminController` | `/api/Admin` | `PUT ApproveDoctor/{DoctorId}`, `PUT ChangeRoleToDoctor/{DoctorId}` |
| `DoctorController` | `/api/Doctor` | `PUT UpdateDoctorData/{DoctorId}`, `GET GetDoctorHistory/{DoctorId}` |
| `PatientController` | `/api/Patient` | `POST AddMedicalHistory`, `GET GetMedicalHistoryByUserId/{id}`, `DELETE {id}`, `POST AddGuardian`, `GET GetPatientGuardians/{userId}`, `DELETE DeleteGuardian/{id}` |
| `RequestController` | `/api/Request` | `POST MakeNewSubscriptionRequest`, `GET {Id}`, `GET GetPatientRequests/{userId}`, `PUT AcceptRequest/{requestId}`, `PUT RejectRequest/{requestId}`, `GET CancelRequest/{id}` |

---

## Project Notes

- Created in **February 2025** as a personal training/portfolio project demonstrating Clean Architecture, CQRS, domain-driven design, and ASP.NET Core practices.
- This clean release contains **no credentials** in the working tree or Git history, keeps unused dependencies out of the solution, and pins packages to compatible, non-vulnerable versions.
- `dotnet build HealLink.sln` finishes with **0 errors and 0 warnings**.

## Skills & Concepts Applied

Everything below was learned and put into practice while building HealLink - grouped by area, with the concrete place it is used in the codebase.

### Architecture & Design

- **Clean Architecture** - Learned to separate responsibilities into independent projects so business rules never depend on ASP.NET Core, EF Core, or Stripe. Applied across `Common`, `HealLink.Domain`, `healLink.Application`, `HealLink.Infrastructure`, `HealLink.Contracts`, and `HealLink.Api`, with all dependencies pointing inward.
- **Domain-Driven Design (DDD)** - Learned to model the business vocabulary explicitly (requests, subscriptions, payments, plans, tokens) instead of building an anemic CRUD model. Applied in the `HealLink.Domain` entities and domain enums that mirror the subscription workflow.
- **Rich Domain Models** - Learned to keep setters private and expose intention-revealing methods that protect invariants. Applied in `User.UpdatePassword`, `Doctor.Approve`, `DoctorRequest.Accept`/`Reject`/`Cancel`, `PatientDoctorSubscription.RenewSubscription`, `Payment.MarkAsCaptured`/`MarkAsCancelled`, and `UserToken.MarkUsed`.
- **CQRS (Command Query Responsibility Segregation)** - Learned to split write operations (commands) from read operations (queries) into focused use cases. Applied in every feature folder under `healLink.Application` (e.g. `MakeNewSubscriptionRequestCommand`, `AcceptRequestCommand`, `GetMedicalHistoryQuery`, `GetSubscriptionsHistoryQuery`).
- **MediatR** - Learned to decouple controllers from handlers using in-process request dispatch (`ISender.Send`). Applied in all controllers and in the 100+ command/query handlers registered from the application assembly.
- **MediatR Pipeline Behaviors** - Learned to run cross-cutting logic before/after every handler via `IPipelineBehavior<TRequest, TResponse>` constrained to `IResultOf`. Applied in `ValidationBehavior` (FluentValidation) and `AuthorizationBehavior` (role checks from `[Authorize]` attributes on requests).
- **Repository Pattern** - Learned to hide data-access details behind application-owned interfaces and provide both generic operations and domain-specific queries. Applied through `IUsersRepository`, `IDoctorRequestRepository`, `ISubscriptionRepository`, `IMedicalHistoryRepository`, `IPaymentRepository`, and their EF Core implementations, using `AsNoTracking()` for read-only queries.
- **Unit of Work & Data Consistency** - Learned to group multiple repository changes into one atomic commit/rollback boundary. Applied in `EfUnitOfWork.ExecuteInTransactionAsync`, used when accepting a request (payment + subscription + request) and when resetting a password (user + token), with a compensating Stripe refund if the transaction fails after capture.
- **ResultOf<T> / Explicit Error Handling** - Learned to model expected business failures as values instead of exceptions, and to branch with `Match`. Applied everywhere in handlers and controllers through `ResultOf<T>`, `Done`, `Error`, `ErrorType`, and `ApiController.MapResult`/`Problem`.
- **Smart Enums (`Ardalis.SmartEnum`)** - Learned to attach behaviour and metadata to enum-like concepts instead of using raw integers. Applied in `Role`, `TokenTypes`, `DoctorSubscriptionPlan` (price + duration), `RequestType`, `PaymentStatus`, `MedicalHistoryType`, and `StripeConfirmationMethodTypes`.

### Data & Persistence

- **Entity Framework Core (Code First)** - Learned to define schemas in C#, configure relationships with Fluent API, and evolve the database through migrations. Applied in `HealLinkDbContext`, the `Persistence/Configurations` classes, and the migration history in `HealLink.Infrastructure/Persistence/Migrations`.
- **Async LINQ, Pagination & Filtering** - Learned to write non-blocking queries with `async`/`await` and `CancellationToken`, plus `Skip`/`Take` paging. Applied in `GetMedicalHistoriesByUserIdAsync` (page size, page number, optional `MedicalHistoryType` filter) and in subscription-history queries.
- **Audit Logging** - Learned to track entity changes with a reusable abstraction. Applied via `IAuditable`, `AuditLog`, `AuditActionType`, and `AuditableEntityExtensions.Serialize`.

### API & Application Layer

- **ASP.NET Core Web API** - Learned to design RESTful controllers, use `[ApiController]` model binding, and return consistent HTTP responses. Applied in the five feature controllers plus the `ApiController` base class that wraps successes in `ApiResponse<T>` and failures in Validation Problems / Problem Details.
- **Dependency Injection (IoC)** - Learned to compose the application through extension methods and choose appropriate service lifetimes. Applied in `AddPresentation`, `AddInfrastructure`, and `AddApplication` (`AddScoped` repositories and unit of work, `AddSingleton` token generator/password hasher, `IOptions<T>` for settings).
- **FluentValidation** - Learned to write declarative request rules and register validators automatically from the assembly. Applied via `ValidationBehavior`, which converts validation failures into `Error.Validation` entries mapped to HTTP 400.
- **DTOs & Mapping Extensions** - Learned to keep domain entities out of the public API surface. Applied in `HealLink.Contracts` with request-to-command and entity-to-response mapping extensions (e.g. `RegisterRequest.ToCommand()`, `FromAuthenticationResult()`, `ToSubscriptionHistoryResponse()`).
- **Swagger / OpenAPI** - Learned to expose and document an API for consumers. Applied with Swashbuckle (Swagger UI at the root in Development, JSON at `/swagger/v1/swagger.json`) and `.http` sample requests in `tests/`.
- **CORS & Global Error Handling** - Learned to configure cross-origin access and centralised exception/Problem Details handling. Applied with the `AllowAll` policy, `UseExceptionHandler()`, and `AddProblemDetails()` in `Program.cs` / presentation DI.

### Security & External Integrations

- **JWT Bearer Authentication** - Learned to issue HMAC-SHA256 signed tokens with claims and validate issuer, audience, lifetime, and signing key. Applied in `TokenGenerator` and `AddInfrastructure`'s `AddJwtBearer` configuration.
- **Role-Based Authorization & Current-User Context** - Learned to enforce roles inside the application layer, not just via controller attributes. Applied in `AuthorizationBehavior`, `ICurrentUserProvider`, and `CurrentUserProvider` (backed by `IHttpContextAccessor`), including passing the acting admin's id to `Doctor.Approve`.
- **Password Hashing (BCrypt)** - Learned to store salted hashes instead of plain text and verify credentials on login. Applied through `Common.Services.IPasswordHasher` and `HealLink.Infrastructure.Common.Authentication.PasswordHasher.PasswordHasher`.
- **Token Lifecycle / Refresh Tokens** - Learned to generate, expire, and invalidate one-use tokens. Applied in `UserToken` (`TokenTypes.EmailConfirmation`, `TokenTypes.PasswordReset`, `TokenTypes.RefreshToken`), `TokenGenerator`, and the login/confirm/reset handlers.
- **Stripe Payment Integration** - Learned to work with manual payment authorization and capture, cancellation, and refunds against a real payment provider. Applied in `StripePaymentService` (`AuthorizePayment`, `CapturePayment`, `CancelPayment`, `RefundPayment`) wired to `StripeSettings` via `IOptions<StripeSettings>`.
- **SMTP Email Delivery (MailKit)** - Learned to send HTML emails through an SMTP host using configured credentials. Applied in `EmailService` for email confirmation and password-reset tokens.
- **Configuration & Secret Management** - Learned to keep credentials out of source control and bind typed settings sections safely. Applied with `appsettings.example.json`, an ignored `appsettings.json`, and `IOptions<T>` for `JwtSettings`, `EmailSettings`, `StripeSettings`, and `CloudinarySettings`.
- **Nullable Reference Types & Warning-Free Build** - Learned to work with `<Nullable>enable</Nullable>` across all projects and remove nullability warnings with explicit guards. Applied throughout the solution, achieving 0 compiler warnings.
