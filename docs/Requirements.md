```
# FoodExpense Management — Software Requirements & Development Blueprint
```

```
**Document status:** Requirements baseline — Version 1.0
**Application:** Single-group daily expense and contribution management system
```

```
**Currency:** PKR (Rs.)
```

```
**Backend:** .NET 10 Web API, C#, EF Core 10, SQL Server
**Frontend:** Next.js, React, TypeScript, Material UI
**Architecture:** Simple Clean Architecture, separate frontend and backend
```

```
# 1. Project Overview
```

```
FoodExpense Management is a web application for managing shared daily expenses
among members of one group.
```

```
The application will replace the current manual Excel-based accounting process.
```

```
It will allow authorized users to:
```

- `Record daily expenses.` 

- `Mark holidays.` 

- `Record individual member contributions.` 

- `Manage member share weights.` 

- `Record special accounting adjustments.` 

- `Automatically calculate each member's share and balance.` 

- `Review and close accounting periods.` 

- `View historical reports and audit history.` 

```
The application is intentionally limited to one group. It is not a multi-tenant
SaaS platform.
```

# `## 1.1 Project goals` 

`1. Replace manual calculations in Excel.` 

`2. Maintain accurate records of expenses and contributions.` 

`3. Automatically calculate weighted member shares.` 

`4. Keep historical accounting records unchanged.` 

`5. Provide role-based access.` 

`6. Make period-wise reporting straightforward.` 

`7. Keep the application simple and maintainable.` 

```
## 1.2 Out of scope
```

```
Do not implement:
```

- `Multiple groups or organizations.` 

- `Bank integrations.` 

- `Easypaisa, JazzCash or other payment integrations.` 

- `Payment gateways.` 

- `Cash or bank account management.` 

- `Separate advance management module.` 

- `Attendance-based deductions.` 

- `Complex accounting ledgers.` 

- `Mobile applications.` 

- `Microservices, event sourcing or CQRS.` 

```
Money is paid manually outside the application. The system only records the
amounts.
```

```
# 2. Confirmed Business Requirements
```

```
## 2.1 Group and members
```

- `There is one group.` 

- `There are currently 9 active members.` 

- `Ali Ammar is a former member and must not be included in the current activemember settlement.` 

- `Former members may remain in the system for historical reference.` 

- `Members and login users must be separate entities.` 

- `A member does not necessarily need a login account.` 

```
## 2.2 Member share weights
```

```
Current share configuration:
```

- `| Share type | Members | Weight per member | Total units | |---|---:|---:|---:|` 

```
| Full share | 7 | 1.0 | 7.0 |
| Half share | 2 | 0.5 | 1.0 |
| **Total** | **9** | | **8.0** |
```

```
Share weights must be configurable for future accounting periods.
```

```
A share change in a future period must not modify previously closed periods.
```

```
Holidays do not reduce a member's assigned share. A member's monthly share
remains based on the period's configured weight.
```

```
## 2.3 Accounting periods
```

```
Admin manually creates every accounting period.
```

```
Example:
```

```
| Period | Start date | End date |
|---|---|---|
| October–November | 2 October 2026 | 3 November 2026 |
| November–December | 3 November 2026 | 3 December 2026 |
| December–January | 3 December 2026 | 3 January 2027 |
```

```
The application will use the following date convention to avoid overlapping
periods:
```

- `Start date is inclusive.` 

- `End date is exclusive.` 

- `An expense dated on the next period's start date belongs to the next period.` 

```
For example, 2 October–3 November covers 2 October through 2 November. If 3
November must be included, the end boundary should be 4 November.
```

```
The period must have one of these statuses:
```

- `Draft` 

- `Open` 

- `Closed` 

```
Only one period should be open at a time unless a deliberate future requirement
changes this rule.
```

```
Closed periods cannot be edited through normal entry screens.
```

```
## 2.4 Daily expenses
```

- `Admin and Treasurer can create expense entries.` 

- `Multiple expense entries are allowed on the same date.` 

- `Each entry contains date, amount, description and creator.` 

- `Expense amount must be greater than zero.` 

- `Expenses must belong to an accounting period.` 

- `Expenses cannot be added to a closed period.` 

- `Editing or deleting financial entries must be audited.` 

```
Example:
```

```
| Date | Description | Amount |
|---|---|---:|
| 2 Oct | Breakfast | Rs. 500 |
| 2 Oct | Lunch | Rs. 1,200 |
```

```
| 3 Oct | Grocery | Rs. 2,000 |
```

# `## 2.5 Holidays` 

```
- The application should allow Admin/Treasurer to mark a date as a holiday.
```

```
- A holiday does not reduce any member's share.
```

```
- No attendance or absence calculation is required.
```

```
- Holiday records are for informational purposes and reporting only.
```

# `## 2.6 Member contributions` 

```
Use multiple contribution entries per member per accounting period.
```

```
Example:
```

```
| Member | Date | Amount |
|---|---|---:|
| Faisal | 5 Oct | Rs. 1,000 |
| Faisal | 15 Oct | Rs. 500 |
| Faisal | 25 Oct | Rs. 300 |
```

```
The system automatically calculates Faisal's total contribution as Rs. 1,800.
```

```
Each contribution should have:
```

```
- Member
- Accounting period
- Contribution date
```

```
- Amount
- Optional remarks
- Created by
- Created date/time
```

```
There is no payment-method field.
```

```
Contributions are not deducted from the shared expense pool. They are compared
against each member's calculated share to determine their balance.
```

```
## 2.7 Period adjustments
```

```
A simple Period Adjustments feature is required for exceptional accounting
events.
```

```
Example: Ali Ammar left the company during a period and had already contributed
Rs. 1,000.
```

```
He must not be treated as an active member or assigned a fixed share.
```

```
Instead, record:
```

```
- Period: Relevant accounting period
- Type: Credit
```

- `Amount: Rs. 1,000` 

- `Description: Former member contribution — Ali Ammar` 

```
Adjustment rules:
```

- `Credit reduces the shared expense pool.` 

- `Debit increases the shared expense pool.` 

- `Adjustments belong to an accounting period.` 

- `Every adjustment must have a description.` 

- `Adjustments must be included in audit history.` 

- `No separate advance-management module is required.` 

# `## 2.8 Member visibility` 

# `**Admin**` 

- `Full application access.` 

- `Manage users and roles.` 

- `Manage members and share rules.` 

- `Manage periods.` 

- `Review accounting.` 

- `Close periods.` 

- `View audit logs.` 

# `**Treasurer**` 

- `Record and manage daily expenses.` 

- `Mark holidays.` 

- `Record member contributions.` 

- `Record period adjustments.` 

- `View overall accounting and reports.` 

- `Cannot manage users or roles.` 

- `Cannot close a period unless explicitly authorized in a future change.` 

# `**Member**` 

- `Read-only access.` 

- `Can view their own contributions.` 

- `Can view their own share and balance.` 

- `Cannot view other members' contributions or balances.` 

- `Cannot create or edit financial entries.` 

```
All permissions must be enforced by the backend API, not merely by hiding
frontend buttons.
```

```
# 3. Accounting Rules and Formulas
```

```
## 3.1 Total expenses
```

```
`TotalExpenses = Sum of all expense entries in the period`
```

```
## 3.2 Net shared expense
```

```
`NetSharedExpense = TotalExpenses - TotalCredits + TotalDebits`
```

```
Credits reduce the amount shared among active members. Debits increase it.
```

```
## 3.3 Total share units
```

```
`TotalShareUnits = Sum of active period member weights`
```

```
Current example:
```

```
`7 × 1 + 2 × 0.5 = 8 units`
```

```
## 3.4 Base share value
```

```
`BaseShareValue = NetSharedExpense / TotalShareUnits`
```

```
## 3.5 Individual member share
```

```
`MemberShare = BaseShareValue × MemberShareWeight`
```

```
## 3.6 Member contribution total
```

```
`MemberContributionTotal = Sum of all contributions for that member in the
period`
```

```
## 3.7 Member balance
```

```
`MemberBalance = MemberContributionTotal - MemberShare`
```

```
Interpretation:
```

```
- Positive balance: member has contributed more than their share and should
receive the difference.
```

```
- Negative balance: member has contributed less than their share and owes the
difference.
```

```
- Zero balance: member's contribution exactly matches their share.
```

```
## 3.8 Verified historical example
```

```
The supplied Excel example contains:
```

```
| Description | Amount |
|---|---:|
```

```
| Total daily expenses | Rs. 18,210 |
```

```
| Ali Ammar former-member credit | Rs. 1,000 |
```

```
| Net shared expense | Rs. 17,210 |
```

```
| Active members | 9 |
```

```
| Total share units | 8 |
```

```
Calculated shares:
```

```
- Full share: Rs. 2,151.25
- Half share: Rs. 1,075.625 before rounding.
```

```
Active members' contributions total Rs. 17,210.
```

```
The application must use decimal arithmetic and round final allocations to two
decimal places. It must distribute any rounding remainder deterministically so
that:
```

```
`Sum of all allocated member shares = NetSharedExpense`
```

```
For this example, the two half-share allocations can be Rs. 1,075.63 and Rs.
1,075.62. The assignment must be deterministic, based on the fractional
remainder and a stable tie-breaker such as MemberId.
```

```
Never use `float` or `double` for money calculations.
```

```
# 4. Application Architecture
```

```
Use a simple Clean Architecture solution.
```

```
## 4.1 Backend solution structure
```

```
```text
FoodExpenseManagement/
│
├── FoodExpenseManagement.Domain/
│   ├── Entities/
│   ├── Enums/
│   └── Common/
│
├── FoodExpenseManagement.Application/
│   ├── Interfaces/
│   ├── DTOs/
│   ├── Services/
│   ├── Validators/
│   └── Common/
│
├── FoodExpenseManagement.Infrastructure/
│   ├── Data/
│   ├── Configurations/
│   ├── Repositories/
│   ├── Services/
│   └── Migrations/
│
└── FoodExpenseManagement.API/
    ├── Controllers/
    ├── Middleware/
    ├── Extensions/
    ├── Program.cs
    └── appsettings.json
```
```

```
Frontend is a separate Next.js application.
```

```
## 4.2 Layer responsibilities
```

```
**Domain**
- Core entities.
- Enums.
- Essential business rules.
- No dependency on EF Core, API or UI.
**Application**
- DTOs.
- Service interfaces.
- Business operations.
- Validation.
- Accounting calculation logic.
```

```
**Infrastructure**
- EF Core DbContext.
- SQL Server configuration.
- Repository implementations where useful.
- Password hashing and persistence implementations.
- Database migrations.
```

```
**API**
- Controllers.
- Authentication and authorization.
- Dependency injection.
- Middleware.
- Swagger/OpenAPI.
```

```
Do not introduce unnecessary repository abstractions for every EF Core
operation. Use a practical service-based structure with DbContext where
appropriate.
```

```
# 5. Database Design
```

```
Use SQL Server and EF Core 10.
```

```
Use `decimal(18,2)` for stored PKR amounts. Use higher precision decimal values
during share calculations and then apply the rounding algorithm before storing
final settlements.
```

```
## 5.1 Members
```

```
Stores group members.
```

```
| Column | Type | Notes |
|---|---|---|
| Id | int | Primary key |
| FullName | nvarchar(150) | Required |
| IsActive | bit | Current membership status |
| JoinedDate | date | Optional |
| LeftDate | date | Nullable |
| CreatedAt | datetime2 | Audit timestamp |
```

```
Former members remain available for historical reference.
```

```
## 5.2 Roles
Stores application roles.
```

```
| Column | Type |
|---|---|
| Id | int |
| Name | nvarchar(50) |
Initial roles: Admin, Treasurer, Member.
## 5.3 Users
Stores login accounts.
| Column | Type | Notes |
|---|---|---|
| Id | int | Primary key |
| MemberId | int | Nullable FK |
| UserName | nvarchar(100) | Unique |
| Email | nvarchar(150) | Optional/unique if supplied |
| PasswordHash | nvarchar(500) | Never store plain passwords |
| IsActive | bit | Account status |
| CreatedAt | datetime2 | |
```

```
A user can be linked to a member. Admin accounts do not necessarily need a
MemberId.
```

```
## 5.4 UserRoles
| Column | Type |
|---|---|
| UserId | int |
| RoleId | int |
Use a unique composite key on UserId and RoleId.
## 5.5 AccountingPeriods
```

```
| Column | Type |
|---|---|
| Id | int |
| Name | nvarchar(150) |
| StartDate | date |
| EndDate | date |
| Status | tinyint |
| CreatedBy | int |
| CreatedAt | datetime2 |
| ClosedBy | int nullable |
| ClosedAt | datetime2 nullable |
```

```
Validate that StartDate is earlier than EndDate and that periods do not overlap.
```

```
## 5.6 PeriodMemberShares
```

```
Stores a snapshot of each member's share rule for a period.
```

```
| Column | Type |
|---|---|
| Id | int |
| PeriodId | int |
| MemberId | int |
| ShareWeight | decimal(8,3) |
| CreatedAt | datetime2 |
```

```
Unique constraint: PeriodId + MemberId.
```

```
When a period is created, copy the current active members and their configured
weights into this table. Later changes to membership or share rules must not
silently change historical periods.
```

```
## 5.7 DailyExpenses
| Column | Type |
|---|---|
| Id | bigint |
| PeriodId | int |
| ExpenseDate | date |
| Description | nvarchar(250) |
| Amount | decimal(18,2) |
| CreatedBy | int |
| CreatedAt | datetime2 |
| UpdatedAt | datetime2 nullable |
```

```
Multiple expenses per day are allowed.
```

```
## 5.8 Holidays
| Column | Type |
|---|---|
| Id | int |
| PeriodId | int |
| HolidayDate | date |
| Description | nvarchar(250) nullable |
| CreatedBy | int |
| CreatedAt | datetime2 |
```

```
A date must not have duplicate holiday entries in the same period.
```

```
## 5.9 MemberContributions
| Column | Type |
```

```
|---|---|
| Id | bigint |
| PeriodId | int |
| MemberId | int |
| ContributionDate | date |
| Amount | decimal(18,2) |
| Remarks | nvarchar(250) nullable |
| CreatedBy | int |
| CreatedAt | datetime2 |
| UpdatedAt | datetime2 nullable |
```

```
Allow multiple entries per member per period.
## 5.10 PeriodAdjustments
| Column | Type |
|---|---|
| Id | bigint |
| PeriodId | int |
| AdjustmentType | tinyint |
| Amount | decimal(18,2) |
| Description | nvarchar(300) |
| CreatedBy | int |
| CreatedAt | datetime2 |
```

```
AdjustmentType:
- Credit
- Debit
```

```
The description can identify a former member or explain another special
accounting event.
```

```
## 5.11 MemberSettlements
```

```
Stores calculated period settlement snapshots.
```

```
| Column | Type |
|---|---|
| Id | bigint |
| PeriodId | int |
| MemberId | int |
| ShareWeight | decimal(8,3) |
| ShareAmount | decimal(18,2) |
| ContributionTotal | decimal(18,2) |
| Balance | decimal(18,2) |
| CalculatedAt | datetime2 |
```

```
Unique constraint: PeriodId + MemberId.
```

```
Recalculate the settlement when an authorized user requests it while the period
is open. Save a final snapshot when the period is closed.
```

```
## 5.12 AuditLogs
| Column | Type |
|---|---|
| Id | bigint |
| UserId | int |
| EntityName | nvarchar(100) |
| EntityId | nvarchar(100) |
| Action | nvarchar(50) |
| OldValues | nvarchar(max) nullable |
| NewValues | nvarchar(max) nullable |
| CreatedAt | datetime2 |
```

```
Record important create, update, delete, close and correction operations.
```

```
# 6. API Design
```

```
Use REST APIs with DTOs. Do not expose EF entities directly.
```

```
All endpoints should use consistent response and error formats.
```

```
## 6.1 Authentication
```

```
```http
POST /api/auth/login
POST /api/auth/refresh
POST /api/auth/logout
GET  /api/auth/me
```
```

```
## 6.2 Members
```

```
```http
GET    /api/members
GET    /api/members/{id}
POST   /api/members
PUT    /api/members/{id}
PATCH  /api/members/{id}/status
```
```

```
Admin only for member management.
```

```
## 6.3 Users
```

```
```http
GET    /api/users
GET    /api/users/{id}
POST   /api/users
PUT    /api/users/{id}
PATCH  /api/users/{id}/status
```
```

```
Admin only.
```

```
## 6.4 Accounting periods
```http
GET  /api/periods
GET  /api/periods/{id}
POST /api/periods
PUT  /api/periods/{id}
POST /api/periods/{id}/close
GET  /api/periods/{id}/summary
GET  /api/periods/{id}/settlement
POST /api/periods/{id}/recalculate
```
```

```
Only Admin can create and close periods.
```

```
Period creation must snapshot active members and their current share weights.
## 6.5 Share rules
```

```
```http
```

```
GET /api/periods/{periodId}/shares
PUT /api/periods/{periodId}/shares
```
```

```
Admin can manage weights for an open period. Validate that weights are non-
negative and total share units are greater than zero.
```

```
## 6.6 Daily expenses
```http
GET    /api/expenses
GET    /api/expenses/{id}
POST   /api/expenses
PUT    /api/expenses/{id}
DELETE /api/expenses/{id}
```
```

```
Admin and Treasurer.
Filters should include periodId and date.
## 6.7 Holidays
```http
GET    /api/holidays
POST   /api/holidays
DELETE /api/holidays/{id}
```
Admin and Treasurer.
## 6.8 Contributions
```http
GET    /api/contributions
GET    /api/contributions/{id}
POST   /api/contributions
PUT    /api/contributions/{id}
DELETE /api/contributions/{id}
```
```

```
Admin and Treasurer.
```

```
A member's own contribution history must be available through a member-scoped
endpoint or a securely filtered endpoint.
```

```
## 6.9 Adjustments
```http
GET    /api/period-adjustments
POST   /api/period-adjustments
PUT    /api/period-adjustments/{id}
DELETE /api/period-adjustments/{id}
```
```

```
Admin and Treasurer.
## 6.10 Reports
```http
GET /api/reports/period/{periodId}
GET /api/reports/member/{memberId}
GET /api/reports/period/{periodId}/export
```
```

```
The member report endpoint must enforce own-member visibility for ordinary
Member users.
```

```
# 7. Frontend Requirements
```

```
Use Next.js App Router, React, TypeScript and Material UI.
```

```
Build a responsive web application. Desktop is the primary experience, but the
interface should also work on mobile screens.
```

```
## 7.1 Main screens
```

```
### Login
- Username/email
- Password
- Login validation
- Clear error messages
```

```
### Dashboard
Admin/Treasurer dashboard:
- Current open period
- Total expenses
- Total contributions
- Net shared expense
- Active member count
- Total share units
- Quick links to expenses, contributions and settlement
```

```
Member dashboard:
- Own contribution total
- Own calculated share
- Own balance
- Current period
- Own contribution history
```

```
### Members
- Member list
- Active/inactive status
- Member details
- Share weight management
```

```
### Accounting periods
- Period list
- Create period
- Start and end dates
- Status
- Period details
- Close period action
```

```
### Daily expenses
- Expense list
- Add/edit expense
- Date filter
- Period filter
- Daily totals
### Holidays
- Holiday list
- Mark holiday
- Remove holiday while period is open
```

# `### Contributions` 

- `Select member` 

- `Select date` 

- `Enter amount` 

- `Optional remarks` 

- `Contribution history - Automatically calculated member total` 

```
### Period adjustments
- Credit/debit selection
- Amount
- Description
- Adjustment history
```

```
### Settlement
Display:
```

```
| Member | Weight | Share | Contributions | Balance |
|---|---:|---:|---:|---:|
```

```
Admin and Treasurer can view all members. Members can only view their own
settlement.
```

# `### Reports` 

```
- Period summary
- Member-wise report
- Expense history
- Contribution history
```

- `Adjustments` 

- `Excel export` 

```
### Audit history
Admin only.
```

```
## 7.2 UI/UX expectations
```

- `Clean, modern Material UI design. - Consistent spacing, typography and colours.` 

- `Sidebar navigation on desktop.` 

- `Responsive navigation on mobile.` 

- `Data tables with pagination and sorting.` 

- `Search and filters where useful.` 

- `Confirmation before deleting or closing records.` 

- `Loading indicators and empty states.` 

- `Clear validation messages.` 

- `Currency formatted as PKR/Rs.` 

- `Positive and negative balances visually distinguishable.` 

- `Do not overload the dashboard with unnecessary charts.` 

```
# 8. Period Workflow
```

`1. Admin creates a new accounting period.` 

`2. Admin selects Start Date and End Date.` 

`3. System snapshots active members and their current share weights.` 

`4. Admin/Treasurer records daily expenses.` 

`5. Admin/Treasurer marks holidays when needed.` 

`6. Admin/Treasurer records each member contribution separately.` 

`7. Admin/Treasurer records exceptional period adjustments.` 

`8. System calculates total expenses and net shared expense.` 

`9. System calculates each member's share.` 

`10. System totals member contributions.` 

`11. System calculates each member's balance.` 

`12. Admin/Treasurer reviews the settlement.` 

`13. Admin closes the period.` 

`14. System stores the final settlement snapshot and prevents normal changes.` 

```
A closed period must remain available for historical reports.
```

- `## 8.1 Closing and corrections` 

- `Only Admin can close a period.` 

- `The application must warn Admin if there are no active members or no valid share units.` 

- `The application must display the final totals before closing.` 

- `Closing should happen inside a database transaction.` 

- `A closed period is read-only.` 

- `Do not silently reopen or alter a closed period.` 

- `If a correction is necessary, use an explicitly authorized correction/reopen process with audit logging. This can be implemented as an Admin-only controlled operation in a later phase if needed.` 

- `# 9. Authentication and Security` 

```
Implement:
```

- `JWT access tokens.` 

- `Refresh tokens.` 

- `Password hashing using a trusted ASP.NET Core password-hashing mechanism.` 

- `Role-based authorization.` 

- `Member-level data filtering.` 

- `HTTPS in production.` 

- `Secrets stored outside source control.` 

- `Input validation.` 

- `SQL injection protection through EF Core parameterization.` 

- `Login rate limiting.` 

- `CORS restricted to the frontend origin.` 

- `Audit logs for financial changes.` 

- `No passwords or raw refresh tokens in logs.` 

```
Refresh tokens should be stored securely and hashed in the database. Never store
plain-text passwords.
```

```
Do not rely on frontend authorization. Every protected API must enforce
permissions on the server.
```

- `# 10. Validation and Business Safeguards` 

- `Amounts must be positive.` 

- `Dates must belong to the selected accounting period.` 

- `Contributions must reference valid members.` 

- `Share weights must be valid.` 

- `Periods must not overlap.` 

- `Period start date must be earlier than end date.` 

- `Closed periods cannot accept normal changes.` 

- `A member's historical share must not change when future share rules change.` 

- `A former member must not automatically be included in new periods.` 

- `A period cannot be calculated with zero total share units.` 

- `Rounding must preserve the exact net expense total.` 

- `Financial changes must be auditable.` 

- `Member users must never access other members' private financial information by changing an ID in an API request.` 

```
# 11. Testing Plan
```

```
## Unit tests
```

```
Test:
```

- `Total expense calculation.` 

- `Credit and debit adjustments.` 

- `Share-unit calculation.` 

- `Full-share and half-share calculation.` 

- `Currency rounding.` 

- `Remainder distribution.` 

- `Contribution aggregation. - Positive, negative and zero balances. - Period date validation.` 

- `Closed-period restrictions.` 

# `## Integration tests` 

```
Test:
```

- `Login and refresh.` 

- `Role authorization. - Member data isolation. - Creating expenses.` 

- `Creating contributions.` 

- `Creating adjustments.` 

- `Creating periods.` 

- `Calculating settlement.` 

- `Closing periods.` 

- `Preventing updates to closed periods.` 

# `## Manual UI tests` 

```
Test:
```

- `Admin workflow.` 

- `Treasurer workflow.` 

- `Member own-only dashboard.` 

- `Mobile layout.` 

- `Empty states.` 

- `Validation messages.` 

- `Excel export.` 

- `Historical period access.` 

```
Use the supplied Excel example as a calculation test case:
```

- `Expenses: Rs. 18,210.` 

- `Former-member credit: Rs. 1,000.` 

- `Net shared expense: Rs. 17,210.` 

- `Total share units: 8.` 

- `Active members: 9.` 

- `Full share: Rs. 2,151.25.` 

- `Half share: Rs. 1,075.625 before rounding.` 

- `Active member contributions: Rs. 17,210.` 

```
The final rounded allocations must total exactly Rs. 17,210.
```

```
# 12. Deployment
```

```
Keep deployment straightforward.
```

```
Backend:
```

- `.NET 10 API.` 

- `SQL Server.` 

- `Environment-based connection string and secrets.` 

- `Swagger enabled in development; production exposure restricted appropriately.` 

```
Frontend:
```

- `Next.js production build.` 

- `Environment-based API URL.` 

- `HTTPS.` 

- `Proper production environment variables.` 

```
Do not add Docker Compose, Kubernetes or other infrastructure unless the project
actually requires it.
```

```
# 13. Recommended Implementation Phases
```

```
Claude must implement the project phase by phase. Do not ask it to generate the
entire application in one uncontrolled operation.
```

```
**Phase 1 — Project foundation**
```

- `Inspect existing repositories.` 

- `Set up backend solution.` 

- `Set up Next.js frontend.` 

- `Configure SQL Server and EF Core.` 

- `Create initial entities and migrations.` 

- `Confirm both applications build.` 

- `**Phase 2 — Authentication and authorization**` 

- `Login.` 

- `JWT access token.` 

- `Refresh token.` 

- `Roles.` 

- `Member-to-user mapping.` 

- `API permission checks.` 

```
**Phase 3 — Members and periods**
```

- `Member management.` 

- `Accounting period management.` 

- `Period creation and date validation.` 

- `Share-weight snapshots.` 

- `**Phase 4 — Financial entries**` 

- `Daily expenses.` 

- `Holidays.` 

- `Multiple member contributions.` 

- `Period adjustments.` 

- `**Phase 5 — Accounting engine**` 

- `Expense aggregation.` 

- `Adjustment calculations.` 

- `Weighted share calculations.` 

- `Rounding and remainder distribution.` 

- `Member balances.` 

- `Settlement snapshots.` 

```
**Phase 6 — Frontend**
```

- `Dashboard.` 

- `Members.` 

- `Periods.` 

- `Expenses.` 

- `Contributions.` 

- `Holidays.` 

```
- Adjustments.
```

```
- Settlement.
```

```
**Phase 7 — Reports and audit**
- Period reports.
- Member reports.
- Excel export.
- Audit history.
```

```
**Phase 8 — Testing and deployment**
- Unit tests.
- Integration tests.
- UI checks.
- Production configuration.
- Deployment verification.
```

```
Each phase must be tested and reviewed before moving to the next phase.
```

```
# 14. Claude Master Prompt
```

```
Use this as the main instruction when asking Claude to work on the project:
```

```
You are a senior full-stack software engineer. You are working on a project
called FoodExpense Management.
```

```
Your task is to implement the application according to the approved requirements
in this document.
```

```
## Mandatory technology stack
```

```
Backend:
```

```
- .NET 10 Web API
- C#
- Entity Framework Core 10
- SQL Server
- JWT authentication
- Swagger/OpenAPI
```

```
Frontend:
```

```
- Next.js App Router
- React
- TypeScript
- Material UI
Architecture:
```

```
- Simple Clean Architecture.
- Separate frontend and backend.
- Maintainable, understandable code.
```

```
- No unnecessary abstractions.
```

```
## Critical instructions
```

`1. Before writing code, inspect the existing project structure, files, dependencies and current implementation.` 

```
2. Do not overwrite or remove working code without a clear reason.
```

```
3. Do not invent business rules.
```

`4. Follow the accounting formulas and membership rules exactly.` 

```
5. Keep Ali Ammar as a former-member historical reference. His Rs. 1,000 is a
one-time period credit adjustment, not an active-member contribution or fixed
```

```
share.
```

`6. There are 9 active members and 8 total share units in the supplied example.` 

`7. Contributions must support multiple dated entries per member per period.` 

`8. Multiple expenses per day must be supported.` 

`9. Holidays do not reduce member shares.` 

`10. Period dates are manually selected by Admin.` 

`11. Members can only see their own financial information.` 

`12. Admin and Treasurer can see overall accounting.` 

`13. All API authorization must be enforced on the backend.` 

`14. Never use floating-point types for money.` 

`15. Make rounding deterministic and ensure allocated shares add up exactly to net shared expense.` 

`16. Closed periods must not be modified through normal operations.` 

`17. All important financial changes must be auditable.` 

`18. Do not add payment gateways, payment methods, bank integrations, attendance deductions, multi-group support, microservices, CQRS or event sourcing.` 

`19. Do not create unnecessary features just because they are common in accounting applications.` 

`20. Use clear names and straightforward code that a .NET developer can maintain.` 

# `## Implementation procedure` 

```
Work one phase at a time.
```

```
For each phase:
```

`1. Inspect the existing code.` 

`2. Explain the planned changes briefly.` 

`3. Implement the changes.` 

`4. Build the backend and frontend as applicable.` 

`5. Run relevant tests.` 

`6. Fix compilation errors and test failures.` 

`7. Summarize the files changed and functionality completed.` 

`8. Identify any genuinely unresolved requirement before proceeding.` 

```
Do not silently skip a requirement. Do not change approved business rules
without asking.
```

```
Start with Phase 1 only. Do not implement all phases at once.
```

# `# 15. Final Requirement Baseline` 

```
The following points are considered approved:
```

- `Single group.` 

- `9 active members.` 

- `7 full shares and 2 half shares.` 

- `8 total share units.` 

- `Manual accounting period dates.` 

- `Multiple expenses per day.` 

- `Holiday records without share deductions.` 

- `Multiple dated contribution entries per member.` 

- `Automatic contribution totals.` 

- `Former-member credit/debit adjustments.` 

- `Ali Ammar's Rs. 1,000 recorded as a one-time credit adjustment.` 

- `Automatic weighted share calculation.` 

- `Automatic member balance calculation.` 

- `Admin, Treasurer and Member roles.` 

- `Members can see only their own financial details.` 

- `Manual payments outside the application.` 

- `Period-wise settlement and reports. - Audit history.` 

- `Excel export.` 

- `Responsive web application.` 

- `.NET 10, Next.js, TypeScript, SQL Server and Material UI.` 

```
**Development principle:** Build only what the group needs. Keep the accounting
correct, the code understandable, and the application easy to maintain.
```

