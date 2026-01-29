using ExpenseTracker.Core.Enums;

namespace ExpenseTracker.Core.Entities;

public class Account
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public AccountType Type { get; set; }
    public string Currency { get; set; } = "USD";
    public decimal InitialBalance { get; set; }
    public decimal CurrentBalance { get; set; }
    public decimal? CreditLimit { get; set; }
    public string? Icon { get; set; }
    public string? Color { get; set; }
    public bool IsIncludedInTotal { get; set; } = true;
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Navigation properties
    public virtual User User { get; set; } = null!;
    public virtual ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();

    // Computed properties
    public decimal AvailableBalance => Type == AccountType.CreditCard && CreditLimit.HasValue
        ? CreditLimit.Value + CurrentBalance
        : CurrentBalance;
}
