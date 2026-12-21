# ISPSN — Industrial Spare Parts Sharing Network

[![CI](https://github.com/alperenoldac/ISPSN/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/alperenoldac/ISPSN/actions/workflows/ci.yml)

SEN499 Graduation Project, Software Engineering, Adana Alparslan Türkeş Science and Technology University, 2026–2027 Fall.

ISPSN is a closed B2B web application for factories in the same organized industrial zone. Member companies list unused spare parts with a photo, and technicians search the parts of other companies. The owner company stays anonymous in the search. In the planned request flow, two companies see each other's contact details only after a Loan or Replacement request is accepted. Selling, pricing and payment are not part of the system.

## Status

The project is under development.

| Use case | Priority | Status |
|---|---|---|
| UC1 Register companies and users | Must | Done |
| UC2 Manage listings | Must | Create done; update and remove planned |
| UC3 Search listings | Must | Done |
| UC4 Create request | Must | Planned |
| UC5 Accept or reject request | Must | Planned |
| UC6 Track request status | Must | Planned |
| UC7 Expire and flag requests (background job) | Must | Planned |
| UC8 View request history | Should | Planned |
| UC9 Notify urgent request by e-mail | Should | Planned |
| UC10 Manage category tree | Must | Done |
| UC11 Change own password | Must | Done |
| UC12 Reset forgotten password | Should | Planned |

Installation with Docker is also planned.

## Roles

| Role | Functions available now |
|---|---|
| PlatformAdmin | Registers companies and their users; manages the category tree |
| CompanyManager | Creates and views the listings of the own company |
| Technician | Searches the listings of other companies |

Every user can change their own password. There is no self-registration.

## Technology

- .NET 10, ASP.NET Core MVC (Razor views), ASP.NET Core Identity
- PostgreSQL 18, Entity Framework Core 10
- SkiaSharp for photo validation, metadata removal and thumbnails
- xUnit, NSubstitute, GitHub Actions

## Project structure

```
src/ISPSN.Domain          entities and business rules, no dependencies
src/ISPSN.Application     use-case services and interfaces
src/ISPSN.Infrastructure  EF Core, repositories, Identity, image processing
src/ISPSN.Web             controllers, views, configuration
tests/                    domain, application and integration test projects
```

## How to run (macOS)

These steps were written for macOS. Other operating systems have not been tested yet.

### 1. Install

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- PostgreSQL 18, for example with [Postgres.app](https://postgresapp.com). Open Postgres.app and start the server.

### 2. Get the code

```bash
git clone https://github.com/alperenoldac/ISPSN.git
cd ISPSN
```

### 3. Set the local secrets

Secrets are stored with .NET User Secrets, outside the repository. Replace the placeholder with your own password. It needs at least 6 characters with an uppercase letter, a lowercase letter, a digit and a special character.

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=ispsn_dev;Username=$(whoami)" --project src/ISPSN.Web
dotnet user-secrets set "FirstAdmin:Email" "admin@ispsn.local" --project src/ISPSN.Web
dotnet user-secrets set "FirstAdmin:Password" '<choose-a-password>' --project src/ISPSN.Web
```

The connection string fits the default Postgres.app setup, where the macOS user connects without a password. For another PostgreSQL installation, set `Username` and add `Password=...`.

### 4. Trust the HTTPS development certificate

```bash
dotnet dev-certs https --trust
```

### 5. Start the application

```bash
dotnet run --project src/ISPSN.Web --launch-profile https
```

Open https://localhost:7042. The first start creates the database, the tables, the roles, the system "Other" categories and the first PlatformAdmin account. Use the `https` profile, because the login cookie is sent only over HTTPS.

### 6. First steps

1. Log in with the PlatformAdmin account from step 3.
2. In **Categories**, create a category and a subcategory.
3. In **Companies**, register two companies. Add a CompanyManager to the first and a Technician to the second.
4. Log in as the CompanyManager and create a listing with a JPEG or PNG photo (max 5 MB).
5. Log in as the Technician and find the listing in **Search**.

Use only synthetic data, for example e-mail addresses that end with `.local`.

### Troubleshooting

- `Failed to connect to 127.0.0.1:5432`: PostgreSQL is not running. Open Postgres.app and start the server.
- `Could not create the first PlatformAdmin`: the password does not meet the rules in step 3. Set a new one and start again.

## Build and test

```bash
dotnet build
dotnet test
dotnet format --verify-no-changes
```

The current tests do not need a running database.

## Development process

- Every change is made on a feature branch and merged into `main` with a pull request.
- GitHub Actions runs the build, the format check and the tests on every pull request and on every push to `main`. `main` accepts a pull request only when this check is green.
- No secrets are stored in the repository.
