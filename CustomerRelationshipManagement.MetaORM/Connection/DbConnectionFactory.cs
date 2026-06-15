using CustomerRelationshipManagement.Core.Settings;
using Microsoft.Data.SqlClient;
using Npgsql;
using System.Data;

namespace CustomerRelationshipManagement.MetaORM.Connection
{
    /// <summary>
    /// Creates IDbConnection instances for the configured database engine
    /// (SQL Server or PostgreSQL).  Registered as Singleton.
    /// </summary>
    public class DbConnectionFactory : IDisposable
    {
        private readonly DatabaseSettings _settings;
        private IDbConnection _metadataConnection;
        private IDbConnection _dataConnection;
        private readonly SemaphoreSlim _lock = new(1, 1);

        public DbConnectionFactory(DatabaseSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public async Task<IDbConnection> GetMetadataConnectionAsync()
        {
            if (_metadataConnection == null)
            {
                await _lock.WaitAsync();
                try { _metadataConnection ??= CreateConnection(_settings.MetadataConnectionString); }
                finally { _lock.Release(); }
            }

            if (_metadataConnection.State != ConnectionState.Open)
                _metadataConnection.Open();

            return _metadataConnection;
        }

        public async Task<IDbConnection> GetDataConnectionAsync()
        {
            if (_dataConnection == null)
            {
                await _lock.WaitAsync();
                try { _dataConnection ??= CreateConnection(_settings.DataConnectionString); }
                finally { _lock.Release(); }
            }

            if (_dataConnection.State != ConnectionState.Open)
                _dataConnection.Open();

            return _dataConnection;
        }

        public IDbConnection CreateNewMetadataConnection() => CreateConnection(_settings.MetadataConnectionString);
        public IDbConnection CreateNewDataConnection() => CreateConnection(_settings.DataConnectionString);

        /// <summary>
        /// Open a fresh, ready-to-use scoped connection (caller must dispose it).
        /// Used by the DI factory in ServiceCollectionExtensions.
        /// </summary>
        public IDbConnection CreateOpenedConnection()
        {
            var conn = CreateConnection(_settings.MetadataConnectionString);
            conn.Open();
            return conn;
        }

        public async Task<bool> TestConnectionAsync()
        {
            try
            {
                using var conn = CreateNewMetadataConnection();
                conn.Open();
                return conn.State == ConnectionState.Open;
            }
            catch { return false; }
        }

        private IDbConnection CreateConnection(string connectionString)
        {
            return (_settings.DatabaseType ?? "SqlServer").ToLowerInvariant() switch
            {
                "postgresql" or "postgres" => new NpgsqlConnection(connectionString),
                _ => new SqlConnection(connectionString)
            };
        }

        public void Dispose()
        {
            _metadataConnection?.Dispose();
            _dataConnection?.Dispose();
            _lock?.Dispose();
        }
    }
}
