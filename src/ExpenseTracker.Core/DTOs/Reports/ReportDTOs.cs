namespace ExpenseTracker.Core.DTOs.Reports;

public record DashboardSummary
{
    public IncomeExpenseSummary Summary { get; init; } = new();
    public List<AccountBalance> Accounts { get; init; } = new();
    public List<CategoryExpense> TopExpenseCategories { get; init; } = new();
    public List<BudgetStatus> ActiveBudgets { get; init; } = new();
    public List<RecentTransaction> RecentTransactions { get; init; } = new();
    public List<UpcomingRecurring> UpcomingRecurring { get; init; } = new();
}

public record IncomeExpenseSummary
{
    public decimal TotalIncome { get; init; }
    public decimal TotalExpenses { get; init; }
    public decimal NetSavings { get; init; }
    public int TotalTransactions { get; init; }
    public decimal SavingsRate => TotalIncome > 0 
        ? Math.Round((NetSavings / TotalIncome) * 100, 2) 
        : 0;
}

public record AccountBalance
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public byte Type { get; init; }
    public string Currency { get; init; } = "USD";
    public decimal CurrentBalance { get; init; }
    public string? Icon { get; init; }
    public string? Color { get; init; }
}

public record CategoryExpense
{
    public Guid CategoryId { get; init; }
    public string CategoryName { get; init; } = string.Empty;
    public string? CategoryColor { get; init; }
    public string? CategoryIcon { get; init; }
    public decimal TotalAmount { get; init; }
    public int TransactionCount { get; init; }
    public decimal Percentage { get; init; }
}

public record BudgetStatus
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public decimal Amount { get; init; }
    public decimal SpentAmount { get; init; }
    public decimal PercentUsed { get; init; }
    public decimal RemainingAmount { get; init; }
    public string? CategoryName { get; init; }
    public string? CategoryColor { get; init; }
}

public record RecentTransaction
{
    public Guid Id { get; init; }
    public byte Type { get; init; }
    public decimal Amount { get; init; }
    public string? Description { get; init; }
    public DateOnly TransactionDate { get; init; }
    public string CategoryName { get; init; } = string.Empty;
    public string? CategoryIcon { get; init; }
    public string? CategoryColor { get; init; }
    public string AccountName { get; init; } = string.Empty;
}

public record UpcomingRecurring
{
    public Guid Id { get; init; }
    public byte Type { get; init; }
    public decimal Amount { get; init; }
    public string? Description { get; init; }
    public DateOnly NextOccurrence { get; init; }
    public string CategoryName { get; init; } = string.Empty;
    public string AccountName { get; init; } = string.Empty;
}

public record IncomeExpenseReport
{
    public List<PeriodData> Data { get; init; } = new();
    public decimal TotalIncome { get; init; }
    public decimal TotalExpenses { get; init; }
    public decimal TotalNet { get; init; }
}

public record PeriodData
{
    public DateTime Period { get; init; }
    public string PeriodLabel { get; init; } = string.Empty;
    public string? PeriodName { get; init; }
    public decimal Income { get; init; }
    public decimal Expenses { get; init; }
    public decimal NetAmount { get; init; }
}

public record CategoryAnalysis
{
    public List<CategoryExpense> Categories { get; init; } = new();
    public List<CategoryTrend> Trends { get; init; } = new();
    public decimal TotalAmount { get; init; }
}

public record CategoryTrend
{
    public DateTime Month { get; init; }
    public string CategoryName { get; init; } = string.Empty;
    public string? CategoryColor { get; init; }
    public decimal Amount { get; init; }
}

public record SpendingTrends
{
    public List<MonthlyTrend> MonthlyData { get; init; } = new();
    public List<DayOfWeekAnalysis> DayOfWeekData { get; init; } = new();
    public AverageMetrics Averages { get; init; } = new();
}

public record MonthlyTrend
{
    public DateTime Month { get; init; }
    public string MonthName { get; init; } = string.Empty;
    public int Year { get; init; }
    public decimal Income { get; init; }
    public decimal Expenses { get; init; }
    public decimal Savings { get; init; }
    public int ExpenseTransactions { get; init; }
}

public record DayOfWeekAnalysis
{
    public int DayOfWeek { get; init; }
    public string DayName { get; init; } = string.Empty;
    public decimal AvgSpending { get; init; }
    public decimal TotalSpending { get; init; }
    public int TransactionCount { get; init; }
}

public record AverageMetrics
{
    public decimal AvgMonthlyIncome { get; init; }
    public decimal AvgMonthlyExpenses { get; init; }
    public decimal AvgMonthlySavings { get; init; }
    public decimal SavingsRate { get; init; }
}

public record PayeeAnalysis
{
    public List<PayeeData> Payees { get; init; } = new();
}

public record PayeeData
{
    public string Payee { get; init; } = string.Empty;
    public int TransactionCount { get; init; }
    public decimal TotalAmount { get; init; }
    public decimal AverageAmount { get; init; }
    public decimal MinAmount { get; init; }
    public decimal MaxAmount { get; init; }
    public DateOnly FirstTransaction { get; init; }
    public DateOnly LastTransaction { get; init; }
}

public record ReportFilter
{
    public DateOnly StartDate { get; init; }
    public DateOnly EndDate { get; init; }
    public string GroupBy { get; init; } = "Month";
    public Guid? CategoryId { get; init; }
    public Guid? AccountId { get; init; }
}
