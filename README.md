# Let's Connect

A resume-oriented prototype for private 1-to-1 chat using ASP.NET Core, SignalR sockets, React, SQL Server, and encrypted message storage.

## Features

- Signup and login with salted PBKDF2 password hashing.
- Search users by username.
- Send and accept connection requests.
- Chat only after a connection is accepted.
- Real-time 1-to-1 messaging through SignalR.
- Message bodies are encrypted with AES-GCM before being stored in SQL.

## Architecture

- `Domain`: database entities and core model concepts.
- `Data`: Entity Framework Core `DbContext`.
- `Repositories`: data access abstraction for users.
- `Services`: business rules for auth, connections, and chat.
- `Hubs`: SignalR real-time socket boundary.
- `Dtos`: request and response contracts.

This demonstrates Repository, Service Layer, DTO, Dependency Injection, and Hub/Observer-style real-time messaging patterns.

## Run

Backend:

```powershell
cd .\LetsConnect.Api
dotnet restore
dotnet run --urls http://localhost:5000
```

Frontend:

```powershell
cd .\letsconnect-client
npm install
npm run dev
```

Open `http://127.0.0.1:5173/login`.

Frontend routes:

- `/login`: existing user login.
- `/signup`: new user registration.
- `/search`: find people and manage connection requests.
- `/chat`: accepted-contact 1-to-1 chat.

## Database

The default connection string targets SQL Server LocalDB:

```json
"Server=(localdb)\\MSSQLLocalDB;Database=LetsConnect;Trusted_Connection=True;TrustServerCertificate=True"
```

Use EF migrations in a full setup, or use `LetsConnect.Api/schema.sql` to discuss the schema in interviews.
For prototype convenience, `Database:EnsureCreatedOnStartup` is enabled so EF Core creates the database model automatically when SQL Server LocalDB is available.

## System Design Notes

- Users cannot chat until an accepted `UserConnection` exists.
- Connection pairs are normalized so each pair has one unique row.
- Chat messages store encrypted payload fields: `CipherText`, `Nonce`, and `Tag`.
- SignalR groups are per user, so messages can fan out to all active browser tabs for each participant.
- Token auth is intentionally simple for prototype readability; production should use ASP.NET Core Identity or JWT/OIDC.
