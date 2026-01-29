using ExpenseTracker.Core.Enums;

namespace ExpenseTracker.Core.Entities;

public class Budget
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid? CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal SpentAmount { get; set; }
    public BudgetPeriod Period { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public decimal AlertThreshold { get; set; } = 80;
    public bool AlertEnabled { get; set; } = true;
    public bool RolloverEnabled { get; set; }
    public decimal RolloverAmount { get; set; }
    public string? Color { get; set; }
    public string? Notes { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Navigation properties
    public virtual User User { get; set; } = null!;
    public virtual Category? Category { get; set; }

    // Computed properties
    public decimal RemainingAmount => Amount - SpentAmount;
    public decimal PercentUsed => Amount > 0 ? Math.Round((SpentAmount / Amount) * 100, 2) : 0;
    public bool IsOverBudget => SpentAmount > Amount;
    public bool IsNearLimit => PercentUsed >= AlertThreshold;
    
    public BudgetStatus Status
    {
        get
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            if (today < StartDate) return BudgetStatus.Upcoming;
            if (today > EndDate) return BudgetStatus.Expired;
            return BudgetStatus.Active;
        }
    }
}

public enum BudgetStatus
{
    Upcoming,
    Active,
    Expired
}
