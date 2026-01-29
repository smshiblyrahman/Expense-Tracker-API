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
public class CategoriesController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<CategoriesController> _logger;

    public CategoriesController(ApplicationDbContext context, ILogger<CategoriesController> logger)
    {
        _context = context;
        _logger = logger;
    }

    public record CreateCategoryRequest(
        string Name,
        string? Description,
        string? Icon,
        string? Color,
        CategoryType Type,
        Guid? ParentCategoryId
    );

    public record UpdateCategoryRequest(
        string Name,
        string? Description,
        string? Icon,
        string? Color,
        bool IsActive,
        int SortOrder
    );

    public record CategoryResponse(
        Guid Id,
        string Name,
        string? Description,
        string? Icon,
        string? Color,
        CategoryType Type,
        string TypeName,
        Guid? ParentCategoryId,
        string? ParentCategoryName,
        bool IsSystem,
        bool IsActive,
        int SortOrder,
        int TransactionCount
    );

    /// <summary>
    /// Get all categories (system + user's custom)
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<List<CategoryResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] CategoryType? type = null,
        [FromQuery] bool activeOnly = true)
    {
        var userId = GetUserId();
        
        var query = _context.Categories
            .Where(c => c.UserId == null || c.UserId == userId);
        
        if (type.HasValue)
            query = query.Where(c => c.Type == type || c.Type == CategoryType.Both);
        
        if (activeOnly)
            query = query.Where(c => c.IsActive);
        
        var categories = await query
            .OrderBy(c => c.SortOrder)
            .ThenBy(c => c.Name)
            .Select(c => new CategoryResponse(
                c.Id,
                c.Name,
                c.Description,
                c.Icon,
                c.Color,
                c.Type,
                c.Type.ToString(),
                c.ParentCategoryId,
                c.ParentCategory != null ? c.ParentCategory.Name : null,
                c.IsSystem,
                c.IsActive,
                c.SortOrder,
                c.Transactions.Count(t => t.UserId == userId)
            ))
            .ToListAsync();

        return Ok(ApiResponse<List<CategoryResponse>>.SuccessResponse(categories));
    }

    /// <summary>
    /// Get a specific category by ID
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<CategoryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id)
    {
        var userId = GetUserId();
        
        var category = await _context.Categories
            .Where(c => c.Id == id && (c.UserId == null || c.UserId == userId))
            .Select(c => new CategoryResponse(
                c.Id,
                c.Name,
                c.Description,
                c.Icon,
                c.Color,
                c.Type,
                c.Type.ToString(),
                c.ParentCategoryId,
                c.ParentCategory != null ? c.ParentCategory.Name : null,
                c.IsSystem,
                c.IsActive,
                c.SortOrder,
                c.Transactions.Count(t => t.UserId == userId)
            ))
            .FirstOrDefaultAsync();

        if (category == null)
            return NotFound(ApiResponse<object>.ErrorResponse("Category not found"));

        return Ok(ApiResponse<CategoryResponse>.SuccessResponse(category));
    }

    /// <summary>
    /// Create a custom category
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<CategoryResponse>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] CreateCategoryRequest request)
    {
        var userId = GetUserId();

        var category = new Category
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Name = request.Name,
            Description = request.Description,
            Icon = request.Icon,
            Color = request.Color,
            Type = request.Type,
            ParentCategoryId = request.ParentCategoryId,
            IsSystem = false,
            IsActive = true,
            SortOrder = 100,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.Categories.Add(category);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Category created: {CategoryId} by User: {UserId}", category.Id, userId);

        var response = new CategoryResponse(
            category.Id,
            category.Name,
            category.Description,
            category.Icon,
            category.Color,
            category.Type,
            category.Type.ToString(),
            category.ParentCategoryId,
            null,
            category.IsSystem,
            category.IsActive,
            category.SortOrder,
            0
        );

        return CreatedAtAction(nameof(GetById), new { id = category.Id },
            ApiResponse<CategoryResponse>.SuccessResponse(response, "Category created"));
    }

    /// <summary>
    /// Update a custom category
    /// </summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateCategoryRequest request)
    {
        var userId = GetUserId();
        
        var category = await _context.Categories
            .FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId);

        if (category == null)
            return NotFound(ApiResponse<object>.ErrorResponse("Category not found"));

        if (category.IsSystem)
            return BadRequest(ApiResponse<object>.ErrorResponse("Cannot modify system categories"));

        category.Name = request.Name;
        category.Description = request.Description;
        category.Icon = request.Icon;
        category.Color = request.Color;
        category.IsActive = request.IsActive;
        category.SortOrder = request.SortOrder;
        category.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return Ok(ApiResponse<object>.SuccessResponse(null!, "Category updated"));
    }

    /// <summary>
    /// Delete a custom category
    /// </summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Delete(Guid id)
    {
        var userId = GetUserId();
        
        var category = await _context.Categories
            .FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId);

        if (category == null)
            return NotFound(ApiResponse<object>.ErrorResponse("Category not found"));

        if (category.IsSystem)
            return BadRequest(ApiResponse<object>.ErrorResponse("Cannot delete system categories"));

        // Check if category is used
        var hasTransactions = await _context.Transactions
            .AnyAsync(t => t.CategoryId == id);

        if (hasTransactions)
        {
            // Soft delete
            category.IsActive = false;
            category.UpdatedAt = DateTime.UtcNow;
        }
        else
        {
            _context.Categories.Remove(category);
        }

        await _context.SaveChangesAsync();

        return Ok(ApiResponse<object>.SuccessResponse(null!, "Category deleted"));
    }

    private Guid GetUserId()
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.Parse(userIdClaim!);
    }
}
