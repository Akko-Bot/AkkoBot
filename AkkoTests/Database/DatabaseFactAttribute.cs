using System;
using System.IO;
using System.Linq;
using Xunit;

namespace AkkoTests.Database;

/// <summary>
/// Marks a test that needs the PostgreSQL server the bot is configured to use.
/// It is skipped if the bot has no credentials file, which is the case on CI.
/// </summary>
public sealed class DatabaseFactAttribute : FactAttribute
{
    /// <summary>
    /// The path to the bot's most recent credentials file, <see langword="null"/> if there isn't one.
    /// </summary>
    internal static string CredentialsPath { get; } = FindCredentials();

    public DatabaseFactAttribute()
    {
        if (CredentialsPath is null)
            Skip = "This test needs a credentials file in the output directory of AkkoBot.";
    }

    private static string FindCredentials()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        // Find the root of the repository
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "AkkoBot.sln")))
            directory = directory.Parent;

        var outputDirectory = new DirectoryInfo(Path.Combine(directory?.FullName ?? string.Empty, "AkkoBot", "bin"));

        return (directory is null || !outputDirectory.Exists)
            ? null
            : outputDirectory.EnumerateFiles("credentials.yaml", SearchOption.AllDirectories)
                .MaxBy(x => x.LastWriteTimeUtc)
                ?.FullName;
    }
}
