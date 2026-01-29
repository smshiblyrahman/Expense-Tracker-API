using ExpenseTracker.Core.DTOs.Common;
using ExpenseTracker.Core.DTOs.Transactions;

namespace ExpenseTracker.Core.Interfaces;

public interface ITransactionRepository
{
    Task<TransactionResponse> CreateAsync(Guid userId, CreateTransactionRequest request);
    Task<TransactionResponse?> GetByIdAsync(Guid id, Guid userId);
    Task<PagedResult<TransactionResponse>> GetAllAsync(Guid userId, TransactionFilter filter);
    Task<TransactionResponse> UpdateAsync(Guid id, Guid userId, UpdateTransactionRequest request);
    Task<bool> DeleteAsync(Guid id, Guid userId, string? reason = null, bool hardDelete = false);
    Task<TransactionSummary> GetSummaryAsync(Guid userId, DateOnly startDate, DateOnly endDate);
    Task<List<TransactionResponse>> GetByDateRangeAsync(Guid userId, DateOnly startDate, DateOnly endDate);
}
