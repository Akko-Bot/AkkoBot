using DSharpPlus.Clients;
using DSharpPlus.Commands;
using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;

namespace AkkoBot.Core.Logging.Models;

/// <summary>
/// Defines all arguments for message log templates.
/// </summary>
public sealed partial record CommandLogArguments
{
    private static readonly Regex _argumentRegex = GenerateArgumentRegex();
    private static readonly PropertyInfo[] _classProperties = typeof(CommandLogArguments).GetProperties();

    /// <summary>
    /// The shard Id where the command was executed.
    /// </summary>
    public int ShardId { get; }

    /// <summary>
    /// The name of the user who executed the command.
    /// </summary>
    public string Username { get; }

    /// <summary>
    /// The Id of the user who executed the command.
    /// </summary>
    public ulong UserId { get; }

    /// <summary>
    /// The name of the guild the command was executed in.
    /// </summary>
    public string GuildName { get; }

    /// <summary>
    /// The Id of the guild the command was executed in.
    /// </summary>
    public ulong? GuildId { get; }

    /// <summary>
    /// The name of the channel the command was executed in.
    /// </summary>
    public string ChannelName { get; }

    /// <summary>
    /// The Id of the channel the command was executed in.
    /// </summary>
    public ulong ChannelId { get; }

    /// <summary>
    /// The command that was executed.
    /// </summary>
    public string Command { get; }

    /// <summary>
    /// The exception that the command generated or
    /// <see cref="string.Empty"/> if there was no exception.
    /// </summary>
    public string CommandException { get; } = string.Empty;

    /// <summary>
    /// Groups all arguments for message log templates.
    /// </summary>
    /// <param name="context">The context the bot command.</param>
    /// <param name="exception">The exception thrown by the command.</param>
    public CommandLogArguments(CommandContext context, Exception exception) : this(context)
        => CommandException = Environment.NewLine + AnsiColor.Red + exception;

    /// <summary>
    /// Groups all arguments for message log templates.
    /// </summary>
    /// <param name="context">The context the bot command.</param>
    public CommandLogArguments(CommandContext context)
    {
        ShardId = GetShardId(context);
        Username = context.User.Username;
        UserId = context.User.Id;
        GuildName = context.Guild?.Name ?? "Private";
        GuildId = context.Guild?.Id;
        ChannelName = context.Channel.Name ?? "Private";
        ChannelId = context.Channel.Id;
        Command = $"{context.Command.Name} {string.Join(' ', context.Arguments.Select(x => x.Value))}";
    }

    /// <summary>
    /// Gets the state of a log that uses the specified message log template.
    /// </summary>
    /// <param name="logTemplate">The message log template.</param>
    /// <returns>The arguments used in the template, by name, and the template itself.</returns>
    public IReadOnlyDictionary<string, object?> GetLogState(string logTemplate)
    {
        var names = _argumentRegex.Matches(logTemplate)
            .Select(x => x.Groups[1].Value);

        var state = _classProperties
            .IntersectBy(names, x => x.Name)
            .ToDictionary(x => x.Name, x => x.GetValue(this));

        // Logging providers look for the template under this name.
        state.Add("{OriginalFormat}", logTemplate);

        return state;
    }

    /// <summary>
    /// Replaces the placeholders of a message log template with the arguments they refer to.
    /// </summary>
    /// <param name="logTemplate">The message log template.</param>
    /// <returns>The log message.</returns>
    public string Format(string logTemplate)
    {
        var arguments = GetLogState(logTemplate);

        return _argumentRegex.Replace(
            logTemplate,
            x => arguments.TryGetValue(x.Groups[1].Value, out var value)
                ? Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty
                : x.Value
        );
    }

    /// <summary>
    /// Gets the Id of the shard that received the command.
    /// </summary>
    /// <param name="context">The command context.</param>
    /// <returns>The shard Id.</returns>
    private static int GetShardId(CommandContext context)
    {
        // Direct messages are always sent to the first shard.
        return (context.Guild is null)
            ? 0
            : DSharpPlus.Utilities.GetShardId(context.Guild.Id, context.ServiceProvider.GetRequiredService<IShardOrchestrator>().TotalShardCount);
    }

    [GeneratedRegex(@"{(\w+)}", RegexOptions.IgnoreCase)]
    private static partial Regex GenerateArgumentRegex();
}