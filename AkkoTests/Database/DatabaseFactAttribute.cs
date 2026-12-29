using System;
using Xunit;

namespace AkkoTests.Database;

/// <summary>
/// Marks a test that needs a PostgreSQL server. It is skipped if there isn't one available.
/// </summary>
public sealed class DatabaseFactAttribute : FactAttribute
{
    private const string _variable = "AKKOBOT_TEST_DATABASE";

    /// <summary>
    /// The connection string of the server, <see langword="null"/> if it is not available.
    /// </summary>
    internal static string ConnectionString { get; } = Environment.GetEnvironmentVariable(_variable);

    public DatabaseFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            Skip = $"Set {_variable} to the connection string of a PostgreSQL server to run this test.";
    }
}
