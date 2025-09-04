# DotNetAssignment

RESTful API using ASP.NET Core 8, EF Core (SQLite), JWT auth (access + refresh), and multilingual support (English, Hindi, Tamil). Includes an example ADO.NET endpoint and xUnit tests.

## Quick Start

```bash
# 1) Install .NET 8 SDK
# 2) Restore & run
dotnet restore
dotnet build
dotnet run --project DotNetAssignment
# Swagger: https://localhost:7123/swagger
```

## Locale
Send `Accept-Language: hi` or `ta` to get localized messages.

## Auth
1. Register:
```http
POST /api/auth/register
{
  "username": "admin",
  "email": "admin@example.com",
  "passwordHash": "Pass@12345"
}
```
2. Assign Admin role to the created user via DB or API once you have an Admin:
```http
POST /api/users/1/roles/Admin   (requires Admin)
```
3. Login:
```http
POST /api/auth/login
{
  "usernameOrEmail": "adminnew",
  "password": "Admin@123"
}
```
4. Use `Authorization: Bearer <access_token>` for protected endpoints.
5. Refresh:
```http
POST /api/auth/refresh
{
  "accessToken": "<old>",
  "refreshToken": "<refresh>"
}
```

## ADO.NET Example
`GET /api/users/stats` (Admin) returns role-wise user counts using raw ADO.NET.

## Testing
```bash
dotnet test
```
