using ExpenseTracker.Core.Enums;

namespace ExpenseTracker.Core.Entities;

public class Goal
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid? AccountId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal TargetAmount { get; set; }
    public decimal CurrentAmount { get; set; }
    public DateOnly? TargetDate { get; set; }
    public string? Icon { get; set; }
    public string? Color { get; set; }
    public GoalPriority Priority { get; set; } = GoalPriority.Medium;
    public bool IsCompleted { get; set; }
    public DateTime? CompletedAt { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Navigation properties
    public virtual User User { get; set; } = null!;
    public virtual Account? Account { get; set; }

    // Computed properties
    public decimal RemainingAmount => TargetAmount - CurrentAmount;
    public decimal PercentComplete => TargetAmount > 0 ? Math.Round((CurrentAmount / TargetAmount) * 100, 2) : 0;
    public int? DaysRemaining => TargetDate.HasValue 
        ? (int)(TargetDate.Value.ToDateTime(TimeOnly.MinValue) - DateTime.UtcNow).TotalDays 
        : null;
}
