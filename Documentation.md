# FlightLogDotNet — Documentation

## Overview

**FlightLogDotNet** is an ASP.NET Core REST API application for managing a gliding club's flight log. It tracks takeoffs and landings of gliders and towplanes, manages club members and aircraft, and can export flight data to CSV.

- **Author/Company:** Profinit EU, s.r.o.
- **Version:** 1.0.26
- **Target Framework:** .NET 10.0
- **Neutral Language:** cs-CZ (Czech)

---

## Solution Structure

```
FlightLogDotNet.sln
├── FlightLogNet/               # Main web application project
└── FlightLogNet.Tests/         # Test project
```

---

## Projects

### `FlightLogNet` — Main Application

**Type:** ASP.NET Core Web API (`Microsoft.NET.Sdk.Web`)

#### Key NuGet Dependencies

| Package | Purpose |
|---|---|
| `AutoMapper` | Object-to-object mapping |
| `Microsoft.EntityFrameworkCore.Sqlite` | SQLite database provider |
| `Npgsql.EntityFrameworkCore.PostgreSQL` | PostgreSQL database provider |
| `Microsoft.Extensions.Logging.Log4Net.AspNetCore` | Log4Net integration |
| `NWebsec.AspNetCore.Middleware` | HTTP security headers |
| `RestSharp` | HTTP client for external API calls |
| `SonarAnalyzer.CSharp` | Static code analysis |

#### Entry Points

- **`Program.cs`** — Application entry point; creates the host using `Startup`.
- **`Startup.cs`** — Configures services and the HTTP request pipeline. In development mode, rebuilds the database on every start (`TestDatabaseGenerator.RenewDatabase`). In production, ensures the database exists and seeds it if newly created.
- **`InjectConfiguration.cs`** — Central DI registration. Registers all repositories, operations, facades, and the `IClubUserDatabase` implementation (currently wired to `ClubUserDatabaseStub`).

---

### `FlightLogNet.Tests` — Test Project

**Type:** Class library (`Microsoft.NET.Sdk`)

#### Key NuGet Dependencies

| Package | Purpose |
|---|---|
| `xunit` | Test framework |
| `Xunit.DependencyInjection` | DI support in xUnit tests |
| `Moq` | Mocking library |
| `coverlet.collector` | Code coverage collection |
| `Microsoft.NET.Test.Sdk` | Test runner |

The test project references the main `FlightLogNet` project. Its `Startup.cs` reuses `InjectConfiguration.Initialization` to bootstrap the same DI container for integration tests.

---

## Application Architecture

The application follows a layered architecture:

```
HTTP Request
    ↓
Controllers  (HTTP layer)
    ↓
Facades      (orchestration, thin service layer)
    ↓
Operations   (business logic)
    ↓
Repositories (data access via EF Core)
    ↓
Database     (SQLite or PostgreSQL)
```

External user data is accessed through:
```
Operations
    ↓
IClubUserDatabase  (integration abstraction)
    ↓
ClubUserDatabase (REST API) or ClubUserDatabaseStub (hardcoded)
```

---

## Layer Details

### Controllers (`FlightLogNet/Controllers/`)

All controllers are `[ApiController]` with `[EnableCors]` and route by class name (`[Route("[controller]")]`).

| Controller | Route | Endpoints |
|---|---|---|
| `AirplaneController` | `/Airplane` | `GET /Airplane` — list all club airplanes |
| `FlightController` | `/Flight` | `GET /Flight/InAir` — flights currently airborne |
| | | `POST /Flight/Takeoff` — record a takeoff |
| | | `POST /Flight/Land` — record a landing |
| | | `GET /Flight/Report` — full flight report |
| | | `GET /Flight/Export` — download CSV export |
| `UserController` | `/User` | `GET /User` — list all club members |

---

### Facades (`FlightLogNet/Facades/`)

Thin orchestration layer between controllers and operations/repositories. No business logic lives here.

| Facade | Dependencies | Responsibility |
|---|---|---|
| `AirplaneFacade` | `IAirplaneRepository` | Fetches club airplanes |
| `FlightFacade` | `IFlightRepository`, `TakeoffOperation`, `LandOperation`, `GetExportToCsvOperation` | Delegates flight actions to operations |
| `PersonFacade` | `IClubUserDatabase` | Fetches club members from integration layer |

---

### Operations (`FlightLogNet/Operation/`)

Contain the core business logic.

| Operation | Purpose |
|---|---|
| `TakeoffOperation` | Creates flight records for both glider and towplane; resolves or creates persons and airplanes; converts Zulu time to local time |
| `LandOperation` | Records a landing time; converts Zulu time to local time |
| `CreatePersonOperation` | Resolves a person: returns null for null input, adds a guest directly, finds existing member in DB, or fetches from `IClubUserDatabase` and creates them |
| `GetExportToCsvOperation` | Queries all glider and towplane flights and serializes them to a UTF-8 CSV byte array |

`ReportLocalization.resx` / `ReportLocalization.Designer.cs` — embedded localization resource for report strings.

---

### Repositories (`FlightLogNet/Repositories/`)

EF Core–based data access. Each repository creates its own scoped `LocalDatabaseContext` per operation (not injected as a shared context).

#### `LocalDatabaseContext`

Extends `DbContext`. Selects the database provider based on configuration:
- `SqliteConnectionString` → SQLite
- `NpgsqlConnectionString` → PostgreSQL
- Neither → defaults to `Data Source=local.db` (SQLite)

#### Repository Interfaces (`Repositories/Interfaces/`)

| Interface | Methods |
|---|---|
| `IAirplaneRepository` | `GetClubAirplanes`, `AddGuestAirplane`, `TryGetAirplane` |
| `IFlightRepository` | `GetAllFlights`, `GetFlightsInTheAir`, `LandFlight`, `TakeoffFlight`, `CreateFlight`, `GetReport` |
| `IPersonRepository` | `TryGetPerson`, `AddGuestPerson`, `CreateClubMember` |

#### Implementations

- **`AirplaneRepository`** — `IAirplaneRepository`
- **`FlightRepository`** — `IFlightRepository`; handles complex EF queries with eager loading (`Include`/`ThenInclude`)
- **`PersonRepository`** — `IPersonRepository`

---

### Entities (`FlightLogNet/Repositories/Entities/`)

EF Core entity classes that map to database tables. Each entity has a `ToModel()` method that produces the corresponding API model.

| Entity | Key Fields |
|---|---|
| `Flight` | `Id`, `TakeoffTime`, `LandingTime`, `Airplane`, `Pilot`, `Copilot`, `Task`, `Note`, `Type` (Glider/Towplane) |
| `FlightStart` | Links a `Glider` flight and a `Towplane` flight representing a paired takeoff |
| `Person` | `Id`, `MemberId`, `FirstName`, `LastName`, `PersonType`, `Address` |
| `Address` | `Street`, `City`, `PostalCode`, `Country` |
| `Airplane` | `Id`, `ClubAirplane` (navigation), `GuestAirplaneImmatriculation`, `GuestAirplaneType` |
| `ClubAirplane` | `Immatriculation`, `AirplaneType` (navigation) |
| `AirplaneType` | `Type` (string) |
| `PersonType` | Enum distinguishing club members from guests |

---

### Models (`FlightLogNet/Models/`)

DTO/API models used in controller request/response bodies and passed between layers.

| Model | Purpose |
|---|---|
| `AirplaneModel` | Airplane id, immatriculation, type |
| `AirplaneWithCrewModel` | Airplane + Pilot + Copilot (used in takeoff) |
| `FlightModel` | Full flight view (id, times, airplane, pilot, copilot, task) |
| `FlightTakeOffModel` | Takeoff request: towplane, glider, takeoff time, task |
| `FlightLandingModel` | Landing request: flight id, landing time |
| `CreateFlightModel` | Internal model for creating a flight DB record |
| `PersonModel` | MemberId, FirstName, LastName, Address |
| `AddressModel` | Street, City, PostalCode, Country |
| `ReportModel` | Glider + Towplane flight pair (from `FlightStart`) |
| `FlightType` | Enum: `Glider`, `Towplane` |

---

### Integration (`FlightLogNet/Integration/`)

Abstraction for accessing external club member data.

| Type | Purpose |
|---|---|
| `IClubUserDatabase` | Interface: `GetClubUsers()`, `TryGetClubUser(memberId, out PersonModel)` |
| `ClubUserDatabase` | Live implementation: calls the REST API at `ClubUsersApi` (configured in `appsettings.json`) using `RestSharp`; deserializes `ClubUser` JSON and maps to `PersonModel` |
| `ClubUserDatabaseStub` | Stub implementation with 6 hardcoded club members; used by default (registered in `InjectConfiguration`) |
| `ClubUser` | Internal DTO representing the external API's user object |

To switch from the stub to the real API, swap the comment in `InjectConfiguration.cs`:
```csharp
// services.AddScoped<IClubUserDatabase, ClubUserDatabaseStub>();
services.AddScoped<IClubUserDatabase, ClubUserDatabase>();
```

---

## Configuration

### `appsettings.json`

```json
{
  "Logging": { "LogLevel": { "Default": "Information" } },
  "AllowedHosts": "*",
  "ClubUsersApi": "http://vyuka.profinit.eu:8080/"
}
```

### `appsettings.Development.json`

```json
{
  "Logging": { "LogLevel": { "Default": "Trace" } },
  "ClubUsersApi": "http://vyuka.profinit.eu:8080/"
}
```

### Relevant configuration keys

| Key | Purpose |
|---|---|
| `SqliteConnectionString` | Path to SQLite file; overrides default `local.db` |
| `NpgsqlConnectionString` | PostgreSQL connection string |
| `ClubUsersApi` | Base URL for the external club users REST API |
| `AllowedOrigins` | CORS allowed origins array; if absent, any origin is allowed |

### Logging

Log4Net is used for structured logging, configured via `log4net.config`. The log is written to `app.log` with rolling by date.

---

## Tests (`FlightLogNet.Tests/`)

### Structure

```
FlightLogNet.Tests/
├── Operation/
│   ├── CreatePersonOperationTests.cs   # Unit tests with Moq mocks
│   └── GetExportToCsvOperationTests.cs # CSV export tests
├── Repositories/
│   ├── AirplaneRepositoryTests.cs      # Integration tests against SQLite
│   └── FlightRepositoryTests.cs        # Integration tests against SQLite
├── Startup.cs                          # DI bootstrap for test host
└── ExpectedResult.resx                 # Embedded expected output strings
```

### Test Patterns

- **Unit tests** (e.g., `CreatePersonOperationTests`) use `Moq` with `MockBehavior.Strict` to mock `IPersonRepository` and `IClubUserDatabase`, covering null input, guest creation, finding existing members, and creating new club members.
- **Integration tests** (e.g., `FlightRepositoryTests`, `AirplaneRepositoryTests`) use a real SQLite database; each test calls `TestDatabaseGenerator.RenewDatabase` to reset state before asserting.
- `Xunit.DependencyInjection` allows `IConfiguration` to be injected directly into test class constructors.

---

## Database Seeding

`TestDatabaseGenerator` (in the main project) creates and seeds the SQLite database with a known set of airplanes, persons, and flights for use in development and tests.

---

## Key Design Decisions

- **Dual database support:** SQLite for local development/tests, PostgreSQL for production, controlled purely by configuration.
- **Integration stub pattern:** `IClubUserDatabase` has a hardcoded stub to enable development and testing without access to the external API.
- **Per-operation DbContext:** Repositories create a new `LocalDatabaseContext` per method call (using `using var`) rather than injecting a shared context, avoiding concurrency issues in a scoped-service model.
- **Zulu time handling:** Both `TakeoffOperation` and `LandOperation` convert UTC timestamps to local server time before persisting.
- **FlightStart as a join entity:** A takeoff pairs a glider flight and a towplane flight in the `FlightStart` table, which is the basis for the report view.
