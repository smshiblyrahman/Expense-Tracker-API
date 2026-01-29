using System.Text;
using ExpenseTracker.Core.DTOs.Common;
using ExpenseTracker.Core.DTOs.Reports;
using ExpenseTracker.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ExpenseTracker.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class ReportsController : ControllerBase
{
    private readonly IReportRepository _reportRepository;
    private readonly ILogger<ReportsController> _logger;

    public ReportsController(
        IReportRepository reportRepository,
        ILogger<ReportsController> logger)
    {
        _reportRepository = reportRepository;
        _logger = logger;
    }

    /// <summary>
    /// Get dashboard summary with all key metrics
    /// </summary>
    [HttpGet("dashboard")]
    [ProducesResponseType(typeof(ApiResponse<DashboardSummary>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDashboardSummary(
        [FromQuery] DateOnly? startDate = null,
        [FromQuery] DateOnly? endDate = null)
    {
        var userId = GetUserId();
        var summary = await _reportRepository.GetDashboardSummaryAsync(userId, startDate, endDate);
        return Ok(ApiResponse<DashboardSummary>.SuccessResponse(summary));
    }

    /// <summary>
    /// Get income vs expense report with grouping
    /// </summary>
    [HttpGet("income-expense")]
    [ProducesResponseType(typeof(ApiResponse<IncomeExpenseReport>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetIncomeExpenseReport(
        [FromQuery] DateOnly startDate,
        [FromQuery] DateOnly endDate,
        [FromQuery] string groupBy = "Month")
    {
        var userId = GetUserId();
        var report = await _reportRepository.GetIncomeExpenseReportAsync(
            userId, startDate, endDate, groupBy);
        
        return Ok(ApiResponse<IncomeExpenseReport>.SuccessResponse(report));
    }

    /// <summary>
    /// Get category analysis with breakdown
    /// </summary>
    [HttpGet("category-analysis")]
    [ProducesResponseType(typeof(ApiResponse<CategoryAnalysis>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCategoryAnalysis(
        [FromQuery] DateOnly startDate,
        [FromQuery] DateOnly endDate,
        [FromQuery] byte transactionType = 2)
    {
        var userId = GetUserId();
        var analysis = await _reportRepository.GetCategoryAnalysisAsync(
            userId, startDate, endDate, transactionType);
        
        return Ok(ApiResponse<CategoryAnalysis>.SuccessResponse(analysis));
    }

    /// <summary>
    /// Get spending trends over time
    /// </summary>
    [HttpGet("spending-trends")]
    [ProducesResponseType(typeof(ApiResponse<SpendingTrends>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSpendingTrends([FromQuery] int months = 12)
    {
        var userId = GetUserId();
        var trends = await _reportRepository.GetSpendingTrendsAsync(userId, months);
        return Ok(ApiResponse<SpendingTrends>.SuccessResponse(trends));
    }

    /// <summary>
    /// Get payee/merchant analysis
    /// </summary>
    [HttpGet("payee-analysis")]
    [ProducesResponseType(typeof(ApiResponse<PayeeAnalysis>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPayeeAnalysis(
        [FromQuery] DateOnly startDate,
        [FromQuery] DateOnly endDate,
        [FromQuery] int topN = 10)
    {
        var userId = GetUserId();
        var analysis = await _reportRepository.GetPayeeAnalysisAsync(
            userId, startDate, endDate, topN);
        
        return Ok(ApiResponse<PayeeAnalysis>.SuccessResponse(analysis));
    }

    /// <summary>
    /// Export transactions to CSV
    /// </summary>
    [HttpGet("export/transactions")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> ExportTransactions(
        [FromQuery] DateOnly startDate,
        [FromQuery] DateOnly endDate)
    {
        var userId = GetUserId();
        
        // Get all transactions for the period
        var summary = await _reportRepository.GetDashboardSummaryAsync(userId, startDate, endDate);
        
        // Generate CSV content
        var csv = GenerateTransactionsCsv(summary.RecentTransactions);
        
        var fileName = $"transactions_{startDate:yyyyMMdd}_{endDate:yyyyMMdd}.csv";
        return File(Encoding.UTF8.GetBytes(csv), "text/csv", fileName);
    }

    private static string GenerateTransactionsCsv(List<RecentTransaction> transactions)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Date,Type,Category,Description,Amount,Account");
        
        foreach (var t in transactions)
        {
            var type = t.Type == 1 ? "Income" : t.Type == 2 ? "Expense" : "Transfer";
            sb.AppendLine($"{t.TransactionDate},{type},{t.CategoryName}," +
                $"\"{t.Description?.Replace("\"", "\"\"")}\",{t.Amount},{t.AccountName}");
        }
        
        return sb.ToString();
    }

    private Guid GetUserId()
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.Parse(userIdClaim!);
    }
}
