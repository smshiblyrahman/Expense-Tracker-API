namespace ExpenseTracker.Core.Interfaces;

public interface IUnitOfWork : IDisposable
{
    ITransactionRepository Transactions { get; }
    IBudgetRepository Budgets { get; }
    IReportRepository Reports { get; }
    
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task BeginTransactionAsync(CancellationToken cancellationToken = default);
    Task CommitTransactionAsync(CancellationToken cancellationToken = default);
    Task RollbackTransactionAsync(CancellationToken cancellationToken = default);
}
