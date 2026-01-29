using System.ComponentModel.DataAnnotations;
using ExpenseTracker.Core.Enums;

namespace ExpenseTracker.Core.DTOs.Transactions;

public record CreateTransactionRequest
{
    [Required]
    public Guid AccountId { get; init; }

    [Required]
    public Guid CategoryId { get; init; }

    [Required]
    public TransactionType Type { get; init; }

    [Required]
    [Range(0.01, double.MaxValue)]
    public decimal Amount { get; init; }

    [MaxLength(3)]
    public string Currency { get; init; } = "USD";

    [MaxLength(500)]
    public string? Description { get; init; }

    [MaxLength(2000)]
    public string? Notes { get; init; }

    [Required]
    public DateOnly TransactionDate { get; init; }

    public TimeOnly? TransactionTime { get; init; }

    [MaxLength(200)]
    public string? Payee { get; init; }

    [MaxLength(500)]
    public string? Location { get; init; }

    public List<string>? Tags { get; init; }

    public Guid? TransferToAccountId { get; init; }
}

public record UpdateTransactionRequest
{
    [Required]
    public Guid AccountId { get; init; }

    [Required]
    public Guid CategoryId { get; init; }

    [Required]
    public TransactionType Type { get; init; }

    [Required]
    [Range(0.01, double.MaxValue)]
    public decimal Amount { get; init; }

    [MaxLength(500)]
    public string? Description { get; init; }

    [MaxLength(2000)]
    public string? Notes { get; init; }

    [Required]
    public DateOnly TransactionDate { get; init; }

    public TimeOnly? TransactionTime { get; init; }

    [MaxLength(200)]
    public string? Payee { get; init; }

    [MaxLength(500)]
    public string? Location { get; init; }

    public List<string>? Tags { get; init; }
}

public record TransactionResponse
{
    public Guid Id { get; init; }
    public Guid AccountId { get; init; }
    public string AccountName { get; init; } = string.Empty;
    public Guid CategoryId { get; init; }
    public string CategoryName { get; init; } = string.Empty;
    public string? CategoryIcon { get; init; }
    public string? CategoryColor { get; init; }
    public TransactionType Type { get; init; }
    public string TypeName => Type.ToString();
    public decimal Amount { get; init; }
    public string Currency { get; init; } = "USD";
    public string? Description { get; init; }
    public string? Notes { get; init; }
    public DateOnly TransactionDate { get; init; }
    public TimeOnly? TransactionTime { get; init; }
    public string? Payee { get; init; }
    public string? Location { get; init; }
    public List<string> Tags { get; init; } = new();
    public string? AttachmentUrl { get; init; }
    public bool IsRecurring { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }
}

public record TransactionFilter
{
    public Guid? AccountId { get; init; }
    public Guid? CategoryId { get; init; }
    public TransactionType? Type { get; init; }
    public DateOnly? StartDate { get; init; }
    public DateOnly? EndDate { get; init; }
    public decimal? MinAmount { get; init; }
    public decimal? MaxAmount { get; init; }
    public string? SearchTerm { get; init; }
    public List<string>? Tags { get; init; }
    public int PageNumber { get; init; } = 1;
    public int PageSize { get; init; } = 20;
    public string SortBy { get; init; } = "TransactionDate";
    public string SortDirection { get; init; } = "DESC";
}

public record TransactionSummary
{
    public decimal TotalIncome { get; init; }
    public decimal TotalExpenses { get; init; }
    public decimal NetAmount { get; init; }
    public int TransactionCount { get; init; }
}
