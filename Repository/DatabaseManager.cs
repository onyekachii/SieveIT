using SeiveIT.Entities;
using SQLite;

namespace SeiveIT.Repository
{
    public class DatabaseManager
    {
        private readonly string _dbPath;
        private readonly Lazy<Task<SQLiteAsyncConnection>> _connection;
        private SQLiteOpenFlags CreationFlags { get; } = SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.SharedCache | SQLiteOpenFlags.FullMutex;
        public DatabaseManager(string dbPath)
        {
            _dbPath = dbPath;
            _connection = new Lazy<Task<SQLiteAsyncConnection>>(OpenAsync);
            _ = GetConnectionAsync();
        }

        public Task<SQLiteAsyncConnection> GetConnectionAsync() => _connection.Value;

        private async Task<SQLiteAsyncConnection> OpenAsync()
        {
            var connection = new SQLiteAsyncConnection(_dbPath, CreationFlags);
            //await connection.ExecuteAsync("PRAGMA foreign_keys = ON;").ConfigureAwait(false);
            await connection.CreateTableAsync<Project>().ConfigureAwait(false);
            await connection.CreateTableAsync<Outcrop>().ConfigureAwait(false);
            await connection.CreateTableAsync<SeiveData>().ConfigureAwait(false);
            return connection;
        }
    }
}
