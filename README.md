# Student Management REST API

[![CI](https://github.com/ABDULAZIZBERKET/student-management-api/actions/workflows/ci.yml/badge.svg)](https://github.com/ABDULAZIZBERKET/student-management-api/actions/workflows/ci.yml)
[![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-Web%20API-512BD4)](https://learn.microsoft.com/en-us/aspnet/core/)
[![JWT Auth](https://img.shields.io/badge/Auth-JWT%20Bearer-000000?logo=jsonwebtokens&logoColor=white)](https://jwt.io/)
[![Swagger](https://img.shields.io/badge/Docs-Swagger%20%2F%20OpenAPI-85EA2D?logo=swagger&logoColor=black)](https://swagger.io/)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)
[![Status](https://img.shields.io/badge/Status-Active%20Development-blue)](#roadmap)

A clean, security-focused **ASP.NET Core 8 REST API** for managing student records with **JWT Bearer authentication**, **BCrypt password hashing**, **Role-Based Access Control (RBAC)**, **resource-level ownership enforcement**, and interactive **Swagger / OpenAPI** documentation.

---

## Key Features

- **JWT Bearer Authentication (HS256):** Validates token issuer, audience, lifetime (30-minute expiry), and signing key via ASP.NET Core authentication middleware.
- **Password Security:** Passwords are salted and hashed using `BCrypt.Net-Next` and verified during login—plaintext credentials are never stored.
- **Role-Based & Ownership Authorization:**
  - `Admin` role grants full visibility over all student records.
  - `Student` role enforces **resource-level ownership** on `GET /api/Students/{id}`—students can access only their own record and receive `403 Forbidden` when requesting another student's ID.
  - Selected analytics/summary routes (`/Passed`, `/AverageGrade`) are explicitly marked `[AllowAnonymous]`.
- **Interactive Swagger UI:** Configured with an `Authorization: Bearer <token>` security scheme so protected endpoints can be tested directly from the browser.
- **CORS Policy:** Scoped CORS configuration for local client origins (`http://localhost:5215`, `https://localhost:7217`).

---

## Authentication & Authorization Flow

```mermaid
sequenceDiagram
    participant Client
    participant Auth as AuthController (/api/Auth/Login)
    participant Middleware as JWT Bearer Middleware
    participant Students as StudentsController (/api/Students)

    Client->>Auth: POST /api/Auth/Login { email, password }
    Auth->>Auth: Verify BCrypt password hash
    Auth-->>Client: 200 OK { token } (Claims: NameIdentifier, Email, Role)
    Client->>Middleware: GET /api/Students/{id} + Authorization: Bearer <token>
    Middleware->>Middleware: Validate Issuer, Audience, Lifetime, Signature
    Middleware->>Students: Forward authenticated ClaimsPrincipal
    Students->>Students: Check Role == Admin OR NameIdentifier == {id}
    Students-->>Client: 200 OK (Student) or 403 Forbidden
```

---

## API Endpoints

### Authentication (`/api/Auth`)

| Method | Route | Access | Description |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/Auth/Login` | Public | Authenticates email & password (BCrypt) and returns a signed JWT token |

### Students (`/api/Students`)

| Method | Route | Access | Description |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/Students/All` | `Admin` | Returns all student records |
| `GET` | `/api/Students/Passed` | Public | Returns students with `Grade >= 50` |
| `GET` | `/api/Students/AverageGrade` | Public | Calculates and returns the average student grade |
| `GET` | `/api/Students/{id}` | `Admin` or Record Owner | Returns a student by ID (`403 Forbidden` for unauthorized student IDs) |
| `POST` | `/api/Students` | Authenticated | Creates a new student (hashes password with BCrypt, returns `201 Created`) |
| `PUT` | `/api/Students/{id}` | Authenticated | Updates an existing student's name, age, and grade |
| `DELETE` | `/api/Students/{id}` | Authenticated | Deletes a student by ID |

---

## Project Structure

```text
.
├── Controllers/
│   ├── AuthController.cs          # Login & JWT token generation
│   └── StudentAPIController.cs    # CRUD, queries, RBAC & ownership checks
├── DataSimulation/
│   └── StudentDataSimulation.cs   # In-memory seeded dataset (development stage)
├── Model/
│   ├── LoginRequest.cs            # Login payload model
│   └── Student.cs                 # Student domain model
├── Properties/
│   └── launchSettings.json        # HTTP/HTTPS development launch profiles
├── Program.cs                     # DI, CORS, JWT middleware & Swagger setup
└── StudentApi.csproj              # .NET 8 project & NuGet dependencies
```

---

## Getting Started

### Prerequisites
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

### Run Locally

```bash
git clone https://github.com/ABDULAZIZBERKET/student-management-api.git
cd student-management-api
dotnet restore
dotnet run
```

Open Swagger UI in your browser:
- **HTTP:** `http://localhost:5215/swagger`
- **HTTPS:** `https://localhost:7217/swagger`

### Testing Protected Endpoints in Swagger
1. Call `POST /api/Auth/Login` with one of the development accounts seeded in `DataSimulation/StudentDataSimulation.cs`.
2. Copy the returned `token` value.
3. Click **Authorize** in Swagger UI and paste your token (the `Bearer` scheme is configured automatically).
4. Test protected endpoints such as `GET /api/Students/All` (Admin) or `GET /api/Students/{id}` (Admin or matching Student ID).

> **Note (Development Only):** This repository currently uses an in-memory data store and a development-only JWT signing key while core persistence and configuration layers are under active development. Never use hardcoded secrets in production environments.

---

## Roadmap

This API is under active development. Upcoming milestones:

- [ ] Introduce **Response / Request DTOs** to prevent sensitive fields (`PasswordHash`) from being returned in API responses
- [ ] Move JWT signing configuration (`Key`, `Issuer`, `Audience`) to `IConfiguration` / .NET User Secrets & environment variables
- [ ] Replace in-memory `StudentDataSimulation` with **Entity Framework Core + SQL Server / PostgreSQL**
- [ ] Add role-based policies (`Admin`) for `POST`, `PUT`, and `DELETE` operations
- [ ] Add refresh tokens, global exception handling middleware, and unit/integration tests
