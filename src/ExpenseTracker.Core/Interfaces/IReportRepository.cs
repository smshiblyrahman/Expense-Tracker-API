using ExpenseTracker.Core.DTOs.Reports;

namespace ExpenseTracker.Core.Interfaces;

public interface IReportRepository
{
    Task<DashboardSummary> GetDashboardSummaryAsync(Guid userId, DateOnly? startDate = null, DateOnly? endDate = null);
    Task<IncomeExpenseReport> GetIncomeExpenseReportAsync(Guid userId, DateOnly startDate, DateOnly endDate, string groupBy = "Month");
    Task<CategoryAnalysis> GetCategoryAnalysisAsync(Guid userId, DateOnly startDate, DateOnly endDate, byte transactionType = 2);
    Task<SpendingTrends> GetSpendingTrendsAsync(Guid userId, int months = 12);
    Task<PayeeAnalysis> GetPayeeAnalysisAsync(Guid userId, DateOnly startDate, DateOnly endDate, int topN = 10);
}
