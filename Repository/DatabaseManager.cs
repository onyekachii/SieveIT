using SeiveIT.Entities;
using SQLite;

namespace SeiveIT.Repository
{
    public class DatabaseManager
    {
        private readonly string _dbPath;
        // The connection is only handed out once the tables exist. Every caller awaits this single
        // task, so a query can never run before CreateTable has finished (previously the second caller
        // got the connection immediately while the first was still creating tables, which failed with
        // "no such table" on a fresh install).
        private readonly Lazy<Task<SQLiteAsyncConnection>> _connection;
        private SQLiteOpenFlags CreationFlags { get; } = SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.SharedCache | SQLiteOpenFlags.FullMutex;
        public DatabaseManager(string dbPath)
        {
            _dbPath = dbPath;
            _connection = new Lazy<Task<SQLiteAsyncConnection>>(OpenAsync);
            _ = GetConnectionAsync();   // start warming up; callers still wait for it to finish
        }

        public Task<SQLiteAsyncConnection> GetConnectionAsync() => _connection.Value;

        // ConfigureAwait(false) throughout: callers may block on this task (RepositoryBase constructor),
        // so it must never need the UI thread to continue.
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
