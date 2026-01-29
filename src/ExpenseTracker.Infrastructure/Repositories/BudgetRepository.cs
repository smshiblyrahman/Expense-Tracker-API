using System.Data;
using Dapper;
using ExpenseTracker.Core.DTOs.Budgets;
using ExpenseTracker.Core.DTOs.Common;
using ExpenseTracker.Core.Interfaces;
using ExpenseTracker.Infrastructure.Data;

namespace ExpenseTracker.Infrastructure.Repositories;

public class BudgetRepository : IBudgetRepository
{
    private readonly IStoredProcedureExecutor _spExecutor;

    public BudgetRepository(IStoredProcedureExecutor spExecutor)
    {
        _spExecutor = spExecutor;
    }

    public async Task<BudgetResponse> CreateAsync(Guid userId, CreateBudgetRequest request)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@UserId", userId);
        parameters.Add("@CategoryId", request.CategoryId);
        parameters.Add("@Name", request.Name);
        parameters.Add("@Amount", request.Amount);
        parameters.Add("@Period", (byte)request.Period);
        parameters.Add("@StartDate", request.StartDate.ToDateTime(TimeOnly.MinValue));
        parameters.Add("@EndDate", request.EndDate.ToDateTime(TimeOnly.MinValue));
        parameters.Add("@AlertThreshold", request.AlertThreshold);
        parameters.Add("@AlertEnabled", request.AlertEnabled);
        parameters.Add("@RolloverEnabled", request.RolloverEnabled);
        parameters.Add("@Color", request.Color);
        parameters.Add("@Notes", request.Notes);
        parameters.Add("@BudgetId", dbType: DbType.Guid, direction: ParameterDirection.Output);

        var result = await _spExecutor.QueryFirstOrDefaultAsync<BudgetDbResult>(
            "sp_CreateBudget", parameters);

        if (result == null)
            throw new InvalidOperationException("Failed to create budget");

        return MapToResponse(result);
    }

    public async Task<BudgetResponse?> GetByIdAsync(Guid id, Guid userId)
    {
        var parameters = new { BudgetId = id, UserId = userId };
        var result = await _spExecutor.QueryFirstOrDefaultAsync<BudgetDbResult>(
            "sp_GetBudgetById", parameters);

        return result != null ? MapToResponse(result) : null;
    }

    public async Task<PagedResult<BudgetResponse>> GetAllAsync(
        Guid userId, 
        Guid? categoryId = null, 
        bool activeOnly = true, 
        bool currentOnly = false, 
        int pageNumber = 1, 
        int pageSize = 20)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@UserId", userId);
        parameters.Add("@CategoryId", categoryId);
        parameters.Add("@Period", null);
        parameters.Add("@ActiveOnly", activeOnly);
        parameters.Add("@CurrentOnly", currentOnly);
        parameters.Add("@PageNumber", pageNumber);
        parameters.Add("@PageSize", pageSize);

        using var multi = await _spExecutor.QueryMultipleAsync("sp_GetBudgets", parameters);

        var totalCountResult = await multi.ReadFirstAsync<dynamic>();
        var totalCount = (int)totalCountResult.TotalCount;

        var budgets = (await multi.ReadAsync<BudgetDbResult>()).ToList();

        return new PagedResult<BudgetResponse>
        {
            Items = budgets.Select(MapToResponse).ToList(),
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    public async Task<BudgetResponse> UpdateAsync(Guid id, Guid userId, UpdateBudgetRequest request)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@BudgetId", id);
        parameters.Add("@UserId", userId);
        parameters.Add("@Name", request.Name);
        parameters.Add("@Amount", request.Amount);
        parameters.Add("@AlertThreshold", request.AlertThreshold);
        parameters.Add("@AlertEnabled", request.AlertEnabled);
        parameters.Add("@RolloverEnabled", request.RolloverEnabled);
        parameters.Add("@Color", request.Color);
        parameters.Add("@Notes", request.Notes);
        parameters.Add("@IsActive", request.IsActive);

        var result = await _spExecutor.QueryFirstOrDefaultAsync<BudgetDbResult>(
            "sp_UpdateBudget", parameters);

        if (result == null)
            throw new InvalidOperationException("Failed to update budget");

        return MapToResponse(result);
    }

    public async Task<bool> DeleteAsync(Guid id, Guid userId)
    {
        var parameters = new { BudgetId = id, UserId = userId };
        var result = await _spExecutor.QueryFirstOrDefaultAsync<dynamic>(
            "sp_DeleteBudget", parameters);

        return result?.RowsAffected > 0;
    }

    public async Task<BudgetProgress> GetProgressAsync(Guid id, Guid userId)
    {
        var parameters = new { BudgetId = id, UserId = userId };

        using var multi = await _spExecutor.QueryMultipleAsync("sp_GetBudgetProgress", parameters);

        var budgetResult = await multi.ReadFirstOrDefaultAsync<BudgetDbResult>();
        if (budgetResult == null)
            throw new KeyNotFoundException("Budget not found");

        var dailySpending = (await multi.ReadAsync<DailySpendingDb>()).ToList();
        var categorySpending = (await multi.ReadAsync<CategorySpendingDb>()).ToList();

        return new BudgetProgress
        {
            Budget = MapToResponse(budgetResult),
            DailyBreakdown = dailySpending.Select(d => new DailySpending
            {
                Date = DateOnly.FromDateTime(d.Date),
                Amount = d.Amount
            }).ToList(),
            CategoryBreakdown = categorySpending.Select(c => new CategorySpending
            {
                CategoryId = c.CategoryId,
                CategoryName = c.CategoryName,
                CategoryColor = c.CategoryColor,
                CategoryIcon = c.CategoryIcon,
                TotalSpent = c.TotalSpent,
                TransactionCount = c.TransactionCount
            }).ToList()
        };
    }

    public async Task<List<BudgetAlert>> CheckAlertsAsync(Guid? userId = null)
    {
        var parameters = new { UserId = userId };
        var results = await _spExecutor.QueryAsync<BudgetAlert>(
            "sp_CheckBudgetAlerts", parameters);

        return results.ToList();
    }

    private static BudgetResponse MapToResponse(BudgetDbResult db)
    {
        return new BudgetResponse
        {
            Id = db.Id,
            CategoryId = db.CategoryId,
            CategoryName = db.CategoryName,
            CategoryIcon = db.CategoryIcon,
            CategoryColor = db.CategoryColor,
            Name = db.Name,
            Amount = db.Amount,
            SpentAmount = db.SpentAmount,
            RemainingAmount = db.RemainingAmount,
            PercentUsed = db.PercentUsed,
            Period = (Core.Enums.BudgetPeriod)db.Period,
            StartDate = DateOnly.FromDateTime(db.StartDate),
            EndDate = DateOnly.FromDateTime(db.EndDate),
            AlertThreshold = db.AlertThreshold,
            AlertEnabled = db.AlertEnabled,
            RolloverEnabled = db.RolloverEnabled,
            Color = db.Color,
            Notes = db.Notes,
            Status = db.Status ?? "Active",
            DaysRemaining = db.DaysRemaining,
            TotalDays = db.TotalDays,
            IsOverBudget = db.IsOverBudget,
            IsNearLimit = db.IsNearLimit,
            CreatedAt = db.CreatedAt
        };
    }

    private class BudgetDbResult
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public Guid? CategoryId { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public decimal SpentAmount { get; set; }
        public decimal RemainingAmount { get; set; }
        public decimal PercentUsed { get; set; }
        public byte Period { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public decimal AlertThreshold { get; set; }
        public bool AlertEnabled { get; set; }
        public bool RolloverEnabled { get; set; }
        public string? Color { get; set; }
        public string? Notes { get; set; }
        public bool IsActive { get; set; }
        public string? Status { get; set; }
        public int DaysRemaining { get; set; }
        public int TotalDays { get; set; }
        public bool IsOverBudget { get; set; }
        public bool IsNearLimit { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public string? CategoryName { get; set; }
        public string? CategoryIcon { get; set; }
        public string? CategoryColor { get; set; }
    }

    private class DailySpendingDb
    {
        public DateTime Date { get; set; }
        public decimal Amount { get; set; }
    }

    private class CategorySpendingDb
    {
        public Guid CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string? CategoryColor { get; set; }
        public string? CategoryIcon { get; set; }
        public decimal TotalSpent { get; set; }
        public int TransactionCount { get; set; }
    }
}
