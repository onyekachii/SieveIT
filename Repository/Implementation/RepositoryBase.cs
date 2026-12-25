using SeiveIT.Entities;
using SeiveIT.Models;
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

    async Task InitAsync() => _connection = await _dbManager.GetConnectionAsync().ConfigureAwait(false);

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

    public async Task<T?> FindById(long id) => await _connection.FindAsync<T>(id);

    public async Task<PagedResult<T>> FindPage(string? where, object[] args, string orderBy, int page, int limit)
    {
        var table = (await _connection.GetMappingAsync<T>()).TableName;
        var filter = string.IsNullOrEmpty(where) ? string.Empty : $" WHERE {where}";
        var total = await _connection.ExecuteScalarAsync<int>($"SELECT COUNT(*) FROM \"{table}\"{filter}", args);
        var items = await _connection.QueryAsync<T>(
            $"SELECT * FROM \"{table}\"{filter} ORDER BY {orderBy} LIMIT ? OFFSET ?",
            [.. args, limit, page * limit]);
        return new PagedResult<T>(items, total);
    }

    public Task RunInTransactionAsync(Action<SQLiteConnection> action) => _connection.RunInTransactionAsync(action);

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
