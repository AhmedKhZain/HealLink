# HealLink

HealLink is a Clean Architecture ASP.NET Core Web API for connecting patients with doctors through subscription-based care. It covers account registration and authentication, email confirmation and password reset, doctor approval, patient medical histories and guardians, subscription requests and renewals, payments and refunds via Stripe, and prescription/medical record domain models.

> **Built in February 2025 as a portfolio / CV project.** This repository is published as a clean, secret-free version of the codebase: all credentials were removed, the `ErrorOr` dependency was replaced with the in-repo `ResultOf<T>` pattern, and dependencies were aligned so the solution builds cleanly with **0 errors and 0 warnings**.

---

## Architecture

The solution follows Clean Architecture with dependencies pointing inward:

| Project | Responsibility |
| --- | --- |
| `Common` | Shared result type (`ResultOf<T>`, `Done`, `DoneStatus`), `Error` / `ErrorType`, API response wrapper, audit logging, serialization helpers, and user context contracts |
| `HealLink.Domain` | Enterprise entities, value objects, domain enums, and domain invariants (`User`, `Doctor`, `Patient`, `PatientGuardian`, `DoctorRequest`, `PatientDoctorSubscription`, `Payment`, `Prescription`, etc.) |
| `healLink.Application` | MediatR commands/queries, CQRS handlers, FluentValidation validators, MediatR pipeline behaviors (validation and authorization), repository/service interfaces |
| `HealLink.Infrastructure` | EF Core `HealLinkDbContext`, configurations, migrations, repositories, Unit of Work, JWT token generator, BCrypt password hashing, SMTP email service, Stripe payment service |
| `HealLink.Contracts` | Request/response DTOs and mapping extensions shared between the API and application layers |
| `HealLink.Api` | ASP.NET Core controllers, DI composition (`Program.cs`), Swagger/OpenAPI, CORS, exception handling, and the current-user provider |

### The Result pattern

`ErrorOr` has been removed from the entire solution. All handlers and controllers use `Common.ResultOf.ResultOf<T>`:

- `ResultOf<T>.FromValue(value[, status])` or implicit conversion from `T` for success
- `ResultOf<T>.FromError(error)` / `FromErrors(errors)` or implicit conversion from `Error` / `List<Error>` for failure
- `IsFailure`, `IsDone`, `Errors`, `Value`, and `Match(onValue, onError)` for branching
- `Done.Default` and `DoneStatus` for commands without a payload
- `ApiController.MapResult`, `Problem`, and `ValidationError` translate results to HTTP status codes and Problem Details

---

## Features

- **Authentication & accounts**: registration with BCrypt password hashing, login, JWT access tokens, refresh-token rotation, email confirmation tokens, password reset, and profile updates.
- **Roles & administration**: `Patient`, `Doctor`, and `Admin` roles; admins approve doctor applications and promote users to doctors.
- **Doctor data**: doctors maintain their professional profile and view subscription history.
- **Patients**: medical history (add, query with paging/type filter, delete) and guardian management (add, list, delete).
- **Subscription requests**: patients create initial or renewal requests for a subscription plan; doctors accept or reject them; patients or doctors can cancel.
- **Payments**: Stripe payment authorization, manual capture on acceptance, cancellation, and refund on transaction failure, with payment and refund records persisted in the database.
- **Domain model**: subscriptions with expiry and chat messages, prescription and medication entities, audit log support, and token tracking.
- **API documentation**: Swagger UI enabled in Development at the application root, with OpenAPI JSON at `/swagger/v1/swagger.json`.

---

## Tech stack

- **.NET 10 / ASP.NET Core 10**
- **Entity Framework Core 10** with SQL Server (Code First migrations)
- **MediatR** (CQRS + pipeline behaviors) and **FluentValidation**
- **JWT Bearer authentication** (`System.IdentityModel.Tokens.Jwt`) and **BCrypt.Net-Next**
- **Stripe.net** for payment intents and refunds
- **MailKit** for SMTP email delivery
- **Swashbuckle.AspNetCore** for Swagger / OpenAPI

---

## Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- SQL Server (LocalDB, Express, or full SQL Server)
- Optional: Stripe test keys, Gmail/SMTP credentials, and Cloudinary credentials for the integrations you want to exercise

### 1. Clone and restore

```bash
git clone https://github.com/ahmed-kh56/HealLink.git
cd HealLink
dotnet restore HealLink.sln
```

### 2. Configure settings

`HealLink/appsettings.json` is ignored by Git and is **not** committed with secrets. Copy the provided template and fill in your own values:

```bash
copy HealLink\appsettings.example.json HealLink\appsettings.json
```

Or on macOS/Linux:

```bash
cp HealLink/appsettings.example.json HealLink/appsettings.json
```

Fill in the empty values in `HealLink/appsettings.json`:

| Section | Keys | Purpose |
| --- | --- | --- |
| `ConnectionStrings:DefaultConnection` | SQL Server connection string | Database connection |
| `JwtSettings` | `Key` (at least 32 bytes), `Issuer`, `Audience`, `TokenExpirationInMinutes` | JWT signing and validation |
| `EmailSettings` | `Host`, `Port`, `EnableSsl`, `UserName`, `Password`, `From` | Sending confirmation and reset emails |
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

The app starts in the Development environment with Swagger UI at the root URL (`http://localhost:5000` by default; see `HealLink/Properties/launchSettings.json`). The API can also start without external credentials configured, but endpoints that need the database, SMTP, or Stripe require the corresponding settings.

---

## API overview

| Controller | Base route | Main endpoints |
| --- | --- | --- |
| `AuthenticationController` | `/Authentication` | `POST register`, `POST login`, `POST Tokens`, `POST ConfirmEmail`, `POST ResetPassword`, `POST loginWithRefrshToken`, `POST UpdateProfileData` |
| `AdminController` | `/api/Admin` | `PUT ApproveDoctor/{DoctorId}`, `PUT ChangeRoleToDoctor/{DoctorId}` |
| `DoctorController` | `/api/Doctor` | `PUT UpdateDoctorData/{DoctorId}`, `GET GetDoctorHistory/{DoctorId}` |
| `PatientController` | `/api/Patient` | `POST AddMedicalHistory`, `GET GetMedicalHistoryByUserId/{id}`, `DELETE {id}`, `POST AddGuardian`, `GET GetPatientGuardians/{userId}`, `DELETE DeleteGuardian/{id}` |
| `RequestController` | `/api/Request` | `POST MakeNewSubscriptionRequest`, `GET {Id}`, `GET GetPatientRequests/{userId}`, `PUT AcceptRequest/{requestId}`, `PUT RejectRequest/{requestId}`, `GET CancelRequest/{id}` |

Sample HTTP requests with placeholder values are available in the `tests/` directory (`.http` files for Visual Studio / VS Code REST Client).

---

## Project notes

- Created in **February 2025** as a personal training/portfolio project to demonstrate Clean Architecture, CQRS, domain-driven design, and ASP.NET Core best practices.
- This clean release removes all previously committed secrets, drops unused packages (including `ErrorOr`, `CloudinaryDotNet`, `dotenv.net`, and the obsolete Stripe service), and pins all packages to compatible, non-vulnerable versions.
- The solution builds with `dotnet build HealLink.sln` producing **0 errors and 0 warnings**.

## License

This project is provided for educational and portfolio purposes.
