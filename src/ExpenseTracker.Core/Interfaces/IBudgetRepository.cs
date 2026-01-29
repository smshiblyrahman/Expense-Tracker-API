using ExpenseTracker.Core.DTOs.Budgets;
using ExpenseTracker.Core.DTOs.Common;

namespace ExpenseTracker.Core.Interfaces;

public interface IBudgetRepository
{
    Task<BudgetResponse> CreateAsync(Guid userId, CreateBudgetRequest request);
    Task<BudgetResponse?> GetByIdAsync(Guid id, Guid userId);
    Task<PagedResult<BudgetResponse>> GetAllAsync(Guid userId, Guid? categoryId = null, bool activeOnly = true, bool currentOnly = false, int pageNumber = 1, int pageSize = 20);
    Task<BudgetResponse> UpdateAsync(Guid id, Guid userId, UpdateBudgetRequest request);
    Task<bool> DeleteAsync(Guid id, Guid userId);
    Task<BudgetProgress> GetProgressAsync(Guid id, Guid userId);
    Task<List<BudgetAlert>> CheckAlertsAsync(Guid? userId = null);
}

public record BudgetAlert
{
    public Guid BudgetId { get; init; }
    public Guid UserId { get; init; }
    public string BudgetName { get; init; } = string.Empty;
    public decimal Amount { get; init; }
    public decimal SpentAmount { get; init; }
    public decimal AlertThreshold { get; init; }
    public decimal PercentUsed { get; init; }
    public decimal RemainingAmount { get; init; }
    public string? CategoryName { get; init; }
    public string Email { get; init; } = string.Empty;
    public string FirstName { get; init; } = string.Empty;
    public string AlertType { get; init; } = string.Empty;
}
