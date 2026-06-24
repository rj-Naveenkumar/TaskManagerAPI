# Employee Task Manager API

A production-ready REST API built with **ASP.NET Core 8**, **MySQL**, and **JWT authentication** featuring role-based access control for managing employee tasks across departments.

## Tech Stack

| Layer | Technology |
|---|---|
| Framework | ASP.NET Core 8 Web API |
| Database | MySQL + Entity Framework Core 8 |
| Authentication | JWT Bearer Tokens |
| Password Hashing | BCrypt.Net |
| Logging | Serilog (console + rolling file) |
| API Docs | Swagger / OpenAPI |
| Deployment | Railway (free tier) |

## Project Structure

```
TaskManagerAPI/
├── Controllers/         # API endpoints
│   ├── AuthController.cs
│   ├── TasksController.cs
│   └── DepartmentsController.cs
├── Services/            # Business logic (interface + implementation)
│   ├── AuthService.cs
│   ├── TaskService.cs
│   └── DepartmentService.cs
├── Models/              # EF Core entity models
│   ├── User.cs
│   ├── TaskItem.cs
│   └── Department.cs
├── DTOs/                # Data transfer objects (request/response shapes)
│   ├── AuthDtos.cs
│   ├── TaskDtos.cs
│   └── DepartmentDtos.cs
├── Data/
│   └── AppDbContext.cs  # DbContext + seed data
├── Helpers/
│   └── JwtHelper.cs     # Token generation
├── Middleware/
│   └── ExceptionMiddleware.cs  # Global error handling
├── Migrations/          # EF Core migrations
├── logs/                # Serilog rolling log files (auto-created)
├── appsettings.json
└── Program.cs           # App startup + DI registration
```

## Setup & Run Locally

### Prerequisites
- .NET 8 SDK
- MySQL 8.0+

### Steps

1. **Clone the repo**
   ```bash
   git clone https://github.com/YOUR_USERNAME/TaskManagerAPI.git
   cd TaskManagerAPI
   ```

2. **Update connection string** in `appsettings.json`
   ```json
   "ConnectionStrings": {
     "DefaultConnection": "Server=localhost;Database=TaskManagerDB;User=root;Password=YOUR_PASSWORD;Port=3306;"
   }
   ```

3. **Update JWT key** — change `Jwt:Key` to any 32+ character secret string

4. **Run the app** — migrations run automatically on startup
   ```bash
   dotnet run
   ```

5. **Open Swagger UI**
   ```
   https://localhost:5001/swagger
   ```

## API Endpoints

### Auth
| Method | Endpoint | Access | Description |
|---|---|---|---|
| POST | `/api/auth/register` | Public | Register new user |
| POST | `/api/auth/login` | Public | Login, get JWT token |
| GET | `/api/auth/users` | Admin | List all users |

### Tasks
| Method | Endpoint | Access | Description |
|---|---|---|---|
| GET | `/api/tasks` | All | Get tasks (employees see only theirs) |
| GET | `/api/tasks/{id}` | All | Get task by ID |
| POST | `/api/tasks` | Admin | Create task |
| PUT | `/api/tasks/{id}` | All | Update task (employees: own tasks, status only) |
| DELETE | `/api/tasks/{id}` | Admin | Soft-delete task |

**Task filters (query params):** `?status=Todo`, `?assignedUserId=2`, `?departmentId=1`

### Departments
| Method | Endpoint | Access | Description |
|---|---|---|---|
| GET | `/api/departments` | Public | List all departments |
| GET | `/api/departments/{id}` | Public | Get department |
| POST | `/api/departments` | Admin | Create department |
| PUT | `/api/departments/{id}` | Admin | Update department |
| DELETE | `/api/departments/{id}` | Admin | Delete department |

## Sample Requests

### Register
```json
POST /api/auth/register
{
  "name": "John Doe",
  "email": "john@company.com",
  "password": "Pass@123",
  "role": "Employee",
  "departmentId": 1
}
```

### Login
```json
POST /api/auth/login
{
  "email": "admin@taskmanager.com",
  "password": "Admin@123"
}
```
**Response:**
```json
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "name": "Admin User",
  "email": "admin@taskmanager.com",
  "role": "Admin",
  "expiresAt": "2024-01-01T13:00:00Z"
}
```

### Create Task (use token in Authorization header)
```json
POST /api/tasks
Authorization: Bearer <your_token>
{
  "title": "Fix login bug",
  "description": "Users cannot login with special characters in password",
  "dueDate": "2024-02-01",
  "assignedUserId": 2,
  "departmentId": 1
}
```

## Default Admin Credentials
- **Email:** admin@taskmanager.com
- **Password:** Admin@123

## Key Design Decisions

- **Soft delete:** Tasks are never physically deleted — `IsDeleted = true` hides them via EF query filter
- **DTOs:** Raw EF models never exposed in API responses — prevents leaking `PasswordHash` and circular references
- **Role separation:** Employees can only view/update their own tasks; Admins have full access
- **Global error handling:** `ExceptionMiddleware` catches all unhandled exceptions and returns consistent JSON error responses
- **Serilog:** All requests, auth events, and errors are logged to console and rolling daily log files

## Deploy to Railway

1. Push to GitHub
2. Go to [railway.app](https://railway.app) → New Project → Deploy from GitHub
3. Add a MySQL plugin
4. Set environment variables:
   - `ConnectionStrings__DefaultConnection` = Railway's MySQL connection string
   - `Jwt__Key` = your secret key
   - `Jwt__Issuer` = TaskManagerAPI
   - `Jwt__Audience` = TaskManagerClient
5. Railway auto-detects .NET and deploys
