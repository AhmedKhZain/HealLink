using Common.ResultOf;

namespace healLink.Application.Common.Interfaces.Service;

public interface IUnitOfWork
{
    Task CommitChangesAsync();
    Task StartTransactionAsync();
    Task CommitTransactionAsync();
    Task RollbackTransactionAsync();
    Task<ResultOf<Done>> ExecuteInTransactionAsync(Func<Task> action);
    Task<ResultOf<Done>> ExecuteInTransactionAsync(params Func<Task>[] actions);

}
