using SeiveIT.Entities;
using SeiveIT.Repository.Interface;
using SQLite;
using System.Linq.Expressions;

namespace SeiveIT.Repository.Implementation;

internal abstract class RepositoryBase<T> : IRepositoryBase<T> where T : BaseEntity, new()
{
    DatabaseManager _dbManager;
    SQLiteAsyncConnection _connection;

    protected RepositoryBase(DatabaseManager dbManager)
    {
        _dbManager = dbManager;
        InitAsync().Wait();
    }

    async Task InitAsync() => _connection = await _dbManager.GetConnectionAsync();

    public async Task CreateAsync(T entity)
    {        
        await _connection.InsertAsync(entity);
    }

    public async Task<int> DeleteAsync(T entity) => await _connection.DeleteAsync(entity);

    public async Task DeleteAllAsync(List<T> entity)
    {
        foreach (var e in entity)
        {
            await _connection.DeleteAsync(e);
        }
    }

    public async Task<List<T>> FindAll(int page, int limit)
    {
                return await _connection.Table<T>().Skip(page * limit).Take(limit).ToListAsync();
        }
    public AsyncTableQuery<T> FindByCondition(Expression<Func<T, bool>> expression) => _connection.Table<T>().Where(expression);

    public async Task UpdateAsync(T entity) => await _connection.UpdateAsync(entity);

    public async Task Upsert(T entity) 
    {
        if (entity.Id > 0)
            await _connection.UpdateAsync(entity);
        else
            await _connection.InsertAsync(entity);
    }

    public async Task UpsertAll(List<T> entity)
    {
        // Runs inside one transaction on the transaction's own connection, in order, and finishes
        // before the task completes. (The previous version used async lambdas inside List.ForEach, which
        // are fire-and-forget: the transaction ended immediately and rows were written out of order,
        // possibly after Save had already reported success.)
        // SQLite-net assigns the new primary key back onto each inserted entity, so callers can
        // keep the ids and update rather than insert on the next save.
        await _connection.RunInTransactionAsync(conn =>
        {
            foreach (var item in entity)
            {
                if (item.Id > 0)
                {
                    item.UpdatedOn = DateTime.UtcNow;
                    conn.Update(item);
                }
                else
                {
                    item.CreatedOn = DateTime.UtcNow;
                    conn.Insert(item);
                }
            }
        });
    }
}
