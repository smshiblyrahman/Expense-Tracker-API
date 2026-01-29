using Dapper;
using ExpenseTracker.Core.DTOs.Reports;
using ExpenseTracker.Core.Interfaces;
using ExpenseTracker.Infrastructure.Data;

namespace ExpenseTracker.Infrastructure.Repositories;

public class ReportRepository : IReportRepository
{
    private readonly IStoredProcedureExecutor _spExecutor;

    public ReportRepository(IStoredProcedureExecutor spExecutor)
    {
        _spExecutor = spExecutor;
    }

    public async Task<DashboardSummary> GetDashboardSummaryAsync(
        Guid userId, DateOnly? startDate = null, DateOnly? endDate = null)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@UserId", userId);
        parameters.Add("@StartDate", startDate?.ToDateTime(TimeOnly.MinValue));
        parameters.Add("@EndDate", endDate?.ToDateTime(TimeOnly.MaxValue));

        using var multi = await _spExecutor.QueryMultipleAsync("sp_GetDashboardSummary", parameters);

        var summary = await multi.ReadFirstAsync<IncomeExpenseSummary>();
        var accounts = (await multi.ReadAsync<AccountBalance>()).ToList();
        var topCategories = (await multi.ReadAsync<CategoryExpense>()).ToList();
        var budgets = (await multi.ReadAsync<BudgetStatus>()).ToList();
        var recentTransactions = (await multi.ReadAsync<RecentTransactionDb>()).ToList();
        var upcomingRecurring = (await multi.ReadAsync<UpcomingRecurringDb>()).ToList();

        return new DashboardSummary
        {
            Summary = summary,
            Accounts = accounts,
            TopExpenseCategories = topCategories,
            ActiveBudgets = budgets,
            RecentTransactions = recentTransactions.Select(t => new RecentTransaction
            {
                Id = t.Id,
                Type = t.Type,
                Amount = t.Amount,
                Description = t.Description,
                TransactionDate = DateOnly.FromDateTime(t.TransactionDate),
                CategoryName = t.CategoryName,
                CategoryIcon = t.CategoryIcon,
                CategoryColor = t.CategoryColor,
                AccountName = t.AccountName
            }).ToList(),
            UpcomingRecurring = upcomingRecurring.Select(r => new UpcomingRecurring
            {
                Id = r.Id,
                Type = r.Type,
                Amount = r.Amount,
                Description = r.Description,
                NextOccurrence = DateOnly.FromDateTime(r.NextOccurrence),
                CategoryName = r.CategoryName,
                AccountName = r.AccountName
            }).ToList()
        };
    }

    public async Task<IncomeExpenseReport> GetIncomeExpenseReportAsync(
        Guid userId, DateOnly startDate, DateOnly endDate, string groupBy = "Month")
    {
        var parameters = new
        {
            UserId = userId,
            StartDate = startDate.ToDateTime(TimeOnly.MinValue),
            EndDate = endDate.ToDateTime(TimeOnly.MaxValue),
            GroupBy = groupBy
        };

        var data = (await _spExecutor.QueryAsync<PeriodData>(
            "sp_GetIncomeExpenseReport", parameters)).ToList();

        return new IncomeExpenseReport
        {
            Data = data,
            TotalIncome = data.Sum(d => d.Income),
            TotalExpenses = data.Sum(d => d.Expenses),
            TotalNet = data.Sum(d => d.NetAmount)
        };
    }

    public async Task<CategoryAnalysis> GetCategoryAnalysisAsync(
        Guid userId, DateOnly startDate, DateOnly endDate, byte transactionType = 2)
    {
        var parameters = new
        {
            UserId = userId,
            StartDate = startDate.ToDateTime(TimeOnly.MinValue),
            EndDate = endDate.ToDateTime(TimeOnly.MaxValue),
            TransactionType = transactionType
        };

        using var multi = await _spExecutor.QueryMultipleAsync("sp_GetCategoryAnalysis", parameters);

        var categories = (await multi.ReadAsync<CategoryExpense>()).ToList();
        var trends = (await multi.ReadAsync<CategoryTrend>()).ToList();

        return new CategoryAnalysis
        {
            Categories = categories,
            Trends = trends,
            TotalAmount = categories.Sum(c => c.TotalAmount)
        };
    }

    public async Task<SpendingTrends> GetSpendingTrendsAsync(Guid userId, int months = 12)
    {
        var parameters = new { UserId = userId, Months = months };

        using var multi = await _spExecutor.QueryMultipleAsync("sp_GetSpendingTrends", parameters);

        var monthlyData = (await multi.ReadAsync<MonthlyTrend>()).ToList();
        var dayOfWeekData = (await multi.ReadAsync<DayOfWeekAnalysis>()).ToList();
        var averages = await multi.ReadFirstAsync<AverageMetrics>();

        return new SpendingTrends
        {
            MonthlyData = monthlyData,
            DayOfWeekData = dayOfWeekData,
            Averages = averages
        };
    }

    public async Task<PayeeAnalysis> GetPayeeAnalysisAsync(
        Guid userId, DateOnly startDate, DateOnly endDate, int topN = 10)
    {
        var parameters = new
        {
            UserId = userId,
            StartDate = startDate.ToDateTime(TimeOnly.MinValue),
            EndDate = endDate.ToDateTime(TimeOnly.MaxValue),
            TopN = topN
        };

        var payees = (await _spExecutor.QueryAsync<PayeeDataDb>(
            "sp_GetPayeeAnalysis", parameters)).ToList();

        return new PayeeAnalysis 
        { 
            Payees = payees.Select(p => new PayeeData
            {
                Payee = p.Payee,
                TransactionCount = p.TransactionCount,
                TotalAmount = p.TotalAmount,
                AverageAmount = p.AverageAmount,
                MinAmount = p.MinAmount,
                MaxAmount = p.MaxAmount,
                FirstTransaction = DateOnly.FromDateTime(p.FirstTransaction),
                LastTransaction = DateOnly.FromDateTime(p.LastTransaction)
            }).ToList()
        };
    }

    private class RecentTransactionDb
    {
        public Guid Id { get; set; }
        public byte Type { get; set; }
        public decimal Amount { get; set; }
        public string? Description { get; set; }
        public DateTime TransactionDate { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string? CategoryIcon { get; set; }
        public string? CategoryColor { get; set; }
        public string AccountName { get; set; } = string.Empty;
    }

    private class UpcomingRecurringDb
    {
        public Guid Id { get; set; }
        public byte Type { get; set; }
        public decimal Amount { get; set; }
        public string? Description { get; set; }
        public DateTime NextOccurrence { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string AccountName { get; set; } = string.Empty;
    }

    private class PayeeDataDb
    {
        public string Payee { get; set; } = string.Empty;
        public int TransactionCount { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal AverageAmount { get; set; }
        public decimal MinAmount { get; set; }
        public decimal MaxAmount { get; set; }
        public DateTime FirstTransaction { get; set; }
        public DateTime LastTransaction { get; set; }
    }
}
