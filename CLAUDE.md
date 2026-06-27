# GipLock Backend - Clean Architecture Project

## Project Overview

GipLock is a secure smart lock management system that integrates with Tuya IoT devices. The backend is built using **Clean Architecture** principles with ASP.NET Core 10, providing a RESTful API for mobile applications to control smart locks, manage guest access, and maintain comprehensive audit logs.

## Architecture

This project follows **Clean Architecture** (Onion Architecture) with strict dependency inversion:

```
┌─────────────────────────────────────────┐
│          GipLock.Api (Entry)            │  ← HTTP Controllers, Middleware
├─────────────────────────────────────────┤
│     GipLock.Infrastructure              │  ← EF Core, Tuya Client, JWT
├─────────────────────────────────────────┤
│     GipLock.Application                 │  ← Business Logic, Services
├─────────────────────────────────────────┤
│     GipLock.Domain                      │  ← Entities, Interfaces (Core)
└─────────────────────────────────────────┘
```

### Layer Responsibilities

- **Domain Layer**: Pure business entities and interfaces. No dependencies.
- **Application Layer**: Use cases and business logic. Depends only on Domain.
- **Infrastructure Layer**: External concerns (database, APIs, security). Implements Domain interfaces.
- **API Layer**: HTTP endpoints and middleware. Composes all layers via DI.

## Solution Structure

```
GipLock.Backend.sln
├── src/
│   ├── GipLock.Domain/              # Core Entities & Interfaces
│   │   ├── Entities/
│   │   │   ├── User.cs
│   │   │   ├── Device.cs
│   │   │   ├── AccessLog.cs
│   │   │   └── GuestPass.cs
│   │   ├── Enums/
│   │   │   └── TriggerType.cs
│   │   └── Interfaces/
│   │       ├── ITuyaClient.cs
│   │       ├── IDeviceRepository.cs
│   │       ├── IUserRepository.cs
│   │       ├── IAccessLogRepository.cs
│   │       └── IGuestPassRepository.cs
│   │
│   ├── GipLock.Application/         # Business Logic & DTOs
│   │   ├── DTOs/
│   │   │   ├── AuthDto.cs
│   │   │   ├── DeviceDto.cs
│   │   │   ├── LockStatusDto.cs
│   │   │   ├── AccessLogDto.cs
│   │   │   └── GuestPassDto.cs
│   │   └── Services/
│   │       ├── DeviceManagementService.cs
│   │       └── GuestPassService.cs
│   │
│   ├── GipLock.Infrastructure/      # External Integrations
│   │   ├── Persistence/
│   │   │   ├── AppDbContext.cs
│   │   │   └── Repositories/
│   │   │       ├── UserRepository.cs
│   │   │       ├── DeviceRepository.cs
│   │   │       ├── AccessLogRepository.cs
│   │   │       └── GuestPassRepository.cs
│   │   ├── Tuya/
│   │   │   ├── TuyaRestClient.cs
│   │   │   └── TuyaEventStreamWorker.cs
│   │   └── Security/
│   │       └── JwtTokenGenerator.cs
│   │
│   └── GipLock.Api/                 # Web API Entry Point
│       ├── Controllers/
│       │   ├── AuthController.cs
│       │   └── LocksController.cs
│       ├── Program.cs
│       └── appsettings.json
│
└── tests/
    ├── GipLock.Application.Tests/
    └── GipLock.Api.IntegrationTests/
```

## Database Schema

Using PostgreSQL with Entity Framework Core migrations:

### Users
- `Id` (Guid, PK)
- `Email` (string, unique)
- `PasswordHash` (string)
- `Role` (string)
- Relations: 1:M with Devices and AccessLogs

### Devices
- `Id` (Guid, PK)
- `TuyaDevId` (string, unique)
- `LocalKey` (string)
- `Name` (string)
- `OwnerId` (Guid, FK → Users)
- `BatteryLevel` (int?)
- Relations: 1:M with AccessLogs and GuestPasses

### AccessLogs
- `Id` (long, PK)
- `DeviceId` (Guid, FK → Devices)
- `UserId` (Guid?, FK → Users)
- `Timestamp` (DateTime)
- `TriggerType` (enum)
- `Success` (bool)

### GuestPasses
- `Id` (Guid, PK)
- `DeviceId` (Guid, FK → Devices)
- `PassCode` (string)
- `ValidFrom` (DateTime)
- `ValidTo` (DateTime)
- `IsRevoked` (bool)

## API Endpoints

### Authentication
- `POST /api/v1/auth/login` - Authenticate and get JWT token
- `POST /api/v1/auth/register` - Register new user

### Lock Management (Requires JWT)
- `GET /api/v1/locks` - Get all user's devices
- `GET /api/v1/locks/{id}/status` - Get device status (battery, online state)
- `POST /api/v1/locks/{id}/unlock` - Remotely unlock device
- `POST /api/v1/locks/{id}/guest-pass` - Create temporary guest pass
- `GET /api/v1/locks/{id}/logs` - Get access history

## Key Features

### Security
- **Server-Side HMAC-SHA256 Signing**: All Tuya API requests are cryptographically signed on the server. Mobile clients never possess Tuya credentials.
- **JWT Authentication**: Stateless token-based auth with role-based authorization.
- **Password Hashing**: BCrypt for secure password storage.

### Tuya Integration
- **REST Client**: Complete implementation of Tuya OpenAPI v1.0 with request signing.
- **Event Stream Worker**: Background service for real-time device event monitoring (MQTT/Pulsar).
- **Wake Window Caching**: IMemoryCache tracks the 60-second device wake window to prevent timeout failures.

### Caching Strategy
The physical lock enters deep sleep after 60 seconds. The `DeviceManagementService` uses `IMemoryCache` to track wake state and reject unlock requests if the device is sleeping.

## Configuration

### appsettings.json

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Database=giplock;Username=postgres;Password=postgres"
  },
  "Jwt": {
    "SecretKey": "your-secret-key-here-min-32-characters-long",
    "Issuer": "GipLock",
    "Audience": "GipLockApp"
  },
  "Tuya": {
    "ClientId": "your-tuya-client-id",
    "ClientSecret": "your-tuya-client-secret",
    "BaseUrl": "https://openapi.tuyaus.com"
  }
}
```

## Getting Started

### Prerequisites
- .NET 10 SDK
- PostgreSQL 14+
- Tuya IoT Developer Account

### Setup

1. Clone and restore packages:
```bash
dotnet restore
```

2. Update `appsettings.json` with your credentials

3. Create the database:
```bash
dotnet ef migrations add InitialCreate --project src/GipLock.Infrastructure --startup-project src/GipLock.Api
dotnet ef database update --project src/GipLock.Infrastructure --startup-project src/GipLock.Api
```

4. Run the application:
```bash
dotnet run --project src/GipLock.Api
```

## Testing

### Unit Tests
```bash
dotnet test tests/GipLock.Application.Tests
```

### Integration Tests
```bash
dotnet test tests/GipLock.Api.IntegrationTests
```

## Project Conventions

### Naming
- Services: `{Entity}Service` (e.g., `DeviceManagementService`)
- Repositories: `{Entity}Repository` (e.g., `DeviceRepository`)
- Controllers: `{Entity}Controller` (e.g., `LocksController`)
- DTOs: `{Purpose}Dto` or `{Purpose}Request/Response`

### Dependencies
- Domain → NO dependencies
- Application → Domain only
- Infrastructure → Domain + Application
- API → Application + Infrastructure

### Async/Await
- All I/O operations are async
- Always pass `CancellationToken` to async methods
- Use `Task<T>` for async methods, never `async void`

### Error Handling
- Domain exceptions for business rule violations
- Return null for "not found" in repositories
- Services throw `InvalidOperationException` for business errors
- Controllers map exceptions to appropriate HTTP status codes

## Technology Stack

- **Framework**: .NET 10 / ASP.NET Core
- **Database**: PostgreSQL + Entity Framework Core
- **Authentication**: JWT Bearer Tokens
- **Cryptography**: HMAC-SHA256 (Tuya signing), BCrypt (passwords)
- **Caching**: IMemoryCache
- **Testing**: xUnit + Testcontainers (planned)

## Future Roadmap

- [ ] Multi-tenancy support for property managers
- [ ] Role-Based Access Control (RBAC)
- [ ] Hangfire for automated guest pass cleanup
- [ ] Offline LAN/BLE fallback in mobile app
- [ ] Real-time SignalR notifications
- [ ] Comprehensive integration tests with Testcontainers

## Notes for AI Assistants

When working on this project:
1. **Respect layer boundaries**: Domain should never reference Infrastructure or Application
2. **Use repositories**: Never access `AppDbContext` directly from services
3. **Async everywhere**: All database and HTTP calls must be async
4. **Test new features**: Add unit tests for business logic, integration tests for API endpoints
5. **Follow Clean Architecture**: New features should flow through all layers appropriately
