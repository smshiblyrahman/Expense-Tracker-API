using System.Data;
using Dapper;
using ExpenseTracker.Core.DTOs.Common;
using ExpenseTracker.Core.DTOs.Transactions;
using ExpenseTracker.Core.Interfaces;
using ExpenseTracker.Infrastructure.Data;

namespace ExpenseTracker.Infrastructure.Repositories;

public class TransactionRepository : ITransactionRepository
{
    private readonly IStoredProcedureExecutor _spExecutor;

    public TransactionRepository(IStoredProcedureExecutor spExecutor)
    {
        _spExecutor = spExecutor;
    }

    public async Task<TransactionResponse> CreateAsync(Guid userId, CreateTransactionRequest request)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@UserId", userId);
        parameters.Add("@AccountId", request.AccountId);
        parameters.Add("@CategoryId", request.CategoryId);
        parameters.Add("@Type", (byte)request.Type);
        parameters.Add("@Amount", request.Amount);
        parameters.Add("@Currency", request.Currency);
        parameters.Add("@Description", request.Description);
        parameters.Add("@Notes", request.Notes);
        parameters.Add("@TransactionDate", request.TransactionDate.ToDateTime(TimeOnly.MinValue));
        parameters.Add("@TransactionTime", request.TransactionTime?.ToTimeSpan());
        parameters.Add("@Payee", request.Payee);
        parameters.Add("@Location", request.Location);
        parameters.Add("@Tags", request.Tags != null ? string.Join(",", request.Tags) : null);
        parameters.Add("@TransferToAccountId", request.TransferToAccountId);
        parameters.Add("@TransactionId", dbType: DbType.Guid, direction: ParameterDirection.Output);

        var result = await _spExecutor.QueryFirstOrDefaultAsync<TransactionDbResult>(
            "sp_CreateTransaction", parameters);

        if (result == null)
            throw new InvalidOperationException("Failed to create transaction");

        return MapToResponse(result);
    }

    public async Task<TransactionResponse?> GetByIdAsync(Guid id, Guid userId)
    {
        var parameters = new { TransactionId = id, UserId = userId };
        var result = await _spExecutor.QueryFirstOrDefaultAsync<TransactionDbResult>(
            "sp_GetTransactionById", parameters);

        return result != null ? MapToResponse(result) : null;
    }

    public async Task<PagedResult<TransactionResponse>> GetAllAsync(Guid userId, TransactionFilter filter)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@UserId", userId);
        parameters.Add("@AccountId", filter.AccountId);
        parameters.Add("@CategoryId", filter.CategoryId);
        parameters.Add("@Type", filter.Type.HasValue ? (byte?)filter.Type.Value : null);
        parameters.Add("@StartDate", filter.StartDate?.ToDateTime(TimeOnly.MinValue));
        parameters.Add("@EndDate", filter.EndDate?.ToDateTime(TimeOnly.MaxValue));
        parameters.Add("@MinAmount", filter.MinAmount);
        parameters.Add("@MaxAmount", filter.MaxAmount);
        parameters.Add("@SearchTerm", filter.SearchTerm);
        parameters.Add("@Tags", filter.Tags != null ? string.Join(",", filter.Tags) : null);
        parameters.Add("@PageNumber", filter.PageNumber);
        parameters.Add("@PageSize", filter.PageSize);
        parameters.Add("@SortBy", filter.SortBy);
        parameters.Add("@SortDirection", filter.SortDirection);

        using var multi = await _spExecutor.QueryMultipleAsync("sp_GetTransactions", parameters);
        
        var totalCountResult = await multi.ReadFirstAsync<dynamic>();
        var totalCount = (int)totalCountResult.TotalCount;
        
        var transactions = (await multi.ReadAsync<TransactionDbResult>()).ToList();

        return new PagedResult<TransactionResponse>
        {
            Items = transactions.Select(MapToResponse).ToList(),
            TotalCount = totalCount,
            PageNumber = filter.PageNumber,
            PageSize = filter.PageSize
        };
    }

    public async Task<TransactionResponse> UpdateAsync(Guid id, Guid userId, UpdateTransactionRequest request)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@TransactionId", id);
        parameters.Add("@UserId", userId);
        parameters.Add("@AccountId", request.AccountId);
        parameters.Add("@CategoryId", request.CategoryId);
        parameters.Add("@Type", (byte)request.Type);
        parameters.Add("@Amount", request.Amount);
        parameters.Add("@Description", request.Description);
        parameters.Add("@Notes", request.Notes);
        parameters.Add("@TransactionDate", request.TransactionDate.ToDateTime(TimeOnly.MinValue));
        parameters.Add("@TransactionTime", request.TransactionTime?.ToTimeSpan());
        parameters.Add("@Payee", request.Payee);
        parameters.Add("@Location", request.Location);
        parameters.Add("@Tags", request.Tags != null ? string.Join(",", request.Tags) : null);

        var result = await _spExecutor.QueryFirstOrDefaultAsync<TransactionDbResult>(
            "sp_UpdateTransaction", parameters);

        if (result == null)
            throw new InvalidOperationException("Failed to update transaction");

        return MapToResponse(result);
    }

    public async Task<bool> DeleteAsync(Guid id, Guid userId, string? reason = null, bool hardDelete = false)
    {
        var parameters = new
        {
            TransactionId = id,
            UserId = userId,
            VoidReason = reason,
            HardDelete = hardDelete
        };

        await _spExecutor.ExecuteAsync("sp_DeleteTransaction", parameters);
        return true;
    }

    public async Task<TransactionSummary> GetSummaryAsync(Guid userId, DateOnly startDate, DateOnly endDate)
    {
        var parameters = new
        {
            UserId = userId,
            StartDate = startDate.ToDateTime(TimeOnly.MinValue),
            EndDate = endDate.ToDateTime(TimeOnly.MaxValue)
        };

        var result = await _spExecutor.QueryFirstOrDefaultAsync<TransactionSummary>(
            "sp_GetTransactionSummary", parameters);

        return result ?? new TransactionSummary();
    }

    public async Task<List<TransactionResponse>> GetByDateRangeAsync(
        Guid userId, DateOnly startDate, DateOnly endDate)
    {
        var filter = new TransactionFilter
        {
            StartDate = startDate,
            EndDate = endDate,
            PageNumber = 1,
            PageSize = int.MaxValue
        };

        var result = await GetAllAsync(userId, filter);
        return result.Items;
    }

    private static TransactionResponse MapToResponse(TransactionDbResult db)
    {
        return new TransactionResponse
        {
            Id = db.Id,
            AccountId = db.AccountId,
            AccountName = db.AccountName ?? string.Empty,
            CategoryId = db.CategoryId,
            CategoryName = db.CategoryName ?? string.Empty,
            CategoryIcon = db.CategoryIcon,
            CategoryColor = db.CategoryColor,
            Type = (Core.Enums.TransactionType)db.Type,
            Amount = db.Amount,
            Currency = db.Currency ?? "USD",
            Description = db.Description,
            Notes = db.Notes,
            TransactionDate = DateOnly.FromDateTime(db.TransactionDate),
            TransactionTime = db.TransactionTime.HasValue 
                ? TimeOnly.FromTimeSpan(db.TransactionTime.Value) 
                : null,
            Payee = db.Payee,
            Location = db.Location,
            Tags = string.IsNullOrEmpty(db.Tags) 
                ? new List<string>() 
                : db.Tags.Split(',').Select(t => t.Trim()).ToList(),
            AttachmentUrl = db.AttachmentUrl,
            IsRecurring = db.IsRecurring,
            CreatedAt = db.CreatedAt,
            UpdatedAt = db.UpdatedAt
        };
    }

    private class TransactionDbResult
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public Guid AccountId { get; set; }
        public Guid CategoryId { get; set; }
        public byte Type { get; set; }
        public decimal Amount { get; set; }
        public string? Currency { get; set; }
        public string? Description { get; set; }
        public string? Notes { get; set; }
        public DateTime TransactionDate { get; set; }
        public TimeSpan? TransactionTime { get; set; }
        public string? Payee { get; set; }
        public string? Location { get; set; }
        public string? Tags { get; set; }
        public string? AttachmentUrl { get; set; }
        public bool IsRecurring { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public string? CategoryName { get; set; }
        public string? CategoryIcon { get; set; }
        public string? CategoryColor { get; set; }
        public string? AccountName { get; set; }
    }
}
