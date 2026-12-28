using System.Collections;
using System.Collections.Concurrent;
using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Npgsql;
using Testcontainers.PostgreSql;

namespace JsonApiToolkit.Tests.Integration;

[CollectionDefinition(Name)]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>
{
    public const string Name = "Postgres";
}

/// <summary>
/// Additional Postgres collections so xUnit runs their test classes in parallel.
/// </summary>
[CollectionDefinition(Name2)]
public sealed class PostgresCollection2 : ICollectionFixture<PostgresFixture>
{
    public const string Name2 = "Postgres2";
}

[CollectionDefinition(Name3)]
public sealed class PostgresCollection3 : ICollectionFixture<PostgresFixture>
{
    public const string Name3 = "Postgres3";
}

/// <summary>
/// Starts one Postgres container for the test run and records executed SQL commands.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder(
        "postgres:17-alpine"
    ).Build();

    public CommandRecorder Commands { get; } = new();

    public Task InitializeAsync() => _container.StartAsync();

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();

    /// <summary>
    /// Creates an empty database in the container and returns its connection string.
    /// </summary>
    public async Task<string> CreateDatabaseAsync()
    {
        string databaseName = $"test_{Guid.NewGuid():N}";
        string connectionString = _container.GetConnectionString();

        await using (NpgsqlConnection connection = new(connectionString))
        {
            await connection.OpenAsync();
            await using NpgsqlCommand command = new(
                $"CREATE DATABASE \"{databaseName}\"",
                connection
            );
            await command.ExecuteNonQueryAsync();
        }

        return new NpgsqlConnectionStringBuilder(connectionString)
        {
            Database = databaseName,
        }.ConnectionString;
    }
}

/// <summary>
/// Records the SQL text and rows read of each executed command.
/// </summary>
public sealed class CommandRecorder : DbCommandInterceptor
{
    private readonly ConcurrentQueue<RecordedCommand> _commands = new();
    private readonly ConcurrentDictionary<DbCommand, RecordedCommand> _pending = new();

    public IReadOnlyList<string> Commands => [.. _commands.Select(command => command.Sql)];

    public void Clear()
    {
        while (_commands.TryDequeue(out _)) { }
        _pending.Clear();
    }

    /// <summary>
    /// Returns a snapshot of the recorded commands with their row counts.
    /// </summary>
    public IReadOnlyList<RecordedCommand> Snapshot() => [.. _commands];

    public override InterceptionResult<DbDataReader> ReaderExecuting(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result
    )
    {
        RecordReaderCommand(command);
        return result;
    }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default
    )
    {
        RecordReaderCommand(command);
        return ValueTask.FromResult(result);
    }

    public override DbDataReader ReaderExecuted(
        DbCommand command,
        CommandExecutedEventData eventData,
        DbDataReader result
    ) => WrapReader(command, result);

    public override ValueTask<DbDataReader> ReaderExecutedAsync(
        DbCommand command,
        CommandExecutedEventData eventData,
        DbDataReader result,
        CancellationToken cancellationToken = default
    ) => ValueTask.FromResult(WrapReader(command, result));

    public override InterceptionResult<object> ScalarExecuting(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<object> result
    )
    {
        Record(command.CommandText);
        return result;
    }

    public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<object> result,
        CancellationToken cancellationToken = default
    )
    {
        Record(command.CommandText);
        return ValueTask.FromResult(result);
    }

    public override InterceptionResult<int> NonQueryExecuting(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<int> result
    )
    {
        Record(command.CommandText);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default
    )
    {
        Record(command.CommandText);
        return ValueTask.FromResult(result);
    }

    private static bool IsQuery(string sql)
    {
        ReadOnlySpan<char> text = sql.AsSpan().TrimStart();
        return text.StartsWith("SELECT", StringComparison.OrdinalIgnoreCase)
            || text.StartsWith("WITH", StringComparison.OrdinalIgnoreCase);
    }

    private void Record(string sql) => _commands.Enqueue(new RecordedCommand { Sql = sql });

    private void RecordReaderCommand(DbCommand command)
    {
        RecordedCommand recorded = new() { Sql = command.CommandText };
        _commands.Enqueue(recorded);
        _pending[command] = recorded;
    }

    private DbDataReader WrapReader(DbCommand command, DbDataReader result)
    {
        if (
            _pending.TryRemove(command, out RecordedCommand? recorded)
            && IsQuery(command.CommandText)
        )
            return new RowCountingDbDataReader(result, recorded);

        return result;
    }
}

/// <summary>
/// A recorded SQL command and the number of rows read from it.
/// </summary>
public sealed class RecordedCommand
{
    private long _rowsRead;

    public required string Sql { get; init; }

    public long RowsRead => Interlocked.Read(ref _rowsRead);

    internal void IncrementRowsRead() => Interlocked.Increment(ref _rowsRead);
}

/// <summary>
/// Wraps a data reader and counts the rows read from it.
/// </summary>
internal sealed class RowCountingDbDataReader : DbDataReader
{
    private readonly DbDataReader _inner;
    private readonly RecordedCommand _command;

    public RowCountingDbDataReader(DbDataReader inner, RecordedCommand command)
    {
        _inner = inner;
        _command = command;
    }

    public override int Depth => _inner.Depth;
    public override int FieldCount => _inner.FieldCount;
    public override bool HasRows => _inner.HasRows;
    public override bool IsClosed => _inner.IsClosed;
    public override int RecordsAffected => _inner.RecordsAffected;
    public override object this[int ordinal] => _inner[ordinal];
    public override object this[string name] => _inner[name];

    public override bool Read()
    {
        bool hasRow = _inner.Read();
        if (hasRow)
            _command.IncrementRowsRead();
        return hasRow;
    }

    public override async Task<bool> ReadAsync(CancellationToken cancellationToken)
    {
        bool hasRow = await _inner.ReadAsync(cancellationToken);
        if (hasRow)
            _command.IncrementRowsRead();
        return hasRow;
    }

    public override bool NextResult() => _inner.NextResult();

    public override Task<bool> NextResultAsync(CancellationToken cancellationToken) =>
        _inner.NextResultAsync(cancellationToken);

    public override void Close() => _inner.Close();

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _inner.Dispose();
        base.Dispose(disposing);
    }

    public override ValueTask DisposeAsync() => _inner.DisposeAsync();

    public override IEnumerator GetEnumerator() => ((IEnumerable)_inner).GetEnumerator();

    public override bool GetBoolean(int ordinal) => _inner.GetBoolean(ordinal);

    public override byte GetByte(int ordinal) => _inner.GetByte(ordinal);

    public override long GetBytes(
        int ordinal,
        long dataOffset,
        byte[]? buffer,
        int bufferOffset,
        int length
    ) => _inner.GetBytes(ordinal, dataOffset, buffer, bufferOffset, length);

    public override char GetChar(int ordinal) => _inner.GetChar(ordinal);

    public override long GetChars(
        int ordinal,
        long dataOffset,
        char[]? buffer,
        int bufferOffset,
        int length
    ) => _inner.GetChars(ordinal, dataOffset, buffer, bufferOffset, length);

    public override string GetDataTypeName(int ordinal) => _inner.GetDataTypeName(ordinal);

    public override DateTime GetDateTime(int ordinal) => _inner.GetDateTime(ordinal);

    public override decimal GetDecimal(int ordinal) => _inner.GetDecimal(ordinal);

    public override double GetDouble(int ordinal) => _inner.GetDouble(ordinal);

    public override Type GetFieldType(int ordinal) => _inner.GetFieldType(ordinal);

    public override float GetFloat(int ordinal) => _inner.GetFloat(ordinal);

    public override Guid GetGuid(int ordinal) => _inner.GetGuid(ordinal);

    public override short GetInt16(int ordinal) => _inner.GetInt16(ordinal);

    public override int GetInt32(int ordinal) => _inner.GetInt32(ordinal);

    public override long GetInt64(int ordinal) => _inner.GetInt64(ordinal);

    public override string GetName(int ordinal) => _inner.GetName(ordinal);

    public override int GetOrdinal(string name) => _inner.GetOrdinal(name);

    public override string GetString(int ordinal) => _inner.GetString(ordinal);

    public override object GetValue(int ordinal) => _inner.GetValue(ordinal);

    public override int GetValues(object[] values) => _inner.GetValues(values);

    public override bool IsDBNull(int ordinal) => _inner.IsDBNull(ordinal);

    public override Task<bool> IsDBNullAsync(int ordinal, CancellationToken cancellationToken) =>
        _inner.IsDBNullAsync(ordinal, cancellationToken);

    public override T GetFieldValue<T>(int ordinal) => _inner.GetFieldValue<T>(ordinal);

    public override Task<T> GetFieldValueAsync<T>(
        int ordinal,
        CancellationToken cancellationToken
    ) => _inner.GetFieldValueAsync<T>(ordinal, cancellationToken);
}
