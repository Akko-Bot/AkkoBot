using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AkkoBot.Migrations;

/// <inheritdoc />
public partial class EfCoreForeignKeyNames : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "fk_aliases_guild_config_guild_config_rel_id",
            table: "aliases");

        migrationBuilder.DropForeignKey(
            name: "fk_auto_commands_timers_timer_rel_id",
            table: "auto_commands");

        migrationBuilder.DropForeignKey(
            name: "fk_auto_slowmode_guild_config_guild_config_rel_id",
            table: "auto_slowmode");

        migrationBuilder.DropForeignKey(
            name: "fk_command_cooldown_guild_config_guild_config_rel_id",
            table: "command_cooldown");

        migrationBuilder.DropForeignKey(
            name: "fk_filtered_content_guild_config_guild_config_rel_id",
            table: "filtered_content");

        migrationBuilder.DropForeignKey(
            name: "fk_filtered_words_guild_config_guild_config_rel_id",
            table: "filtered_words");

        migrationBuilder.DropForeignKey(
            name: "fk_gatekeeping_guild_config_guild_config_rel_id",
            table: "gatekeeping");

        migrationBuilder.DropForeignKey(
            name: "fk_guild_logs_guild_config_guild_config_rel_id",
            table: "guild_logs");

        migrationBuilder.DropForeignKey(
            name: "fk_modroles_guild_config_guild_config_rel_id",
            table: "modroles");

        migrationBuilder.DropForeignKey(
            name: "fk_muted_users_guild_config_guild_config_rel_id",
            table: "muted_users");

        migrationBuilder.DropForeignKey(
            name: "fk_occurrences_guild_config_guild_config_rel_id",
            table: "occurrences");

        migrationBuilder.DropForeignKey(
            name: "fk_permission_override_guild_config_guild_config_rel_id",
            table: "permission_override");

        migrationBuilder.DropForeignKey(
            name: "fk_polls_guild_config_guild_config_rel_id",
            table: "polls");

        migrationBuilder.DropForeignKey(
            name: "fk_reminders_timers_timer_rel_id",
            table: "reminders");

        migrationBuilder.DropForeignKey(
            name: "fk_repeaters_guild_config_guild_config_rel_id",
            table: "repeaters");

        migrationBuilder.DropForeignKey(
            name: "fk_repeaters_timers_timer_rel_id",
            table: "repeaters");

        migrationBuilder.DropForeignKey(
            name: "fk_tags_guild_config_guild_config_rel_id",
            table: "tags");

        migrationBuilder.DropForeignKey(
            name: "fk_timers_discord_users_user_rel_id",
            table: "timers");

        migrationBuilder.DropForeignKey(
            name: "fk_timers_guild_config_guild_config_rel_id",
            table: "timers");

        migrationBuilder.DropForeignKey(
            name: "fk_voice_roles_guild_config_guild_config_rel_id",
            table: "voice_roles");

        migrationBuilder.DropForeignKey(
            name: "fk_warn_punishments_guild_config_guild_config_rel_id",
            table: "warn_punishments");

        migrationBuilder.DropForeignKey(
            name: "fk_warnings_discord_users_user_rel_id",
            table: "warnings");

        migrationBuilder.DropForeignKey(
            name: "fk_warnings_guild_config_guild_config_rel_id",
            table: "warnings");

        migrationBuilder.AddForeignKey(
            name: "fk_aliases_guild_config_guild_id_fk",
            table: "aliases",
            column: "guild_id_fk",
            principalTable: "guild_config",
            principalColumn: "guild_id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "fk_auto_commands_timers_timer_id_fk",
            table: "auto_commands",
            column: "timer_id_fk",
            principalTable: "timers",
            principalColumn: "id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "fk_auto_slowmode_guild_config_guild_id_fk",
            table: "auto_slowmode",
            column: "guild_id_fk",
            principalTable: "guild_config",
            principalColumn: "guild_id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "fk_command_cooldown_guild_config_guild_id_fk",
            table: "command_cooldown",
            column: "guild_id_fk",
            principalTable: "guild_config",
            principalColumn: "guild_id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "fk_filtered_content_guild_config_guild_id_fk",
            table: "filtered_content",
            column: "guild_id_fk",
            principalTable: "guild_config",
            principalColumn: "guild_id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "fk_filtered_words_guild_config_guild_id_fk",
            table: "filtered_words",
            column: "guild_id_fk",
            principalTable: "guild_config",
            principalColumn: "guild_id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "fk_gatekeeping_guild_config_guild_id_fk",
            table: "gatekeeping",
            column: "guild_id_fk",
            principalTable: "guild_config",
            principalColumn: "guild_id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "fk_guild_logs_guild_config_guild_id_fk",
            table: "guild_logs",
            column: "guild_id_fk",
            principalTable: "guild_config",
            principalColumn: "guild_id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "fk_modroles_guild_config_guild_id_fk",
            table: "modroles",
            column: "guild_id_fk",
            principalTable: "guild_config",
            principalColumn: "guild_id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "fk_muted_users_guild_config_guild_id_fk",
            table: "muted_users",
            column: "guild_id_fk",
            principalTable: "guild_config",
            principalColumn: "guild_id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "fk_occurrences_guild_config_guild_id_fk",
            table: "occurrences",
            column: "guild_id_fk",
            principalTable: "guild_config",
            principalColumn: "guild_id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "fk_permission_override_guild_config_guild_id_fk",
            table: "permission_override",
            column: "guild_id_fk",
            principalTable: "guild_config",
            principalColumn: "guild_id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "fk_polls_guild_config_guild_id_fk",
            table: "polls",
            column: "guild_id_fk",
            principalTable: "guild_config",
            principalColumn: "guild_id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "fk_reminders_timers_timer_id_fk",
            table: "reminders",
            column: "timer_id_fk",
            principalTable: "timers",
            principalColumn: "id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "fk_repeaters_guild_config_guild_id_fk",
            table: "repeaters",
            column: "guild_id_fk",
            principalTable: "guild_config",
            principalColumn: "guild_id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "fk_repeaters_timers_timer_id_fk",
            table: "repeaters",
            column: "timer_id_fk",
            principalTable: "timers",
            principalColumn: "id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "fk_tags_guild_config_guild_id_fk",
            table: "tags",
            column: "guild_id_fk",
            principalTable: "guild_config",
            principalColumn: "guild_id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "fk_timers_discord_users_user_id_fk",
            table: "timers",
            column: "user_id_fk",
            principalTable: "discord_users",
            principalColumn: "user_id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "fk_timers_guild_config_guild_id_fk",
            table: "timers",
            column: "guild_id_fk",
            principalTable: "guild_config",
            principalColumn: "guild_id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "fk_voice_roles_guild_config_guild_id_fk",
            table: "voice_roles",
            column: "guild_id_fk",
            principalTable: "guild_config",
            principalColumn: "guild_id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "fk_warn_punishments_guild_config_guild_id_fk",
            table: "warn_punishments",
            column: "guild_id_fk",
            principalTable: "guild_config",
            principalColumn: "guild_id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "fk_warnings_discord_users_user_id_fk",
            table: "warnings",
            column: "user_id_fk",
            principalTable: "discord_users",
            principalColumn: "user_id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "fk_warnings_guild_config_guild_id_fk",
            table: "warnings",
            column: "guild_id_fk",
            principalTable: "guild_config",
            principalColumn: "guild_id",
            onDelete: ReferentialAction.Cascade);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "fk_aliases_guild_config_guild_id_fk",
            table: "aliases");

        migrationBuilder.DropForeignKey(
            name: "fk_auto_commands_timers_timer_id_fk",
            table: "auto_commands");

        migrationBuilder.DropForeignKey(
            name: "fk_auto_slowmode_guild_config_guild_id_fk",
            table: "auto_slowmode");

        migrationBuilder.DropForeignKey(
            name: "fk_command_cooldown_guild_config_guild_id_fk",
            table: "command_cooldown");

        migrationBuilder.DropForeignKey(
            name: "fk_filtered_content_guild_config_guild_id_fk",
            table: "filtered_content");

        migrationBuilder.DropForeignKey(
            name: "fk_filtered_words_guild_config_guild_id_fk",
            table: "filtered_words");

        migrationBuilder.DropForeignKey(
            name: "fk_gatekeeping_guild_config_guild_id_fk",
            table: "gatekeeping");

        migrationBuilder.DropForeignKey(
            name: "fk_guild_logs_guild_config_guild_id_fk",
            table: "guild_logs");

        migrationBuilder.DropForeignKey(
            name: "fk_modroles_guild_config_guild_id_fk",
            table: "modroles");

        migrationBuilder.DropForeignKey(
            name: "fk_muted_users_guild_config_guild_id_fk",
            table: "muted_users");

        migrationBuilder.DropForeignKey(
            name: "fk_occurrences_guild_config_guild_id_fk",
            table: "occurrences");

        migrationBuilder.DropForeignKey(
            name: "fk_permission_override_guild_config_guild_id_fk",
            table: "permission_override");

        migrationBuilder.DropForeignKey(
            name: "fk_polls_guild_config_guild_id_fk",
            table: "polls");

        migrationBuilder.DropForeignKey(
            name: "fk_reminders_timers_timer_id_fk",
            table: "reminders");

        migrationBuilder.DropForeignKey(
            name: "fk_repeaters_guild_config_guild_id_fk",
            table: "repeaters");

        migrationBuilder.DropForeignKey(
            name: "fk_repeaters_timers_timer_id_fk",
            table: "repeaters");

        migrationBuilder.DropForeignKey(
            name: "fk_tags_guild_config_guild_id_fk",
            table: "tags");

        migrationBuilder.DropForeignKey(
            name: "fk_timers_discord_users_user_id_fk",
            table: "timers");

        migrationBuilder.DropForeignKey(
            name: "fk_timers_guild_config_guild_id_fk",
            table: "timers");

        migrationBuilder.DropForeignKey(
            name: "fk_voice_roles_guild_config_guild_id_fk",
            table: "voice_roles");

        migrationBuilder.DropForeignKey(
            name: "fk_warn_punishments_guild_config_guild_id_fk",
            table: "warn_punishments");

        migrationBuilder.DropForeignKey(
            name: "fk_warnings_discord_users_user_id_fk",
            table: "warnings");

        migrationBuilder.DropForeignKey(
            name: "fk_warnings_guild_config_guild_id_fk",
            table: "warnings");

        migrationBuilder.AddForeignKey(
            name: "fk_aliases_guild_config_guild_config_rel_id",
            table: "aliases",
            column: "guild_id_fk",
            principalTable: "guild_config",
            principalColumn: "guild_id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "fk_auto_commands_timers_timer_rel_id",
            table: "auto_commands",
            column: "timer_id_fk",
            principalTable: "timers",
            principalColumn: "id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "fk_auto_slowmode_guild_config_guild_config_rel_id",
            table: "auto_slowmode",
            column: "guild_id_fk",
            principalTable: "guild_config",
            principalColumn: "guild_id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "fk_command_cooldown_guild_config_guild_config_rel_id",
            table: "command_cooldown",
            column: "guild_id_fk",
            principalTable: "guild_config",
            principalColumn: "guild_id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "fk_filtered_content_guild_config_guild_config_rel_id",
            table: "filtered_content",
            column: "guild_id_fk",
            principalTable: "guild_config",
            principalColumn: "guild_id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "fk_filtered_words_guild_config_guild_config_rel_id",
            table: "filtered_words",
            column: "guild_id_fk",
            principalTable: "guild_config",
            principalColumn: "guild_id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "fk_gatekeeping_guild_config_guild_config_rel_id",
            table: "gatekeeping",
            column: "guild_id_fk",
            principalTable: "guild_config",
            principalColumn: "guild_id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "fk_guild_logs_guild_config_guild_config_rel_id",
            table: "guild_logs",
            column: "guild_id_fk",
            principalTable: "guild_config",
            principalColumn: "guild_id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "fk_modroles_guild_config_guild_config_rel_id",
            table: "modroles",
            column: "guild_id_fk",
            principalTable: "guild_config",
            principalColumn: "guild_id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "fk_muted_users_guild_config_guild_config_rel_id",
            table: "muted_users",
            column: "guild_id_fk",
            principalTable: "guild_config",
            principalColumn: "guild_id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "fk_occurrences_guild_config_guild_config_rel_id",
            table: "occurrences",
            column: "guild_id_fk",
            principalTable: "guild_config",
            principalColumn: "guild_id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "fk_permission_override_guild_config_guild_config_rel_id",
            table: "permission_override",
            column: "guild_id_fk",
            principalTable: "guild_config",
            principalColumn: "guild_id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "fk_polls_guild_config_guild_config_rel_id",
            table: "polls",
            column: "guild_id_fk",
            principalTable: "guild_config",
            principalColumn: "guild_id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "fk_reminders_timers_timer_rel_id",
            table: "reminders",
            column: "timer_id_fk",
            principalTable: "timers",
            principalColumn: "id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "fk_repeaters_guild_config_guild_config_rel_id",
            table: "repeaters",
            column: "guild_id_fk",
            principalTable: "guild_config",
            principalColumn: "guild_id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "fk_repeaters_timers_timer_rel_id",
            table: "repeaters",
            column: "timer_id_fk",
            principalTable: "timers",
            principalColumn: "id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "fk_tags_guild_config_guild_config_rel_id",
            table: "tags",
            column: "guild_id_fk",
            principalTable: "guild_config",
            principalColumn: "guild_id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "fk_timers_discord_users_user_rel_id",
            table: "timers",
            column: "user_id_fk",
            principalTable: "discord_users",
            principalColumn: "user_id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "fk_timers_guild_config_guild_config_rel_id",
            table: "timers",
            column: "guild_id_fk",
            principalTable: "guild_config",
            principalColumn: "guild_id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "fk_voice_roles_guild_config_guild_config_rel_id",
            table: "voice_roles",
            column: "guild_id_fk",
            principalTable: "guild_config",
            principalColumn: "guild_id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "fk_warn_punishments_guild_config_guild_config_rel_id",
            table: "warn_punishments",
            column: "guild_id_fk",
            principalTable: "guild_config",
            principalColumn: "guild_id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "fk_warnings_discord_users_user_rel_id",
            table: "warnings",
            column: "user_id_fk",
            principalTable: "discord_users",
            principalColumn: "user_id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "fk_warnings_guild_config_guild_config_rel_id",
            table: "warnings",
            column: "guild_id_fk",
            principalTable: "guild_config",
            principalColumn: "guild_id",
            onDelete: ReferentialAction.Cascade);
    }
}
