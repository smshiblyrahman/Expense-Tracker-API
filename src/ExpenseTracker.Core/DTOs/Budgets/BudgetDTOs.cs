using System.ComponentModel.DataAnnotations;
using ExpenseTracker.Core.Enums;

namespace ExpenseTracker.Core.DTOs.Budgets;

public record CreateBudgetRequest
{
    public Guid? CategoryId { get; init; }

    [Required]
    [MaxLength(100)]
    public string Name { get; init; } = string.Empty;

    [Required]
    [Range(0.01, double.MaxValue)]
    public decimal Amount { get; init; }

    [Required]
    public BudgetPeriod Period { get; init; }

    [Required]
    public DateOnly StartDate { get; init; }

    [Required]
    public DateOnly EndDate { get; init; }

    [Range(0, 100)]
    public decimal AlertThreshold { get; init; } = 80;

    public bool AlertEnabled { get; init; } = true;

    public bool RolloverEnabled { get; init; } = false;

    [MaxLength(7)]
    public string? Color { get; init; }

    [MaxLength(500)]
    public string? Notes { get; init; }
}

public record UpdateBudgetRequest
{
    [Required]
    [MaxLength(100)]
    public string Name { get; init; } = string.Empty;

    [Required]
    [Range(0.01, double.MaxValue)]
    public decimal Amount { get; init; }

    [Range(0, 100)]
    public decimal AlertThreshold { get; init; } = 80;

    public bool AlertEnabled { get; init; } = true;

    public bool RolloverEnabled { get; init; } = false;

    [MaxLength(7)]
    public string? Color { get; init; }

    [MaxLength(500)]
    public string? Notes { get; init; }

    public bool IsActive { get; init; } = true;
}

public record BudgetResponse
{
    public Guid Id { get; init; }
    public Guid? CategoryId { get; init; }
    public string? CategoryName { get; init; }
    public string? CategoryIcon { get; init; }
    public string? CategoryColor { get; init; }
    public string Name { get; init; } = string.Empty;
    public decimal Amount { get; init; }
    public decimal SpentAmount { get; init; }
    public decimal RemainingAmount { get; init; }
    public decimal PercentUsed { get; init; }
    public BudgetPeriod Period { get; init; }
    public string PeriodName => Period.ToString();
    public DateOnly StartDate { get; init; }
    public DateOnly EndDate { get; init; }
    public decimal AlertThreshold { get; init; }
    public bool AlertEnabled { get; init; }
    public bool RolloverEnabled { get; init; }
    public string? Color { get; init; }
    public string? Notes { get; init; }
    public string Status { get; init; } = string.Empty;
    public int DaysRemaining { get; init; }
    public int TotalDays { get; init; }
    public bool IsOverBudget { get; init; }
    public bool IsNearLimit { get; init; }
    public DateTime CreatedAt { get; init; }
}

public record BudgetProgress
{
    public BudgetResponse Budget { get; init; } = null!;
    public List<DailySpending> DailyBreakdown { get; init; } = new();
    public List<CategorySpending> CategoryBreakdown { get; init; } = new();
}

public record DailySpending
{
    public DateOnly Date { get; init; }
    public decimal Amount { get; init; }
}

public record CategorySpending
{
    public Guid CategoryId { get; init; }
    public string CategoryName { get; init; } = string.Empty;
    public string? CategoryColor { get; init; }
    public string? CategoryIcon { get; init; }
    public decimal TotalSpent { get; init; }
    public int TransactionCount { get; init; }
}
