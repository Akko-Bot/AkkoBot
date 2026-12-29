using AkkoCore.Commands.Attributes;
using AkkoCore.Core.Abstractions;
using AkkoCore.Services.Events.Abstractions;
using DSharpPlus;
using DSharpPlus.CommandsNext;
using DSharpPlus.EventArgs;
using DSharpPlus.SlashCommands;
using LinqToDB;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace AkkoCore.Services.Events;

/// <summary>
/// Defines the behavior the bot should have for specific user actions.
/// </summary>
[CommandService<IDiscordEventManager>(ServiceLifetime.Singleton)]
internal sealed class DiscordEventManager : IDiscordEventManager
{
    private readonly IStartupEventHandler _startup;
    private readonly IVoiceRoleConnectionHandler _voiceRoleHandler;
    private readonly IGuildLoadHandler _guildLoader;
    private readonly IGuildEventsHandler _guildEventsHandler;
    private readonly IGlobalEventsHandler _globalEventsHandler;
    private readonly ICommandLogHandler _cmdLogHandler;
    private readonly IGatekeepEventHandler _gatekeeper;
    private readonly IGuildLogEventHandler _guildLogger;
    private readonly ITagEventHandler _tagEventHandler;
    private readonly ICommandHandler _commandHandler;
    private readonly IInteractionEventsHandler _interactionEventHandler;
    private readonly IConnectionMonitor _connectionMonitor;
    private readonly DiscordShardedClient _shardedClient;

    public DiscordEventManager(IVoiceRoleConnectionHandler vcRoleHandler, IStartupEventHandler startup, IGuildLoadHandler guildLoader, IGuildEventsHandler guildEventsHandler,
        IGlobalEventsHandler globalEventsHandler, ICommandLogHandler cmdLogHandler, IGatekeepEventHandler gatekeeper, IGuildLogEventHandler guildLogger, ITagEventHandler tagEventsHandler,
        ICommandHandler commandHandler, IInteractionEventsHandler interactionEventsHandler, IConnectionMonitor connectionMonitor, DiscordShardedClient shardedClient)
    {
        _startup = startup;
        _voiceRoleHandler = vcRoleHandler;
        _guildLoader = guildLoader;
        _guildEventsHandler = guildEventsHandler;
        _globalEventsHandler = globalEventsHandler;
        _cmdLogHandler = cmdLogHandler;
        _gatekeeper = gatekeeper;
        _guildLogger = guildLogger;
        _tagEventHandler = tagEventsHandler;
        _commandHandler = commandHandler;
        _interactionEventHandler = interactionEventsHandler;
        _connectionMonitor = connectionMonitor;
        _shardedClient = shardedClient;
    }

    public void ManageCallbacks(Action<DiscordShardedClient> setter)
        => setter(_shardedClient);

    public void RegisterStartupEvents()
    {
        // Track the connection of each shard
        _shardedClient.Ready += SetShardOnlineAsync;
        _shardedClient.Resumed += SetShardOnlineAsync;
        _shardedClient.SocketOpened += SetShardOfflineAsync;
        _shardedClient.SocketClosed += SetShardOfflineAsync;
        _shardedClient.Zombied += SetShardZombiedAsync;

        // Create bot configs on ready, if there isn't one already
        _shardedClient.Ready += _startup.LoadInitialStateAsync;

        // Unregisters all disabled commands
        _shardedClient.Ready += _startup.UnregisterCommandsAsync;

        // Load playing statuses
        _shardedClient.Ready += _startup.InitializePlayingStatuses;

        // Initializes all timers
        _shardedClient.GuildDownloadCompleted += _startup.InitializeTimersAsync;

        // Save visible guilds on ready
        _shardedClient.GuildDownloadCompleted += _startup.SaveNewGuildsAsync;

        // Caches guild filtered words
        _shardedClient.GuildDownloadCompleted += _startup.CacheActiveGuildsAsync;

        // Executes startup commands
        _shardedClient.GuildDownloadCompleted += _startup.ExecuteStartupCommandsAsync;
    }

    public void RegisterDefaultEvents()
    {
        #region Log Events

        _shardedClient.MessageCreated += _guildLogger.CacheMessageOnCreationAsync;

        _shardedClient.MessageUpdated += _guildLogger.LogPinnedMessageAsync;

        _shardedClient.MessageUpdated += _guildLogger.LogUpdatedMessageAsync;

        _shardedClient.MessageDeleted += _guildLogger.LogDeletedMessageAsync;

        _shardedClient.MessagesBulkDeleted += _guildLogger.LogBulkDeletedMessagesAsync;

        _shardedClient.GuildEmojisUpdated += _guildLogger.LogEmojiCreateAsync;

        _shardedClient.GuildEmojisUpdated += _guildLogger.LogEmojiUpdateAsync;

        _shardedClient.GuildEmojisUpdated += _guildLogger.LogEmojiDeleteAsync;

        _shardedClient.InviteCreated += _guildLogger.LogCreatedInviteAsync;

        _shardedClient.InviteDeleted += _guildLogger.LogDeletedInviteAsync;

        _shardedClient.GuildBanAdded += _guildLogger.LogBannedUserAsync;

        _shardedClient.GuildBanRemoved += _guildLogger.LogUnbannedUserAsync;

        _shardedClient.GuildRoleCreated += _guildLogger.LogCreatedRoleAsync;

        _shardedClient.GuildRoleDeleted += _guildLogger.LogDeletedRoleAsync;

        _shardedClient.GuildRoleUpdated += _guildLogger.LogEditedRoleAsync;

        _shardedClient.ChannelCreated += _guildLogger.LogCreatedChannelAsync;

        _shardedClient.ChannelDeleted += _guildLogger.LogDeletedChannelAsync;

        _shardedClient.ChannelUpdated += _guildLogger.LogEditedChannelAsync;

        _shardedClient.ThreadCreated += _guildLogger.LogCreatedThreadAsync;

        _shardedClient.ThreadDeleted += _guildLogger.LogDeletedThreadAsync;

        _shardedClient.ThreadUpdated += _guildLogger.LogEditedThreadAsync;

        _shardedClient.VoiceStateUpdated += _guildLogger.LogVoiceStateConnectionAsync;

        _shardedClient.VoiceStateUpdated += _guildLogger.LogVoiceStateMoveAsync;

        _shardedClient.VoiceStateUpdated += _guildLogger.LogVoiceStateDisconnectionAsync;

        _shardedClient.GuildMemberAdded += _guildLogger.LogJoiningMemberAsync;

        _shardedClient.GuildMemberRemoved += _guildLogger.LogLeavingMemberAsync;

        _shardedClient.GuildMemberAdded += _guildLogger.LogJoiningAltAsync;

        _shardedClient.GuildMemberRemoved += _guildLogger.LogLeavingAltAsync;

        _shardedClient.GuildMemberUpdated += _guildLogger.LogMemberRoleAssignmentAsync;

        _shardedClient.GuildMemberUpdated += _guildLogger.LogMemberRoleRevokeAsync;

        _shardedClient.GuildMemberUpdated += _guildLogger.LogMemberNicknameChangeAsync;

        #endregion Log Events

        #region Bot Events

        // Count messages
        _shardedClient.MessageCreated += _globalEventsHandler.CountMessageAsync;

        // Handle commands
        _shardedClient.MessageCreated += _commandHandler.HandleCommandAsync;

        // Catch aliased commands and execute them
        _shardedClient.MessageCreated += _commandHandler.HandleCommandAliasAsync;

        // Save guild on join
        _shardedClient.GuildCreated += _guildLoader.AddGuildOnJoinAsync;

        // Decache guild on leave
        _shardedClient.GuildDeleted += _guildLoader.RemoveGuildOnLeaveAsync;

        // Punish alts
        _shardedClient.GuildMemberAdded += _gatekeeper.PunishAltAsync;

        // Sanitize username on join
        _shardedClient.GuildMemberAdded += _gatekeeper.SanitizeNameOnJoinAsync;

        // Sanitize nickname on update
        _shardedClient.GuildMemberUpdated += _gatekeeper.SanitizeNameOnUpdateAsync;

        // Send farewell message
        _shardedClient.GuildMemberRemoved += _gatekeeper.SendFarewellMessageAsync;

        // Send dm greet message
        _shardedClient.GuildMemberAdded += _gatekeeper.SendGreetDmMessageAsync;

        // Send greet message
        _shardedClient.GuildMemberAdded += _gatekeeper.SendGreetMessageAsync;

        // Prevent mute evasion
        _shardedClient.GuildMemberAdded += _guildEventsHandler.RemuteAsync;

        // Add join roles
        _shardedClient.GuildMemberAdded += _guildEventsHandler.AddJoinRolesAsync;

        // Prevent events from running for blacklisted users, channels and servers
        _shardedClient.MessageCreated += _globalEventsHandler.BlockBlacklistedAsync;

        // Voting for anonymous polls in the context channel
        _shardedClient.MessageCreated += _guildEventsHandler.PollVoteAsync;

        // Enables and disables channel slow mode
        _shardedClient.MessageCreated += _guildEventsHandler.AutoSlowmodeAsync;

        // Delete messages with filtered words
        _shardedClient.MessageCreated += _guildEventsHandler.FilterWordAsync;

        // Delete messages with server invites
        _shardedClient.MessageCreated += _guildEventsHandler.FilterInviteAsync;

        // Delete messages with stickers
        _shardedClient.MessageCreated += _guildEventsHandler.FilterStickerAsync;

        // Deletes messages that don't contain a certain type of content
        _shardedClient.MessageCreated += _guildEventsHandler.FilterContentAsync;

        // Assign role on channel join/leave
        _shardedClient.VoiceStateUpdated += _voiceRoleHandler.VoiceRoleAsync;

        // Send global tags
        _shardedClient.MessageCreated += _tagEventHandler.ExecuteGlobalTagAsync;

        // Send global emoji tags
        _shardedClient.MessageCreated += _tagEventHandler.ExecuteGlobalEmojiTagAsync;

        // Send guild tags
        _shardedClient.MessageCreated += _tagEventHandler.ExecuteGuildTagAsync;

        // Send guild emoji tags
        _shardedClient.MessageCreated += _tagEventHandler.ExecuteGuildEmojiTagAsync;

        #endregion Bot Events

        #region Interaction Events

        _shardedClient.InteractionCreated += _interactionEventHandler.RegisterNewInteractionAsync;

        _shardedClient.ComponentInteractionCreated += _interactionEventHandler.UpdateInteractionAsync;

        _shardedClient.ComponentInteractionCreated += _interactionEventHandler.EndInteractionAsync;

        #endregion Interaction Events

        #region Command Handler Events

        foreach (var cmdHandler in _shardedClient.ShardClients.Values.Select(x => x.GetCommandsNext()))
        {
            // Command handler events
            cmdHandler.CommandExecuted += _cmdLogHandler.LogCmdExecutionAsync;
            cmdHandler.CommandExecuted += _guildEventsHandler.DeleteCommandOnMessageAsync;
            cmdHandler.CommandErrored += _cmdLogHandler.LogCmdErrorAsync;
            cmdHandler.CommandErrored += _cmdLogHandler.LogCmdCooldownAsync;
        }

        foreach (var slashHandler in _shardedClient.ShardClients.Values.Select(x => x.GetSlashCommands()))
        {
            // Slash command handler events
            slashHandler.SlashCommandExecuted += _cmdLogHandler.LogSlashCmdExecutionAsync;
            slashHandler.SlashCommandErrored += _cmdLogHandler.LogSlashCmdErrorAsync;
        }

        #endregion Command Handler Events
    }

    public void UnregisterStartupEvents()
    {
        // Track the connection of each shard
        _shardedClient.Ready -= SetShardOnlineAsync;
        _shardedClient.Resumed -= SetShardOnlineAsync;
        _shardedClient.SocketOpened -= SetShardOfflineAsync;
        _shardedClient.SocketClosed -= SetShardOfflineAsync;
        _shardedClient.Zombied -= SetShardZombiedAsync;

        // Create bot configs on ready, if there isn't one already
        _shardedClient.Ready -= _startup.LoadInitialStateAsync;

        // Unregisters all disabled commands
        _shardedClient.Ready -= _startup.UnregisterCommandsAsync;

        // Load playing statuses
        _shardedClient.Ready -= _startup.InitializePlayingStatuses;

        // Initializes all timers
        _shardedClient.GuildDownloadCompleted -= _startup.InitializeTimersAsync;

        // Save visible guilds on ready
        _shardedClient.GuildDownloadCompleted -= _startup.SaveNewGuildsAsync;

        // Caches guild filtered words
        _shardedClient.GuildDownloadCompleted -= _startup.CacheActiveGuildsAsync;

        // Executes startup commands
        _shardedClient.GuildDownloadCompleted -= _startup.ExecuteStartupCommandsAsync;
    }

    public void UnregisterDefaultEvents()
    {
        #region Log Events

        _shardedClient.MessageCreated -= _guildLogger.CacheMessageOnCreationAsync;

        _shardedClient.MessageUpdated -= _guildLogger.LogPinnedMessageAsync;

        _shardedClient.MessageUpdated -= _guildLogger.LogUpdatedMessageAsync;

        _shardedClient.MessageDeleted -= _guildLogger.LogDeletedMessageAsync;

        _shardedClient.MessagesBulkDeleted -= _guildLogger.LogBulkDeletedMessagesAsync;

        _shardedClient.GuildEmojisUpdated -= _guildLogger.LogEmojiCreateAsync;

        _shardedClient.GuildEmojisUpdated -= _guildLogger.LogEmojiUpdateAsync;

        _shardedClient.GuildEmojisUpdated -= _guildLogger.LogEmojiDeleteAsync;

        _shardedClient.InviteCreated -= _guildLogger.LogCreatedInviteAsync;

        _shardedClient.InviteDeleted -= _guildLogger.LogDeletedInviteAsync;

        _shardedClient.GuildBanAdded -= _guildLogger.LogBannedUserAsync;

        _shardedClient.GuildBanRemoved -= _guildLogger.LogUnbannedUserAsync;

        _shardedClient.GuildRoleCreated -= _guildLogger.LogCreatedRoleAsync;

        _shardedClient.GuildRoleDeleted -= _guildLogger.LogDeletedRoleAsync;

        _shardedClient.GuildRoleUpdated -= _guildLogger.LogEditedRoleAsync;

        _shardedClient.ChannelCreated -= _guildLogger.LogCreatedChannelAsync;

        _shardedClient.ChannelDeleted -= _guildLogger.LogDeletedChannelAsync;

        _shardedClient.ChannelUpdated -= _guildLogger.LogEditedChannelAsync;

        _shardedClient.ThreadCreated -= _guildLogger.LogCreatedThreadAsync;

        _shardedClient.ThreadDeleted -= _guildLogger.LogDeletedThreadAsync;

        _shardedClient.ThreadUpdated -= _guildLogger.LogEditedThreadAsync;

        _shardedClient.VoiceStateUpdated -= _guildLogger.LogVoiceStateConnectionAsync;

        _shardedClient.VoiceStateUpdated -= _guildLogger.LogVoiceStateMoveAsync;

        _shardedClient.VoiceStateUpdated -= _guildLogger.LogVoiceStateDisconnectionAsync;

        _shardedClient.GuildMemberAdded -= _guildLogger.LogJoiningMemberAsync;

        _shardedClient.GuildMemberRemoved -= _guildLogger.LogLeavingMemberAsync;

        _shardedClient.GuildMemberAdded -= _guildLogger.LogJoiningAltAsync;

        _shardedClient.GuildMemberRemoved -= _guildLogger.LogLeavingAltAsync;

        _shardedClient.GuildMemberUpdated -= _guildLogger.LogMemberRoleAssignmentAsync;

        _shardedClient.GuildMemberUpdated -= _guildLogger.LogMemberRoleRevokeAsync;

        _shardedClient.GuildMemberUpdated -= _guildLogger.LogMemberNicknameChangeAsync;

        #endregion Log Events

        #region Bot Events

        // Count messages
        _shardedClient.MessageCreated -= _globalEventsHandler.CountMessageAsync;

        // Handle commands
        _shardedClient.MessageCreated -= _commandHandler.HandleCommandAsync;

        // Catch aliased commands and execute them
        _shardedClient.MessageCreated -= _commandHandler.HandleCommandAliasAsync;

        // Save guild on join
        _shardedClient.GuildCreated -= _guildLoader.AddGuildOnJoinAsync;

        // Decache guild on leave
        _shardedClient.GuildDeleted -= _guildLoader.RemoveGuildOnLeaveAsync;

        // Punish alts
        _shardedClient.GuildMemberAdded -= _gatekeeper.PunishAltAsync;

        // Sanitize username on join
        _shardedClient.GuildMemberAdded -= _gatekeeper.SanitizeNameOnJoinAsync;

        // Sanitize nickname on update
        _shardedClient.GuildMemberUpdated -= _gatekeeper.SanitizeNameOnUpdateAsync;

        // Send farewell message
        _shardedClient.GuildMemberRemoved -= _gatekeeper.SendFarewellMessageAsync;

        // Send dm greet message
        _shardedClient.GuildMemberAdded -= _gatekeeper.SendGreetDmMessageAsync;

        // Send greet message
        _shardedClient.GuildMemberAdded -= _gatekeeper.SendGreetMessageAsync;

        // Prevent mute evasion
        _shardedClient.GuildMemberAdded -= _guildEventsHandler.RemuteAsync;

        // Add join roles
        _shardedClient.GuildMemberAdded -= _guildEventsHandler.AddJoinRolesAsync;

        // Prevent events from running for blacklisted users, channels and servers
        _shardedClient.MessageCreated -= _globalEventsHandler.BlockBlacklistedAsync;

        // Voting for anonymous polls in the context channel
        _shardedClient.MessageCreated -= _guildEventsHandler.PollVoteAsync;

        // Enables and disables channel slow mode
        _shardedClient.MessageCreated -= _guildEventsHandler.AutoSlowmodeAsync;

        // Delete messages with filtered words
        _shardedClient.MessageCreated -= _guildEventsHandler.FilterWordAsync;

        // Delete messages with server invites
        _shardedClient.MessageCreated -= _guildEventsHandler.FilterInviteAsync;

        // Delete messages with stickers
        _shardedClient.MessageCreated -= _guildEventsHandler.FilterStickerAsync;

        // Deletes messages that don't contain a certain type of content
        _shardedClient.MessageCreated -= _guildEventsHandler.FilterContentAsync;

        // Assign role on channel join/leave
        _shardedClient.VoiceStateUpdated -= _voiceRoleHandler.VoiceRoleAsync;

        // Send global tags
        _shardedClient.MessageCreated -= _tagEventHandler.ExecuteGlobalTagAsync;

        // Send global emoji tags
        _shardedClient.MessageCreated -= _tagEventHandler.ExecuteGlobalEmojiTagAsync;

        // Send guild tags
        _shardedClient.MessageCreated -= _tagEventHandler.ExecuteGuildTagAsync;

        // Send guild emoji tags
        _shardedClient.MessageCreated -= _tagEventHandler.ExecuteGuildEmojiTagAsync;

        #endregion Bot Events

        #region Interaction Events

        _shardedClient.InteractionCreated -= _interactionEventHandler.RegisterNewInteractionAsync;

        _shardedClient.ComponentInteractionCreated -= _interactionEventHandler.UpdateInteractionAsync;

        _shardedClient.ComponentInteractionCreated -= _interactionEventHandler.EndInteractionAsync;

        #endregion Interaction Events

        #region Command Handler Events

        foreach (var cmdHandler in _shardedClient.ShardClients.Values.Select(x => x.GetCommandsNext()))
        {
            // Command handler events
            cmdHandler.CommandExecuted -= _cmdLogHandler.LogCmdExecutionAsync;
            cmdHandler.CommandExecuted -= _guildEventsHandler.DeleteCommandOnMessageAsync;
            cmdHandler.CommandErrored -= _cmdLogHandler.LogCmdErrorAsync;
            cmdHandler.CommandErrored -= _cmdLogHandler.LogCmdCooldownAsync;
        }

        foreach (var slashHandler in _shardedClient.ShardClients.Values.Select(x => x.GetSlashCommands()))
        {
            // Slash command handler events
            slashHandler.SlashCommandExecuted -= _cmdLogHandler.LogSlashCmdExecutionAsync;
            slashHandler.SlashCommandErrored -= _cmdLogHandler.LogSlashCmdErrorAsync;
        }

        #endregion Command Handler Events
    }

    /// <summary>
    /// Signals that the shard has an active session.
    /// </summary>
    private Task SetShardOnlineAsync(DiscordClient client, ReadyEventArgs eventArgs)
    {
        _connectionMonitor.SetOnline(client.ShardId);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Signals that the shard doesn't have an active session.
    /// </summary>
    /// <remarks>An open socket only has an active session after the shard is ready or resumed.</remarks>
    private Task SetShardOfflineAsync(DiscordClient client, SocketEventArgs eventArgs)
    {
        _connectionMonitor.SetOffline(client.ShardId);
        return Task.CompletedTask;
    }

    /// <inheritdoc cref="SetShardOfflineAsync(DiscordClient, SocketEventArgs)" />
    private Task SetShardOfflineAsync(DiscordClient client, SocketCloseEventArgs eventArgs)
    {
        _connectionMonitor.SetOffline(client.ShardId);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Signals that the connection of the shard is not responding.
    /// </summary>
    private Task SetShardZombiedAsync(DiscordClient client, ZombiedEventArgs eventArgs)
    {
        _connectionMonitor.SetZombied(client.ShardId);
        return Task.CompletedTask;
    }
}