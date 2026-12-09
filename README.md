# FoodExpenseManagement

A group-based food expense management and accounting system built to simplify daily expense tracking, member contributions, share calculations, settlements, and financial reporting.

The application is designed for a single group where members may have different sharing weights, such as full-share (1.0) and half-share (0.5).

## Project Overview

FoodExpenseManagement provides a centralized platform to manage group food expenses and maintain transparent financial records.

It supports:
- Daily food expense recording.
- Member management and share weights.
- Custom accounting periods.
- Member contributions with multiple entries.
- Holiday management.
- Credit and debit adjustments.
- Automated expense distribution.
- Member balances and settlements.
- Financial reports and Excel exports.
- Role-based access control.

## Technology Stack

### Backend
- ASP.NET Core Web API
- .NET 10
- Entity Framework Core
- SQL Server
- JWT Authentication
- Clean Architecture

### Frontend
- Next.js 16
- React
- TypeScript

## Project Structure

```text
FoodExpenseManagement/
│
├── backend/
│   ├── FoodExpenseManagement.API/
│   ├── FoodExpenseManagement.Application/
│   ├── FoodExpenseManagement.Domain/
│   ├── FoodExpenseManagement.Infrastructure/
│   ├── FoodExpenseManagement.AdminBootstrap/
│   └── FoodExpenseManagement.slnx
│
├── database/
│   └── SQL scripts
│
├── frontend/
│   └── food-expense-management-web/
│
└── README.md
```

### Architecture

The backend follows Clean Architecture principles:

- **API:** HTTP endpoints, authentication, authorization, and application entry point.
- **Application:** Business use cases, DTOs, service interfaces, and application contracts.
- **Domain:** Core entities, business rules, and domain models.
- **Infrastructure:** EF Core persistence, database configurations, and service implementations.
- **AdminBootstrap:** Utility for creating the initial administrator account.
- **Database:** Manually managed SQL Server schema and database scripts.
- **Frontend:** Next.js web application.

## User Roles

The application supports three roles:

| Role | Responsibilities |
|---|---|
| Admin | Full system access, user/member management, and accounting period management. |
| Treasurer | Manage expenses, contributions, holidays, adjustments, settlements, and accounting operations. |
| Member | View personal contributions, expenses, and account balance. |

## Accounting Rules

### Share Weights

Each active member has a share weight:

- Full share: `1.0`
- Half share: `0.5`

For example, seven full-share members and two half-share members represent eight total share units.

### Expense Calculation

The accounting calculation follows these rules:

```text
TotalExpenses = Sum of all daily expenses

NetSharedExpense =
    TotalExpenses - TotalCredits + TotalDebits

TotalShareUnits =
    Sum of active member share weights

BaseShareValue =
    NetSharedExpense / TotalShareUnits

MemberShare =
    BaseShareValue * MemberShareWeight

MemberBalance =
    TotalContributions - MemberShare
```

Balance interpretation:

- Positive balance: Member has an amount receivable.
- Negative balance: Member has an amount payable.
- Zero balance: Member account is settled.

The system uses decimal arithmetic and deterministic rounding for financial calculations.

### Accounting Periods

- Accounting periods support custom start and end dates.
- Periods have Draft, Open, and Closed states.
- Member share weights are snapshotted for each period.
- Closed periods are locked against further modifications.
- Historical accounting remains independent of future member changes.

### Holidays

Holidays do not reduce member shares.

### Contributions

Members can have multiple contribution entries within an accounting period. Each entry maintains its own date and amount.

## Database

The application uses Microsoft SQL Server.

Database schema and setup scripts are maintained separately in the `database` directory.

Database schema changes are managed through SQL scripts rather than automatic EF Core migrations.

## Configuration

The backend requires configuration for:

- SQL Server connection string.
- JWT issuer and audience.
- JWT signing key.
- Token expiration settings.

Sensitive configuration values must be provided through User Secrets or environment variables.

Do not commit passwords, connection strings containing credentials, JWT signing keys, or other secrets.

## Running the Project

### Backend

1. Open `backend/FoodExpenseManagement.slnx` in Visual Studio.
2. Configure the required database connection string.
3. Configure JWT settings.
4. Ensure the SQL Server database schema is initialized using the provided SQL scripts.
5. Set `FoodExpenseManagement.API` as the startup project.
6. Run the API and access Swagger.

### Frontend

1. Navigate to `frontend/food-expense-management-web`.
2. Install the required npm dependencies.
3. Configure the backend API base URL.
4. Start the Next.js development server.

## Development Notes

- Keep existing architecture and naming conventions consistent.
- Preserve existing business rules when implementing new features.
- Use decimal types for financial calculations.
- Do not introduce automatic database migrations or `EnsureCreated`.
- Database changes should be handled through SQL scripts.
- Maintain backward compatibility where practical.
- Do not expose sensitive configuration values.

## Repository

GitHub: https://github.com/faisalmanzoordev/FoodExpenseManagement

## Project Status

The backend includes authentication, authorization, user and member management, accounting periods, daily expenses, contributions, holidays, adjustments, accounting calculations, settlements, reports, Excel exports, and dashboard APIs.

Frontend development and integration are maintained separately.
