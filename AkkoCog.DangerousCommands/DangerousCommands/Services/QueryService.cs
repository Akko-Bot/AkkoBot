using AkkoCore.Commands.Attributes;
using AkkoCore.Extensions;
using AkkoCore.Services.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

namespace AkkoCog.DangerousCommands.DangerousCommands.Services;

/// <summary>
/// Groups utility methods for querying the database manually.
/// </summary>
[CommandService(ServiceLifetime.Singleton)]
public sealed class QueryService
{
    // TODO: I may need to, in the future, specify which database needs to be queried
    private readonly IServiceScopeFactory _scopeFactory;

    public QueryService(IServiceScopeFactory scopeFactory)
        => _scopeFactory = scopeFactory;

    /// <summary>
    /// Runs any non-SELECT query on the database.
    /// </summary>
    /// <param name="query"></param>
    /// <returns>The amount of rows affected and time, in milliseconds, the query took to run.</returns>
    /// <exception cref="PostgresException">Occurs when the query is invalid or when it tries to fetch data that does not exist.</exception>
    public async Task<(int, double)> RunExecQueryAsync(string query)
    {
        using var scope = _scopeFactory.GetRequiredScopedService<AkkoDbContext>(out var db);

        var clock = Stopwatch.StartNew();
        var rows = await db.Database.ExecuteSqlRawAsync(query);
        clock.Stop();

        return (rows, clock.Elapsed.TotalMilliseconds);
    }

    /// <summary>
    /// Runs a SELECT query on the database.
    /// </summary>
    /// <param name="query">The SQL query to be run.</param>
    /// <returns>The columns and rows from the resulting query and the time it took to run.</returns>
    /// <exception cref="PostgresException">Occurs when the query is invalid or when it tries to fetch data that does not exist.</exception>
    public async Task<QueryResult> RunSelectQueryAsync(string query)
    {
        var rows = new List<string[]>();

        // Open database connection for manual read
        using var scope = _scopeFactory.GetRequiredScopedService<AkkoDbContext>(out var db);

        // EF Core's own connection can't read arrays that contain null values
        var connectionString = new NpgsqlConnectionStringBuilder(db.Database.GetConnectionString())
        {
            ArrayNullabilityMode = ArrayNullabilityMode.PerInstance
        };

        await using var connection = new NpgsqlConnection(connectionString.ConnectionString);
        await connection.OpenAsync();

        using var command = connection.CreateCommand();
        command.CommandText = query;

        var clock = Stopwatch.StartNew();   // Start counting query execution time.
        using var reader = await command.ExecuteReaderAsync();

        // Get the column names
        var columns = Enumerable.Range(0, reader.FieldCount)
            .Select(reader.GetName)
            .ToArray();

        // Get the row values
        while (await reader.ReadAsync())
        {
            var values = new object[reader.FieldCount];
            reader.GetValues(values);

            rows.Add(values.Select(FormatValue).ToArray());
        }

        clock.Stop();   // Stop counting query execution time.

        return new(columns, rows, clock.Elapsed.TotalMilliseconds);
    }

    /// <summary>
    /// Converts a database value to text.
    /// </summary>
    /// <param name="value">The value to be converted.</param>
    /// <returns>The text representation of the value.</returns>
    private static string FormatValue(object value)
    {
        return (value is ICollection collection)
            ? '{' + string.Join(", ", collection.Cast<object?>().Select(x => x ?? "NULL")) + '}'
            : value.ToString() ?? string.Empty;
    }
}