using ExpenseTracker.Core.DTOs.Common;
using ExpenseTracker.Core.DTOs.Transactions;
using ExpenseTracker.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ExpenseTracker.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class TransactionsController : ControllerBase
{
    private readonly ITransactionRepository _transactionRepository;
    private readonly ILogger<TransactionsController> _logger;

    public TransactionsController(
        ITransactionRepository transactionRepository,
        ILogger<TransactionsController> logger)
    {
        _transactionRepository = transactionRepository;
        _logger = logger;
    }

    /// <summary>
    /// Get all transactions with pagination and filtering
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<TransactionResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll([FromQuery] TransactionFilter filter)
    {
        var userId = GetUserId();
        var result = await _transactionRepository.GetAllAsync(userId, filter);
        return Ok(ApiResponse<PagedResult<TransactionResponse>>.SuccessResponse(result));
    }

    /// <summary>
    /// Get a specific transaction by ID
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<TransactionResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id)
    {
        var userId = GetUserId();
        var transaction = await _transactionRepository.GetByIdAsync(id, userId);

        if (transaction == null)
            return NotFound(ApiResponse<object>.ErrorResponse("Transaction not found"));

        return Ok(ApiResponse<TransactionResponse>.SuccessResponse(transaction));
    }

    /// <summary>
    /// Create a new transaction
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<TransactionResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateTransactionRequest request)
    {
        try
        {
            var userId = GetUserId();
            var transaction = await _transactionRepository.CreateAsync(userId, request);
            
            _logger.LogInformation("Transaction created: {TransactionId} by User: {UserId}", 
                transaction.Id, userId);

            return CreatedAtAction(
                nameof(GetById), 
                new { id = transaction.Id },
                ApiResponse<TransactionResponse>.SuccessResponse(transaction, "Transaction created"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating transaction");
            return BadRequest(ApiResponse<object>.ErrorResponse(ex.Message));
        }
    }

    /// <summary>
    /// Update an existing transaction
    /// </summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<TransactionResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateTransactionRequest request)
    {
        try
        {
            var userId = GetUserId();
            var transaction = await _transactionRepository.UpdateAsync(id, userId, request);
            
            _logger.LogInformation("Transaction updated: {TransactionId}", id);
            
            return Ok(ApiResponse<TransactionResponse>.SuccessResponse(transaction, "Transaction updated"));
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(ApiResponse<object>.ErrorResponse(ex.Message));
        }
    }

    /// <summary>
    /// Delete (void) a transaction
    /// </summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, [FromQuery] string? reason = null)
    {
        try
        {
            var userId = GetUserId();
            await _transactionRepository.DeleteAsync(id, userId, reason);
            
            _logger.LogInformation("Transaction deleted: {TransactionId}", id);
            
            return Ok(ApiResponse<object>.SuccessResponse(null!, "Transaction deleted"));
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(ApiResponse<object>.ErrorResponse(ex.Message));
        }
    }

    /// <summary>
    /// Get transaction summary for a date range
    /// </summary>
    [HttpGet("summary")]
    [ProducesResponseType(typeof(ApiResponse<TransactionSummary>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSummary(
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate)
    {
        var userId = GetUserId();
        var start = startDate ?? DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-30));
        var end = endDate ?? DateOnly.FromDateTime(DateTime.UtcNow);
        
        var summary = await _transactionRepository.GetSummaryAsync(userId, start, end);
        return Ok(ApiResponse<TransactionSummary>.SuccessResponse(summary));
    }

    /// <summary>
    /// Bulk create transactions
    /// </summary>
    [HttpPost("bulk")]
    [ProducesResponseType(typeof(ApiResponse<List<TransactionResponse>>), StatusCodes.Status201Created)]
    public async Task<IActionResult> BulkCreate([FromBody] List<CreateTransactionRequest> requests)
    {
        var userId = GetUserId();
        var results = new List<TransactionResponse>();

        foreach (var request in requests)
        {
            try
            {
                var transaction = await _transactionRepository.CreateAsync(userId, request);
                results.Add(transaction);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to create transaction in bulk operation");
            }
        }

        return CreatedAtAction(
            nameof(GetAll),
            ApiResponse<List<TransactionResponse>>.SuccessResponse(
                results, $"{results.Count} of {requests.Count} transactions created"));
    }

    private Guid GetUserId()
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.Parse(userIdClaim!);
    }
}
