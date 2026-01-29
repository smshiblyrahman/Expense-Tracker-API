using ExpenseTracker.Core.DTOs.Common;
using ExpenseTracker.Core.Entities;
using ExpenseTracker.Core.Enums;
using ExpenseTracker.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ExpenseTracker.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class AccountsController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<AccountsController> _logger;

    public AccountsController(ApplicationDbContext context, ILogger<AccountsController> logger)
    {
        _context = context;
        _logger = logger;
    }

    public record CreateAccountRequest(
        string Name,
        AccountType Type,
        string Currency,
        decimal InitialBalance,
        decimal? CreditLimit,
        string? Icon,
        string? Color,
        bool IsIncludedInTotal = true
    );

    public record UpdateAccountRequest(
        string Name,
        string? Icon,
        string? Color,
        bool IsIncludedInTotal,
        bool IsActive,
        int SortOrder
    );

    public record AccountResponse(
        Guid Id,
        string Name,
        AccountType Type,
        string TypeName,
        string Currency,
        decimal InitialBalance,
        decimal CurrentBalance,
        decimal? CreditLimit,
        decimal? AvailableCredit,
        string? Icon,
        string? Color,
        bool IsIncludedInTotal,
        bool IsActive,
        int SortOrder,
        DateTime CreatedAt
    );

    /// <summary>
    /// Get all accounts for the current user
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<List<AccountResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll([FromQuery] bool activeOnly = true)
    {
        var userId = GetUserId();
        
        var query = _context.Accounts
            .Where(a => a.UserId == userId);
        
        if (activeOnly)
            query = query.Where(a => a.IsActive);
        
        var accounts = await query
            .OrderBy(a => a.SortOrder)
            .ThenBy(a => a.Name)
            .Select(a => new AccountResponse(
                a.Id,
                a.Name,
                a.Type,
                a.Type.ToString(),
                a.Currency,
                a.InitialBalance,
                a.CurrentBalance,
                a.CreditLimit,
                a.Type == AccountType.CreditCard && a.CreditLimit.HasValue 
                    ? a.CreditLimit.Value + a.CurrentBalance 
                    : null,
                a.Icon,
                a.Color,
                a.IsIncludedInTotal,
                a.IsActive,
                a.SortOrder,
                a.CreatedAt
            ))
            .ToListAsync();

        return Ok(ApiResponse<List<AccountResponse>>.SuccessResponse(accounts));
    }

    /// <summary>
    /// Get a specific account by ID
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<AccountResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id)
    {
        var userId = GetUserId();
        
        var account = await _context.Accounts
            .Where(a => a.Id == id && a.UserId == userId)
            .Select(a => new AccountResponse(
                a.Id,
                a.Name,
                a.Type,
                a.Type.ToString(),
                a.Currency,
                a.InitialBalance,
                a.CurrentBalance,
                a.CreditLimit,
                a.Type == AccountType.CreditCard && a.CreditLimit.HasValue 
                    ? a.CreditLimit.Value + a.CurrentBalance 
                    : null,
                a.Icon,
                a.Color,
                a.IsIncludedInTotal,
                a.IsActive,
                a.SortOrder,
                a.CreatedAt
            ))
            .FirstOrDefaultAsync();

        if (account == null)
            return NotFound(ApiResponse<object>.ErrorResponse("Account not found"));

        return Ok(ApiResponse<AccountResponse>.SuccessResponse(account));
    }

    /// <summary>
    /// Create a new account
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<AccountResponse>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] CreateAccountRequest request)
    {
        var userId = GetUserId();

        var account = new Account
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Name = request.Name,
            Type = request.Type,
            Currency = request.Currency,
            InitialBalance = request.InitialBalance,
            CurrentBalance = request.InitialBalance,
            CreditLimit = request.CreditLimit,
            Icon = request.Icon,
            Color = request.Color,
            IsIncludedInTotal = request.IsIncludedInTotal,
            IsActive = true,
            SortOrder = await _context.Accounts.CountAsync(a => a.UserId == userId) + 1,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.Accounts.Add(account);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Account created: {AccountId} by User: {UserId}", account.Id, userId);

        var response = new AccountResponse(
            account.Id,
            account.Name,
            account.Type,
            account.Type.ToString(),
            account.Currency,
            account.InitialBalance,
            account.CurrentBalance,
            account.CreditLimit,
            account.Type == AccountType.CreditCard && account.CreditLimit.HasValue 
                ? account.CreditLimit.Value + account.CurrentBalance 
                : null,
            account.Icon,
            account.Color,
            account.IsIncludedInTotal,
            account.IsActive,
            account.SortOrder,
            account.CreatedAt
        );

        return CreatedAtAction(nameof(GetById), new { id = account.Id },
            ApiResponse<AccountResponse>.SuccessResponse(response, "Account created"));
    }

    /// <summary>
    /// Update an existing account
    /// </summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateAccountRequest request)
    {
        var userId = GetUserId();
        
        var account = await _context.Accounts
            .FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId);

        if (account == null)
            return NotFound(ApiResponse<object>.ErrorResponse("Account not found"));

        account.Name = request.Name;
        account.Icon = request.Icon;
        account.Color = request.Color;
        account.IsIncludedInTotal = request.IsIncludedInTotal;
        account.IsActive = request.IsActive;
        account.SortOrder = request.SortOrder;
        account.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Account updated: {AccountId}", id);

        return Ok(ApiResponse<object>.SuccessResponse(null!, "Account updated"));
    }

    /// <summary>
    /// Delete an account (soft delete)
    /// </summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Delete(Guid id)
    {
        var userId = GetUserId();
        
        var account = await _context.Accounts
            .FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId);

        if (account == null)
            return NotFound(ApiResponse<object>.ErrorResponse("Account not found"));

        // Check if account has transactions
        var hasTransactions = await _context.Transactions
            .AnyAsync(t => t.AccountId == id);

        if (hasTransactions)
        {
            // Soft delete
            account.IsActive = false;
            account.UpdatedAt = DateTime.UtcNow;
        }
        else
        {
            // Hard delete if no transactions
            _context.Accounts.Remove(account);
        }

        await _context.SaveChangesAsync();

        _logger.LogInformation("Account deleted: {AccountId}", id);

        return Ok(ApiResponse<object>.SuccessResponse(null!, "Account deleted"));
    }

    /// <summary>
    /// Get total balance across all accounts
    /// </summary>
    [HttpGet("total-balance")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTotalBalance()
    {
        var userId = GetUserId();
        
        var totals = await _context.Accounts
            .Where(a => a.UserId == userId && a.IsActive && a.IsIncludedInTotal)
            .GroupBy(a => a.Currency)
            .Select(g => new
            {
                Currency = g.Key,
                TotalBalance = g.Sum(a => a.CurrentBalance)
            })
            .ToListAsync();

        return Ok(ApiResponse<object>.SuccessResponse(totals));
    }

    private Guid GetUserId()
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.Parse(userIdClaim!);
    }
}
