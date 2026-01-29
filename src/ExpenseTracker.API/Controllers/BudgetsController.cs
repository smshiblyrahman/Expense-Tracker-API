using ExpenseTracker.Core.DTOs.Budgets;
using ExpenseTracker.Core.DTOs.Common;
using ExpenseTracker.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ExpenseTracker.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class BudgetsController : ControllerBase
{
    private readonly IBudgetRepository _budgetRepository;
    private readonly ILogger<BudgetsController> _logger;

    public BudgetsController(
        IBudgetRepository budgetRepository,
        ILogger<BudgetsController> logger)
    {
        _budgetRepository = budgetRepository;
        _logger = logger;
    }

    /// <summary>
    /// Get all budgets with optional filtering
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<BudgetResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] Guid? categoryId = null,
        [FromQuery] bool activeOnly = true,
        [FromQuery] bool currentOnly = false,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20)
    {
        var userId = GetUserId();
        var result = await _budgetRepository.GetAllAsync(
            userId, categoryId, activeOnly, currentOnly, pageNumber, pageSize);
        
        return Ok(ApiResponse<PagedResult<BudgetResponse>>.SuccessResponse(result));
    }

    /// <summary>
    /// Get a specific budget by ID
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<BudgetResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id)
    {
        var userId = GetUserId();
        var budget = await _budgetRepository.GetByIdAsync(id, userId);

        if (budget == null)
            return NotFound(ApiResponse<object>.ErrorResponse("Budget not found"));

        return Ok(ApiResponse<BudgetResponse>.SuccessResponse(budget));
    }

    /// <summary>
    /// Get budget progress with spending breakdown
    /// </summary>
    [HttpGet("{id:guid}/progress")]
    [ProducesResponseType(typeof(ApiResponse<BudgetProgress>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetProgress(Guid id)
    {
        try
        {
            var userId = GetUserId();
            var progress = await _budgetRepository.GetProgressAsync(id, userId);
            return Ok(ApiResponse<BudgetProgress>.SuccessResponse(progress));
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ApiResponse<object>.ErrorResponse(ex.Message));
        }
    }

    /// <summary>
    /// Create a new budget
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<BudgetResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateBudgetRequest request)
    {
        try
        {
            var userId = GetUserId();
            var budget = await _budgetRepository.CreateAsync(userId, request);
            
            _logger.LogInformation("Budget created: {BudgetId} by User: {UserId}", budget.Id, userId);

            return CreatedAtAction(
                nameof(GetById),
                new { id = budget.Id },
                ApiResponse<BudgetResponse>.SuccessResponse(budget, "Budget created"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating budget");
            return BadRequest(ApiResponse<object>.ErrorResponse(ex.Message));
        }
    }

    /// <summary>
    /// Update an existing budget
    /// </summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<BudgetResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateBudgetRequest request)
    {
        try
        {
            var userId = GetUserId();
            var budget = await _budgetRepository.UpdateAsync(id, userId, request);
            
            _logger.LogInformation("Budget updated: {BudgetId}", id);
            
            return Ok(ApiResponse<BudgetResponse>.SuccessResponse(budget, "Budget updated"));
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(ApiResponse<object>.ErrorResponse(ex.Message));
        }
    }

    /// <summary>
    /// Delete a budget
    /// </summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id)
    {
        var userId = GetUserId();
        var deleted = await _budgetRepository.DeleteAsync(id, userId);
        
        if (!deleted)
            return NotFound(ApiResponse<object>.ErrorResponse("Budget not found"));

        _logger.LogInformation("Budget deleted: {BudgetId}", id);
        
        return Ok(ApiResponse<object>.SuccessResponse(null!, "Budget deleted"));
    }

    /// <summary>
    /// Get budget alerts for current user
    /// </summary>
    [HttpGet("alerts")]
    [ProducesResponseType(typeof(ApiResponse<List<BudgetAlert>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAlerts()
    {
        var userId = GetUserId();
        var alerts = await _budgetRepository.CheckAlertsAsync(userId);
        return Ok(ApiResponse<List<BudgetAlert>>.SuccessResponse(alerts));
    }

    private Guid GetUserId()
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.Parse(userIdClaim!);
    }
}
