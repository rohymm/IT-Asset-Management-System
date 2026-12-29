# IT Asset Management System

A backend API to manage a company's IT devices: register devices, hand them to employees, return and transfer them, send them to maintenance, and keep a full history of every change.

Built as a training project with **.NET 8**, **ASP.NET Core Web API**, **EF Core 8** and **SQL Server (LocalDB)**.

## Solution structure

| Project | Responsibility |
|---|---|
| `ITAssetManagement.Domain` | Entities, enums and constants (roles). No dependencies. |
| `ITAssetManagement.DataAccess` | `DbContext`, EF Core configuration and migrations. |
| `ITAssetManagement.Business` | Services (business rules) and DTOs. |
| `ITAssetManagement.API` | Controllers, authentication, middleware, `Program.cs`. |

Dependencies go one way: `API -> Business -> DataAccess -> Domain`.

The analysis (requirements, rules, ERD) is in [`docs/analysis.md`](docs/analysis.md).

## How to run

1. Install the .NET 8 SDK, Visual Studio 2022 and SQL Server LocalDB (comes with Visual Studio).
2. Open `ITAssetManagement.sln`.
3. Set **`ITAssetManagement.API`** as the startup project.
4. Check the connection string in `ITAssetManagement.API/appsettings.Development.json`. It must point to a **new** database name, for example `ITAssetManagementDb`:

   ```
   Server=(localdb)\MSSQLLocalDB;Database=ITAssetManagementDb;Trusted_Connection=True;TrustServerCertificate=True;
   ```

5. Press **F5**. On startup the app creates the database, applies all migrations and creates the roles and the test users.
6. Swagger opens in the browser.

## Test accounts

| Email | Password | Role |
|---|---|---|
| admin@company.com | Admin@123 | Administrator |
| supervisor@company.com | Super@123 | ITSupervisor |
| support@company.com | Support@123 | ITSupport |
| employee@company.com | Employee@123 | Employee |

How to log in with Swagger:

1. Call `POST /api/auth/login` with an email and password.
2. Copy the `token` value from the response.
3. Click **Authorize** at the top of the page, paste the token (without the word `Bearer`), and click **Authorize**.
4. The token is valid for 60 minutes.

## Roles and permissions

| Endpoint group | Employee | IT Support | IT Supervisor | Administrator |
|---|---|---|---|---|
| View assets, employees, asset types, tags, dashboard | no | yes | yes | yes |
| Assign, return, transfer, maintenance, change status, add tag | no | yes | yes | yes |
| Register a new asset, retire an asset, add an employee | no | no | yes | yes |

Every endpoint needs a valid token. Only `POST /api/auth/login` is public.

## Main endpoints

| Method | Route | Purpose |
|---|---|---|
| POST | `/api/auth/login` | Log in and get a JWT token |
| GET | `/api/auth/me` | Show the current user and roles |
| GET | `/api/assets` | List with search, filters (`status`, `assetTypeId`, `tag`), sort and paging |
| GET | `/api/assets/{id}` | Details with current holder and full history |
| POST | `/api/assets` | Register an asset (managers) |
| POST | `/api/assets/{id}/assignments` | Assign an available asset to an employee |
| POST | `/api/assets/{id}/return` | Return an asset (condition: Available or Damaged) |
| POST | `/api/assets/{id}/transfer` | Transfer to another employee (one transaction) |
| POST | `/api/assets/{id}/maintenance` | Start maintenance |
| POST | `/api/assets/{id}/maintenance/{recordId}/complete` | Complete maintenance |
| POST | `/api/assets/{id}/status` | Mark Lost / Damaged, or Lost -> Available |
| POST | `/api/assets/{id}/retire` | Retire an asset (managers) |
| POST | `/api/assets/{id}/tags` | Add a tag to an asset |
| GET / POST | `/api/employees` | List / add employees |
| GET | `/api/asset-types`, `/api/tags` | Reference data |
| GET | `/api/dashboard` | Counts by status and recent movements |

## Business rules

- Asset statuses: `Available`, `Assigned`, `UnderMaintenance`, `Damaged`, `Lost`, `Retired`.
- Only an `Available` asset can be assigned, and only to an active employee.
- An asset has at most one open assignment and one open maintenance job (enforced by filtered unique indexes).
- A transfer closes the old assignment and opens the new one in **one transaction**.
- A retired asset can not change anymore. An asset must have no open assignment or maintenance to be retired.
- Every status change writes a row in `AssetStatusHistory` with the user's email, in the same transaction.
- Assets and tags have a many-to-many relationship (`AssetTagLink`).
- Foreign keys use `Restrict`, so history is never deleted by accident.
- `Asset.RowVersion` detects two people changing the same asset at the same time (response `409 Conflict`).

## Error responses

Errors use `ProblemDetails` (`application/problem+json`):

| Code | Meaning |
|---|---|
| 400 | Invalid input |
| 401 | Missing or invalid token |
| 403 | Logged in, but the role is not allowed |
| 404 | Not found |
| 409 | Business rule broken or concurrent change |

## Not done yet

- `GET /api/me/assets` (assets of the signed-in employee)
- Endpoints to manage asset types and user roles
- Unit tests
- Web UI