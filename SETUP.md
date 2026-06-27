# GipLock Backend - Setup Guide

## What Was Created

A complete ASP.NET Core 10 backend solution following Clean Architecture principles with:

### Projects Created
- ✅ **GipLock.Domain** - Core entities and interfaces (no dependencies)
- ✅ **GipLock.Application** - Business logic and DTOs
- ✅ **GipLock.Infrastructure** - Database, Tuya API, and JWT security
- ✅ **GipLock.Api** - REST API controllers and middleware
- ✅ **GipLock.Application.Tests** - Unit test project
- ✅ **GipLock.Api.IntegrationTests** - Integration test project

### Features Implemented

#### ✅ Domain Layer
- User, Device, AccessLog, and GuestPass entities
- Repository interfaces (IDeviceRepository, IUserRepository, etc.)
- ITuyaClient interface for IoT integration
- TriggerType enum for access logging

#### ✅ Application Layer
- DTOs for all API operations
- DeviceManagementService with wake window caching
- GuestPassService for temporary access management
- IMemoryCache integration for 60-second lock sleep tracking

#### ✅ Infrastructure Layer
- Complete EF Core setup with AppDbContext
- PostgreSQL support with proper relationships
- All repository implementations
- TuyaRestClient with HMAC-SHA256 signing
- TuyaEventStreamWorker background service
- JWT token generation with BCrypt password hashing

#### ✅ API Layer
- AuthController (login, register)
- LocksController (all lock operations)
- JWT authentication middleware configured
- CORS enabled for mobile apps
- Dependency injection fully configured

#### ✅ Database Schema
- Users table with email/password/role
- Devices table with Tuya integration fields
- AccessLogs table with comprehensive audit trail
- GuestPasses table with time-bound access
- Proper foreign keys and indexes

### API Endpoints

| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | `/api/v1/auth/login` | Authenticate user |
| POST | `/api/v1/auth/register` | Register new user |
| GET | `/api/v1/locks` | Get user's devices |
| GET | `/api/v1/locks/{id}/status` | Get device status |
| POST | `/api/v1/locks/{id}/unlock` | Unlock device |
| POST | `/api/v1/locks/{id}/guest-pass` | Create guest pass |
| GET | `/api/v1/locks/{id}/logs` | Get access logs |

## Next Steps

### 1. Install Entity Framework Tools (if not already installed)
```bash
dotnet tool install --global dotnet-ef
```

### 2. Configure Your Secrets

**IMPORTANT**: Update `src/GipLock.Api/appsettings.json` with:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Database=giplock;Username=YOUR_USER;Password=YOUR_PASSWORD"
  },
  "Jwt": {
    "SecretKey": "GENERATE-A-SECURE-KEY-AT-LEAST-32-CHARACTERS-LONG",
    "Issuer": "GipLock",
    "Audience": "GipLockApp"
  },
  "Tuya": {
    "ClientId": "YOUR-TUYA-CLIENT-ID",
    "ClientSecret": "YOUR-TUYA-CLIENT-SECRET",
    "BaseUrl": "https://openapi.tuyaus.com"
  }
}
```

**Generate a secure JWT key:**
```bash
openssl rand -base64 32
```

### 3. Create the Database

```bash
# Add the initial migration
dotnet ef migrations add InitialCreate \
  --project src/GipLock.Infrastructure \
  --startup-project src/GipLock.Api

# Apply the migration to create the database
dotnet ef database update \
  --project src/GipLock.Infrastructure \
  --startup-project src/GipLock.Api
```

### 4. Run the Application

```bash
dotnet run --project src/GipLock.Api
```

The API will start at:
- HTTPS: `https://localhost:5001`
- HTTP: `http://localhost:5000`

### 5. Test the API

#### Register a User
```bash
curl -X POST https://localhost:5001/api/v1/auth/register \
  -H "Content-Type: application/json" \
  -d '{"email":"test@example.com","password":"Test123!"}'
```

#### Login
```bash
curl -X POST https://localhost:5001/api/v1/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"test@example.com","password":"Test123!"}'
```

#### Get Locks (with JWT token)
```bash
curl -X GET https://localhost:5001/api/v1/locks \
  -H "Authorization: Bearer YOUR_JWT_TOKEN_HERE"
```

## Development Workflow

### Building
```bash
dotnet build
```

### Running Tests
```bash
dotnet test
```

### Creating New Migrations
```bash
dotnet ef migrations add MigrationName \
  --project src/GipLock.Infrastructure \
  --startup-project src/GipLock.Api
```

### Reverting Migrations
```bash
dotnet ef migrations remove \
  --project src/GipLock.Infrastructure \
  --startup-project src/GipLock.Api
```

## Project Structure

```
GipLockBackend/
├── src/
│   ├── GipLock.Domain/              # ✅ Core entities (User, Device, etc.)
│   ├── GipLock.Application/         # ✅ Business services & DTOs
│   ├── GipLock.Infrastructure/      # ✅ EF Core, Tuya, JWT
│   └── GipLock.Api/                 # ✅ REST API controllers
├── tests/
│   ├── GipLock.Application.Tests/   # ✅ Unit tests
│   └── GipLock.Api.IntegrationTests/# ✅ Integration tests
├── Directory.Build.props             # ✅ Global build settings
├── CLAUDE.md                         # ✅ Architecture documentation
├── README.md                         # ✅ User documentation
├── SETUP.md                          # ✅ This file
└── .gitignore                        # ✅ Git ignore rules
```

## Architecture Highlights

### Clean Architecture Layers
```
API Layer (Controllers)
    ↓
Infrastructure (EF Core, Tuya, JWT)
    ↓
Application (Business Logic)
    ↓
Domain (Entities & Interfaces)
```

### Key Design Decisions

1. **Clean Architecture**: Strict dependency inversion - Domain has no dependencies
2. **Repository Pattern**: All database access through repositories
3. **Async/Await**: All I/O operations are async with CancellationToken
4. **Server-Side Security**: Tuya credentials never exposed to mobile clients
5. **Wake Window Caching**: IMemoryCache tracks 60-second device sleep cycle
6. **JWT Authentication**: Stateless, secure token-based auth
7. **BCrypt Hashing**: Industry-standard password security

## Tuya IoT Setup

To integrate with your Tuya devices:

1. Create a Tuya IoT Developer account at https://iot.tuya.com
2. Create a new Cloud Project
3. Link your devices to the project
4. Get your Client ID and Client Secret
5. Add them to `appsettings.json`

## Security Checklist

- [ ] Change the JWT SecretKey in production
- [ ] Use environment variables for secrets (not appsettings.json)
- [ ] Enable HTTPS only in production
- [ ] Configure proper CORS origins (not AllowAny)
- [ ] Set up proper database user permissions
- [ ] Rotate Tuya API credentials regularly

## Common Issues

### Build Errors
If you get missing dependency errors:
```bash
dotnet restore
dotnet build
```

### Database Connection
Ensure PostgreSQL is running:
```bash
# On macOS with Homebrew
brew services start postgresql@14

# Check status
psql -U postgres -c "SELECT version();"
```

### Port Already in Use
Change the port in `src/GipLock.Api/Properties/launchSettings.json`

## What's NOT Included Yet

These features are planned but not yet implemented:

- ❌ Actual EF Core migrations generated
- ❌ Integration test implementations
- ❌ Unit test implementations
- ❌ OpenAPI/Swagger UI configuration
- ❌ Logging configuration (Serilog)
- ❌ Health check endpoints
- ❌ Rate limiting
- ❌ Production deployment scripts

## Resources

- [ASP.NET Core Documentation](https://docs.microsoft.com/aspnet/core)
- [Entity Framework Core](https://docs.microsoft.com/ef/core)
- [Clean Architecture](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html)
- [Tuya OpenAPI](https://developer.tuya.com/en/docs/cloud/)

## Support

For questions or issues, refer to:
- `CLAUDE.md` - Detailed architecture documentation
- `README.md` - User-facing documentation
- Project structure comments in code files

---

**Status**: ✅ Build passes, all layers scaffolded and connected
**Last Updated**: 2026-06-28
