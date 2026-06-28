# GipLock Backend

A secure smart lock management system built with ASP.NET Core 10 and Clean Architecture, integrating with Tuya IoT devices.
The project was an inspiration of an android project i built in 2025 connecting to Tuya SDK and Kotlin [Giplock Android Client](https://github.com/cliff-gor/GipLock)

## Features

- 🔐 **Secure Authentication**: JWT-based authentication with BCrypt password hashing
- 🏠 **Smart Lock Control**: Remote unlock via Tuya OpenAPI integration
- 👥 **Guest Access Management**: Time-bound temporary access codes
- 📊 **Comprehensive Audit Logs**: Track all lock access events
- ⚡ **Real-time Events**: Background worker for device event monitoring
- 🏗️ **Clean Architecture**: Maintainable, testable, and scalable codebase

## Quick Start

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- PostgreSQL 14+
- Tuya IoT Developer Account

### Android Client 
- [Giplock Android Client](https://github.com/cliff-gor/GipLock)


### Installation

1. **Clone the repository**
```bash
cd GipLockBackend
dotnet restore
```

2. **Configure settings**

Edit `src/GipLock.Api/appsettings.json`:
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Database=giplock;Username=postgres;Password=postgres"
  },
  "Jwt": {
    "SecretKey": "your-secret-key-min-32-chars",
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

3. **Set up the database**
```bash
dotnet ef migrations add InitialCreate --project src/GipLock.Infrastructure --startup-project src/GipLock.Api
dotnet ef database update --project src/GipLock.Infrastructure --startup-project src/GipLock.Api
```

4. **Run the application**
```bash
dotnet run --project src/GipLock.Api
```

The API will be available at `https://localhost:5001`

## API Documentation

### Authentication

#### Register
```http
POST /api/v1/auth/register
Content-Type: application/json

{
  "email": "user@example.com",
  "password": "SecurePassword123!"
}
```

#### Login
```http
POST /api/v1/auth/login
Content-Type: application/json

{
  "email": "user@example.com",
  "password": "SecurePassword123!"
}
```

Response:
```json
{
  "token": "eyJhbGciOiJIUzI1NiIs...",
  "expiresAt": "2026-06-29T20:00:00Z",
  "user": {
    "id": "guid",
    "email": "user@example.com",
    "role": "User"
  }
}
```

### Lock Management (Requires JWT)

All endpoints require the `Authorization: Bearer {token}` header.

#### Get All Locks
```http
GET /api/v1/locks
```

#### Get Lock Status
```http
GET /api/v1/locks/{id}/status
```

Response:
```json
{
  "deviceId": "guid",
  "name": "Front Door Lock",
  "isOnline": true,
  "batteryLevel": 85,
  "lastSeen": "2026-06-28T20:30:00Z"
}
```

#### Unlock Device
```http
POST /api/v1/locks/{id}/unlock
```

#### Create Guest Pass
```http
POST /api/v1/locks/{id}/guest-pass
Content-Type: application/json

{
  "deviceId": "guid",
  "validFrom": "2026-06-29T09:00:00Z",
  "validTo": "2026-06-29T18:00:00Z"
}
```

#### Get Access Logs
```http
GET /api/v1/locks/{id}/logs?skip=0&take=50
```

## Architecture

The project follows **Clean Architecture** principles with four distinct layers:

- **Domain** (`GipLock.Domain`): Core business entities and interfaces
- **Application** (`GipLock.Application`): Business logic and use cases
- **Infrastructure** (`GipLock.Infrastructure`): External integrations (database, Tuya API, JWT)
- **API** (`GipLock.Api`): HTTP controllers and middleware

See [SETUP.md](SETUP.md) for detailed architecture documentation.

## Development

### Build
```bash
dotnet build
```

### Test
```bash
dotnet test
```

### Database Migrations

Create a new migration:
```bash
dotnet ef migrations add MigrationName --project src/GipLock.Infrastructure --startup-project src/GipLock.Api
```

Apply migrations:
```bash
dotnet ef database update --project src/GipLock.Infrastructure --startup-project src/GipLock.Api
```

## Project Structure

```
GipLockBackend/
├── src/
│   ├── GipLock.Domain/          # Core entities and interfaces
│   ├── GipLock.Application/     # Business logic and DTOs
│   ├── GipLock.Infrastructure/  # Database and external services
│   └── GipLock.Api/            # Web API controllers
├── tests/
│   ├── GipLock.Application.Tests/
│   └── GipLock.Api.IntegrationTests/
├── GipLock.Backend.sln
├── Directory.Build.props
└── README.md
```

## Security

- **JWT Authentication**: Secure token-based authentication
- **BCrypt Password Hashing**: Industry-standard password protection
- **Server-Side Signing**: All Tuya API requests signed server-side with HMAC-SHA256
- **Zero-Trust**: Mobile clients never possess Tuya credentials

## Tuya Integration

The system integrates with Tuya Cloud OpenAPI v1.0:

- Device control (unlock, status)
- Guest pass generation
- Real-time event monitoring via background worker
- Automatic wake window management for battery-optimized devices

## Contributing

This is currently a personal project. For questions or collaboration opportunities, please open an issue.

## License

Private project - All rights reserved.

## Contact

For more information, please contact the project maintainer.
