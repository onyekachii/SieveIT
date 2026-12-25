using SeiveIT.Entities;
using SeiveIT.Models;
using SQLite;
using System.Linq.Expressions;

namespace SeiveIT.Repository.Interface
{
    public interface IRepositoryBase<T> where T : BaseEntity, new()
    {
        Task<List<T>> FindAll(int page, int limit);
        Task<T?> FindById(long id);
        Task<PagedResult<T>> FindPage(string? where, object[] args, string orderBy, int page, int limit);
        Task RunInTransactionAsync(Action<SQLiteConnection> action);
        AsyncTableQuery<T> FindByCondition(Expression<Func<T, bool>> expression);
        Task CreateAsync(T entity);
        Task UpdateAsync(T entity);
        Task<int> DeleteAsync(T entity);
        Task DeleteAllAsync(List<T> entity);
        Task Upsert(T entity);
        Task UpsertAll(List<T> entity);
    }
}
