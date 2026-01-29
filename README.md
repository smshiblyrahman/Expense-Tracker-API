# Expense Tracker API

A comprehensive personal finance management API built with ASP.NET Core 8, featuring secure authentication, income/expense tracking, budget monitoring, and analytics.

## Features

- **User Authentication**: JWT-based authentication with refresh tokens, account lockout, and password reset
- **Transaction Management**: Track income, expenses, and transfers with full CRUD operations
- **Budget Monitoring**: Create budgets with alerts and spending tracking
- **Analytics & Reports**: Dashboard summaries, spending trends, category analysis
- **Multi-Account Support**: Manage multiple financial accounts (cash, bank, credit cards, etc.)
- **Categorization**: System and custom categories for transaction organization

## Tech Stack

- **Framework**: ASP.NET Core 8.0
- **Database**: Microsoft SQL Server
- **ORM**: Entity Framework Core + Dapper
- **Authentication**: JWT Bearer Tokens
- **Logging**: Serilog
- **Validation**: FluentValidation
- **Documentation**: Swagger/OpenAPI

## Project Structure

```
ExpenseTrackerAPI/
├── src/
│   ├── ExpenseTracker.API/          # Web API layer
│   ├── ExpenseTracker.Core/         # Domain models, DTOs, interfaces
│   ├── ExpenseTracker.Infrastructure/ # Data access, repositories, services
│   └── ExpenseTracker.Application/  # Business logic, validators
├── database/
│   ├── Schema/                      # SQL scripts for tables and indexes
│   └── StoredProcedures/            # SQL stored procedures
├── tests/
│   ├── ExpenseTracker.UnitTests/
│   └── ExpenseTracker.IntegrationTests/
└── docs/
    └── API.md                       # API documentation
```

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [SQL Server](https://www.microsoft.com/en-us/sql-server/sql-server-downloads) (or SQL Server Express)

## Getting Started

### 1. Clone the Repository

```bash
git clone https://github.com/yourusername/expense-tracker-api.git
cd expense-tracker-api/ExpenseTrackerAPI
```

### 2. Setup Database

Run the SQL scripts in order:

```bash
# Using SQL Server Management Studio or sqlcmd
sqlcmd -S localhost -i database/Schema/001_CreateTables.sql
sqlcmd -S localhost -i database/Schema/002_CreateIndexes.sql
sqlcmd -S localhost -i database/Schema/003_SeedData.sql

# Stored Procedures
sqlcmd -S localhost -i database/StoredProcedures/Transactions/sp_Transactions.sql
sqlcmd -S localhost -i database/StoredProcedures/Budgets/sp_Budgets.sql
sqlcmd -S localhost -i database/StoredProcedures/Reports/sp_Reports.sql
```

### 3. Configure Connection String

Update `src/ExpenseTracker.API/appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=ExpenseTrackerDB;Trusted_Connection=True;TrustServerCertificate=True;"
  }
}
```

### 4. Run the Application

```bash
cd src/ExpenseTracker.API
dotnet run
```

The API will be available at:
- HTTP: http://localhost:5000
- HTTPS: https://localhost:5001
- Swagger UI: https://localhost:5001

### 5. Run Tests

```bash
# Unit Tests
dotnet test tests/ExpenseTracker.UnitTests

# Integration Tests
dotnet test tests/ExpenseTracker.IntegrationTests
```

## API Endpoints

### Authentication
| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | /api/auth/register | Register new user |
| POST | /api/auth/login | Login |
| POST | /api/auth/refresh-token | Refresh access token |
| POST | /api/auth/logout | Logout |
| GET | /api/auth/profile | Get user profile |
| PUT | /api/auth/profile | Update profile |
| POST | /api/auth/change-password | Change password |

### Transactions
| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | /api/transactions | List transactions |
| GET | /api/transactions/{id} | Get transaction |
| POST | /api/transactions | Create transaction |
| PUT | /api/transactions/{id} | Update transaction |
| DELETE | /api/transactions/{id} | Delete transaction |
| GET | /api/transactions/summary | Get summary |

### Budgets
| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | /api/budgets | List budgets |
| GET | /api/budgets/{id} | Get budget |
| GET | /api/budgets/{id}/progress | Get budget progress |
| POST | /api/budgets | Create budget |
| PUT | /api/budgets/{id} | Update budget |
| DELETE | /api/budgets/{id} | Delete budget |
| GET | /api/budgets/alerts | Get budget alerts |

### Reports
| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | /api/reports/dashboard | Dashboard summary |
| GET | /api/reports/income-expense | Income vs expense report |
| GET | /api/reports/category-analysis | Category breakdown |
| GET | /api/reports/spending-trends | Spending trends |
| GET | /api/reports/payee-analysis | Payee analysis |
| GET | /api/reports/export/transactions | Export to CSV |

For complete API documentation, see [docs/API.md](docs/API.md).

## Configuration

### Environment Variables

| Variable | Description | Default |
|----------|-------------|---------|
| Jwt:SecretKey | JWT signing key | Required |
| Jwt:Issuer | JWT issuer | ExpenseTrackerAPI |
| Jwt:Audience | JWT audience | ExpenseTrackerClient |
| Jwt:AccessTokenExpiryMinutes | Access token expiry | 60 |
| Jwt:RefreshTokenExpiryDays | Refresh token expiry | 7 |

### Security Considerations

1. Change the default JWT secret key in production
2. Use HTTPS in production
3. Configure CORS appropriately for your frontend
4. Enable rate limiting for production deployment

## Architecture

This project follows Clean Architecture principles:

- **Core Layer**: Contains domain entities, DTOs, and interfaces
- **Infrastructure Layer**: Implements data access, repositories, and external services
- **Application Layer**: Contains business logic and validators
- **API Layer**: Handles HTTP requests/responses, authentication, and middleware

## License

MIT License - see LICENSE file for details.

## Contributing

1. Fork the repository
2. Create a feature branch
3. Commit your changes
4. Push to the branch
5. Create a Pull Request
