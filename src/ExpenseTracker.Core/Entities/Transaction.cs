using ExpenseTracker.Core.Enums;

namespace ExpenseTracker.Core.Entities;

public class Transaction
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid AccountId { get; set; }
    public Guid CategoryId { get; set; }
    public TransactionType Type { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "USD";
    public decimal ExchangeRate { get; set; } = 1;
    public string? Description { get; set; }
    public string? Notes { get; set; }
    public DateOnly TransactionDate { get; set; }
    public TimeOnly? TransactionTime { get; set; }
    public string? Payee { get; set; }
    public string? Location { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public string? Tags { get; set; }
    public string? AttachmentUrl { get; set; }
    public bool IsRecurring { get; set; }
    public Guid? RecurringTransactionId { get; set; }
    public Guid? TransferToAccountId { get; set; }
    public Guid? TransferTransactionId { get; set; }
    public bool IsVoid { get; set; }
    public string? VoidReason { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Navigation properties
    public virtual User User { get; set; } = null!;
    public virtual Account Account { get; set; } = null!;
    public virtual Category Category { get; set; } = null!;
    public virtual Account? TransferToAccount { get; set; }
    public virtual RecurringTransaction? RecurringTransaction { get; set; }

    // Computed properties
    public List<string> TagList => string.IsNullOrEmpty(Tags) 
        ? new List<string>() 
        : Tags.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(t => t.Trim()).ToList();
}
