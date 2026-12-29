using AkkoCore.Core;
using AkkoCore.Core.Common;
using LinqToDB.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace AkkoBot;

internal static class Program
{
    /// <summary>
    /// How long the bot has to clean up after itself before the program moves on.
    /// </summary>
    /// <remarks>Closing the connection to Discord can hang indefinitely.</remarks>
    private static readonly TimeSpan _cleanupLimit = TimeSpan.FromSeconds(8);

    // Entry point.
    private static void Main()
    {
        // Print the process ID
        Console.WriteLine($"Pid: {Environment.ProcessId}");

        // LinqToDB initialization
        LinqToDBForEFTools.Initialize();

        // Start the bot.
        BotExitReason exitReason;

        do
        {
            exitReason = RunBot();
        } while (exitReason is BotExitReason.Restart);

        // Pending connections must not keep the process alive
        Environment.Exit((exitReason is BotExitReason.Failure) ? 1 : 0);
    }

    /// <summary>
    /// Runs the bot until it stops and cleans up after it.
    /// </summary>
    /// <returns>The reason why the bot stopped running.</returns>
    private static BotExitReason RunBot()
    {
        var bot = new Bot(new CancellationTokenSource());
        var exitReason = bot.RunAsync().ConfigureAwait(false).GetAwaiter().GetResult();

        try
        {
            Task.Run(bot.Dispose).Wait(_cleanupLimit);
        }
        catch (AggregateException ex)
        {
            Console.WriteLine($"An error has occurred while closing the bot: {ex.InnerException?.Message}");
        }

        return exitReason;
    }
}