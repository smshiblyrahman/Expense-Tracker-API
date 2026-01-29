# Expense Tracker API Documentation

## Base URL
```
https://localhost:5001/api
```

## Authentication

All endpoints (except auth endpoints) require JWT Bearer token authentication.

### Headers
```
Authorization: Bearer <access_token>
```

## Endpoints

### Authentication

#### Register
```http
POST /auth/register
```

**Request Body:**
```json
{
  "email": "user@example.com",
  "password": "SecurePassword123!",
  "confirmPassword": "SecurePassword123!",
  "firstName": "John",
  "lastName": "Doe",
  "currency": "USD",
  "timeZone": "America/New_York"
}
```

**Response:** `201 Created`
```json
{
  "success": true,
  "message": "Registration successful",
  "data": {
    "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "email": "user@example.com",
    "firstName": "John",
    "lastName": "Doe",
    "accessToken": "eyJhbGciOiJIUzI1NiIs...",
    "refreshToken": "dGhpcyBpcyBhIHJlZnJlc2g...",
    "expiresAt": "2024-01-15T12:00:00Z"
  }
}
```

#### Login
```http
POST /auth/login
```

**Request Body:**
```json
{
  "email": "user@example.com",
  "password": "SecurePassword123!",
  "rememberMe": false
}
```

#### Refresh Token
```http
POST /auth/refresh-token
```

**Request Body:**
```json
{
  "refreshToken": "your-refresh-token"
}
```

#### Logout
```http
POST /auth/logout
```
*Requires authentication*

#### Get Profile
```http
GET /auth/profile
```
*Requires authentication*

#### Update Profile
```http
PUT /auth/profile
```
*Requires authentication*

**Request Body:**
```json
{
  "firstName": "John",
  "lastName": "Doe",
  "phoneNumber": "+1234567890",
  "currency": "USD",
  "timeZone": "America/New_York"
}
```

---

### Transactions

#### List Transactions
```http
GET /transactions?pageNumber=1&pageSize=20&startDate=2024-01-01&endDate=2024-01-31
```

**Query Parameters:**
| Parameter | Type | Description |
|-----------|------|-------------|
| pageNumber | int | Page number (default: 1) |
| pageSize | int | Items per page (default: 20) |
| accountId | guid | Filter by account |
| categoryId | guid | Filter by category |
| type | int | 1=Income, 2=Expense, 3=Transfer |
| startDate | date | Start date filter |
| endDate | date | End date filter |
| minAmount | decimal | Minimum amount |
| maxAmount | decimal | Maximum amount |
| searchTerm | string | Search in description/payee |
| sortBy | string | Field to sort by (default: TransactionDate) |
| sortDirection | string | ASC or DESC (default: DESC) |

#### Get Transaction by ID
```http
GET /transactions/{id}
```

#### Create Transaction
```http
POST /transactions
```

**Request Body:**
```json
{
  "accountId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "categoryId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "type": 2,
  "amount": 50.00,
  "currency": "USD",
  "description": "Grocery shopping",
  "notes": "Weekly groceries",
  "transactionDate": "2024-01-15",
  "transactionTime": "14:30:00",
  "payee": "Supermarket",
  "location": "123 Main St",
  "tags": ["groceries", "weekly"]
}
```

#### Update Transaction
```http
PUT /transactions/{id}
```

#### Delete Transaction
```http
DELETE /transactions/{id}?reason=optional_reason
```

#### Get Transaction Summary
```http
GET /transactions/summary?startDate=2024-01-01&endDate=2024-01-31
```

**Response:**
```json
{
  "success": true,
  "data": {
    "totalIncome": 5000.00,
    "totalExpenses": 3000.00,
    "netAmount": 2000.00,
    "transactionCount": 45
  }
}
```

---

### Budgets

#### List Budgets
```http
GET /budgets?activeOnly=true&currentOnly=true
```

#### Get Budget by ID
```http
GET /budgets/{id}
```

#### Get Budget Progress
```http
GET /budgets/{id}/progress
```

**Response:**
```json
{
  "success": true,
  "data": {
    "budget": { ... },
    "dailyBreakdown": [
      { "date": "2024-01-01", "amount": 50.00 },
      { "date": "2024-01-02", "amount": 75.00 }
    ],
    "categoryBreakdown": [
      {
        "categoryId": "...",
        "categoryName": "Food",
        "totalSpent": 200.00,
        "transactionCount": 10
      }
    ]
  }
}
```

#### Create Budget
```http
POST /budgets
```

**Request Body:**
```json
{
  "categoryId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "name": "Food Budget",
  "amount": 500.00,
  "period": 3,
  "startDate": "2024-01-01",
  "endDate": "2024-01-31",
  "alertThreshold": 80,
  "alertEnabled": true,
  "rolloverEnabled": false,
  "color": "#FF9800",
  "notes": "Monthly food budget"
}
```

#### Update Budget
```http
PUT /budgets/{id}
```

#### Delete Budget
```http
DELETE /budgets/{id}
```

#### Get Budget Alerts
```http
GET /budgets/alerts
```

---

### Accounts

#### List Accounts
```http
GET /accounts?activeOnly=true
```

#### Get Account by ID
```http
GET /accounts/{id}
```

#### Create Account
```http
POST /accounts
```

**Request Body:**
```json
{
  "name": "Checking Account",
  "type": 2,
  "currency": "USD",
  "initialBalance": 1000.00,
  "creditLimit": null,
  "icon": "bank",
  "color": "#2196F3",
  "isIncludedInTotal": true
}
```

**Account Types:**
- 1: Cash
- 2: Bank
- 3: Credit Card
- 4: Investment
- 5: Loan

#### Update Account
```http
PUT /accounts/{id}
```

#### Delete Account
```http
DELETE /accounts/{id}
```

#### Get Total Balance
```http
GET /accounts/total-balance
```

---

### Categories

#### List Categories
```http
GET /categories?type=2&activeOnly=true
```

**Category Types:**
- 1: Income
- 2: Expense
- 3: Both

#### Get Category by ID
```http
GET /categories/{id}
```

#### Create Category
```http
POST /categories
```

**Request Body:**
```json
{
  "name": "Custom Category",
  "description": "My custom category",
  "icon": "star",
  "color": "#9C27B0",
  "type": 2,
  "parentCategoryId": null
}
```

#### Update Category
```http
PUT /categories/{id}
```

#### Delete Category
```http
DELETE /categories/{id}
```

---

### Reports

#### Dashboard Summary
```http
GET /reports/dashboard?startDate=2024-01-01&endDate=2024-01-31
```

**Response:**
```json
{
  "success": true,
  "data": {
    "summary": {
      "totalIncome": 5000.00,
      "totalExpenses": 3000.00,
      "netSavings": 2000.00,
      "totalTransactions": 45,
      "savingsRate": 40.00
    },
    "accounts": [...],
    "topExpenseCategories": [...],
    "activeBudgets": [...],
    "recentTransactions": [...],
    "upcomingRecurring": [...]
  }
}
```

#### Income/Expense Report
```http
GET /reports/income-expense?startDate=2024-01-01&endDate=2024-12-31&groupBy=Month
```

**GroupBy Options:** Day, Week, Month, Year

#### Category Analysis
```http
GET /reports/category-analysis?startDate=2024-01-01&endDate=2024-01-31&transactionType=2
```

#### Spending Trends
```http
GET /reports/spending-trends?months=12
```

#### Payee Analysis
```http
GET /reports/payee-analysis?startDate=2024-01-01&endDate=2024-01-31&topN=10
```

#### Export Transactions (CSV)
```http
GET /reports/export/transactions?startDate=2024-01-01&endDate=2024-01-31
```

---

## Error Responses

All errors follow this format:
```json
{
  "statusCode": 400,
  "message": "Error description",
  "details": "Stack trace (development only)",
  "traceId": "abc123",
  "timestamp": "2024-01-15T12:00:00Z"
}
```

## Status Codes

| Code | Description |
|------|-------------|
| 200 | Success |
| 201 | Created |
| 400 | Bad Request |
| 401 | Unauthorized |
| 403 | Forbidden |
| 404 | Not Found |
| 500 | Internal Server Error |

## Health Check

```http
GET /health
```

Returns the health status of the API and database connection.
