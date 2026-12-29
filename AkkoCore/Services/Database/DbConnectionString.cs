using AkkoCore.Config.Models;
using Npgsql;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace AkkoCore.Services.Database;

/// <summary>
/// Selects and converts the connection string used to connect to the database.
/// </summary>
public static class DbConnectionString
{
    private const int _defaultPort = 5432;
    private const string _defaultHost = "127.0.0.1";
    private const string _encodingHint = " If the password contains special characters, they must be percent-encoded (for example, \"@\" becomes \"%40\").";

    /// <summary>
    /// URI options from PostgreSQL's own tools whose names differ from the ones used by Npgsql.
    /// </summary>
    private static readonly IReadOnlyDictionary<string, string> _uriOptions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["dbname"] = "Database",
        ["sslmode"] = "SSL Mode",
        ["sslcert"] = "SSL Certificate",
        ["sslkey"] = "SSL Key",
        ["sslpassword"] = "SSL Password",
        ["sslrootcert"] = "Root Certificate",
        ["sslnegotiation"] = "SSL Negotiation",
        ["channel_binding"] = "Channel Binding",
        ["application_name"] = "Application Name",
        ["client_encoding"] = "Client Encoding",
        ["connect_timeout"] = "Timeout"
    };

    /// <summary>
    /// Gets the connection string to be used with the specified credentials.
    /// </summary>
    /// <param name="creds">The bot's credentials.</param>
    /// <remarks>The role and password are only used when there is no custom connection string.</remarks>
    /// <returns>A connection string supported by Npgsql.</returns>
    /// <exception cref="InvalidConnectionStringException">Occurs when the custom connection string is invalid.</exception>
    public static string Get(Credentials creds)
    {
        var customString = GetSetting(creds, "custom_connection_string");

        if (string.IsNullOrWhiteSpace(customString))
        {
            return new NpgsqlConnectionStringBuilder()
            {
                Host = _defaultHost,
                Port = _defaultPort,
                Database = "AkkoBotDb",
                Username = GetSetting(creds, "role") ?? Environment.UserName,
                Password = GetSetting(creds, "password"),
                CommandTimeout = 20
            }.ConnectionString;
        }

        var result = (IsUri(customString))
            ? ConvertUri(customString.Trim())
            : customString;

        Validate(result);
        return result;
    }

    /// <summary>
    /// Safely gets a database setting from the credentials.
    /// </summary>
    /// <param name="creds">The bot's credentials.</param>
    /// <param name="key">The name of the setting.</param>
    /// <returns>The setting, <see langword="null"/> if it is missing.</returns>
    internal static string? GetSetting(Credentials creds, string key)
        => creds.Database?.GetValueOrDefault(key);

    /// <summary>
    /// Checks if the connection string is a URI, as opposed to a list of key-value pairs.
    /// </summary>
    private static bool IsUri(string connectionString)
    {
        var schemeEnd = connectionString.IndexOf("://", StringComparison.Ordinal);
        return schemeEnd >= 0 && !connectionString.AsSpan(0, schemeEnd).Contains('=');
    }

    /// <summary>
    /// Ensures Npgsql is able to use the specified connection string.
    /// </summary>
    private static void Validate(string connectionString)
    {
        try
        {
            // This does not open a connection
            using var connection = new NpgsqlConnection(connectionString);
        }
        catch (Exception ex) when (ex is not InvalidConnectionStringException)
        {
            // Npgsql's own message may contain parts of the password, so don't include it
            throw new InvalidConnectionStringException(
                "it is missing the host or contains an unknown keyword, a malformed value, or incompatible options. " +
                "In key-value strings, values that contain semicolons or quotes must be surrounded by quotes."
            );
        }
    }

    /// <summary>
    /// Converts a PostgreSQL URI to a key-value connection string.
    /// </summary>
    /// <remarks>Format: postgresql://user:password@host:port/database?option=value</remarks>
    private static string ConvertUri(string uri)
    {
        var schemeEnd = uri.IndexOf("://", StringComparison.Ordinal);
        var scheme = uri[..schemeEnd];

        if (!scheme.Equals("postgres", StringComparison.OrdinalIgnoreCase) && !scheme.Equals("postgresql", StringComparison.OrdinalIgnoreCase))
            throw new InvalidConnectionStringException("URIs must start with \"postgres://\" or \"postgresql://\".");

        var content = uri[(schemeEnd + 3)..];

        if (content.Contains('#'))
            throw new InvalidConnectionStringException("the URI contains an unexpected \"#\"." + _encodingHint);

        // Split the URI into its components
        var (location, query) = SplitOnce(content, '?');
        var (authority, database) = SplitOnce(location, '/');
        var userInfoEnd = authority.IndexOf('@');

        if (content.Count(x => x is '@') > ((userInfoEnd >= 0) ? 1 : 0))
            throw new InvalidConnectionStringException("the URI contains an unexpected \"@\"." + _encodingHint);
        else if (database?.Contains('/') is true)
            throw new InvalidConnectionStringException("the URI contains an unexpected \"/\"." + _encodingHint);

        var (username, password) = SplitOnce((userInfoEnd >= 0) ? authority[..userInfoEnd] : string.Empty, ':');
        var (host, port) = GetHostAndPort(authority[(userInfoEnd + 1)..]);

        var builder = new NpgsqlConnectionStringBuilder()
        {
            Host = (host.Length is 0) ? _defaultHost : Decode(host),
            Port = port,
            Username = (username.Length is 0) ? Environment.UserName : Decode(username)
        };

        if (!string.IsNullOrEmpty(password))
            builder.Password = Decode(password);

        if (!string.IsNullOrEmpty(database))
            builder.Database = Decode(database);

        foreach (var option in (query ?? string.Empty).Split('&', StringSplitOptions.RemoveEmptyEntries))
            SetOption(builder, option);

        // Same behavior as PostgreSQL's own tools
        if (string.IsNullOrEmpty(builder.Database))
            builder.Database = builder.Username;

        return builder.ConnectionString;
    }

    /// <summary>
    /// Gets the host and the port from a URI.
    /// </summary>
    private static (string Host, int Port) GetHostAndPort(string address)
    {
        if (address.Contains(','))
            throw new InvalidConnectionStringException("multiple hosts are not supported in URIs. Use a key-value connection string instead.");

        var isIpv6 = address.StartsWith('[');
        var ipv6End = address.IndexOf(']');

        if (isIpv6 && ipv6End < 0)
            throw new InvalidConnectionStringException("the IPv6 host in the URI is missing the closing bracket.");

        var host = (isIpv6) ? address[1..ipv6End] : SplitOnce(address, ':').Left;
        var remainder = address[((isIpv6) ? ipv6End + 1 : host.Length)..];

        if (remainder is "" or ":")
            return (host, _defaultPort);

        return (remainder[0] is ':' && int.TryParse(remainder.AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture, out var port) && port is > 0 and <= 65535)
            ? (host, port)
            : throw new InvalidConnectionStringException("the URI does not have a valid port. IPv6 hosts must be surrounded by brackets." + _encodingHint);
    }

    /// <summary>
    /// Applies a URI option to the connection string.
    /// </summary>
    private static void SetOption(NpgsqlConnectionStringBuilder builder, string option)
    {
        var (encodedName, encodedValue) = SplitOnce(option, '=');

        if (encodedValue is null)
            throw new InvalidConnectionStringException("the URI contains an option without a value." + _encodingHint);

        var name = Decode(encodedName);
        var value = Decode(encodedValue);

        // Npgsql expects "VerifyFull" instead of "verify-full"
        if (name.Equals("sslmode", StringComparison.OrdinalIgnoreCase))
            value = value.Replace("-", string.Empty, StringComparison.Ordinal);

        try
        {
            builder[_uriOptions.GetValueOrDefault(name, name)] = value;
        }
        catch (Exception)
        {
            // Values may be secrets, so only show the name of the option
            throw new InvalidConnectionStringException($"the URI option \"{name}\" is not supported or has an invalid value.");
        }
    }

    /// <summary>
    /// Decodes a percent-encoded URI component.
    /// </summary>
    private static string Decode(string text)
    {
        for (var index = text.IndexOf('%'); index >= 0; index = text.IndexOf('%', index + 1))
        {
            if (index + 2 >= text.Length || !char.IsAsciiHexDigit(text[index + 1]) || !char.IsAsciiHexDigit(text[index + 2]))
                throw new InvalidConnectionStringException("the URI contains an unexpected \"%\"." + _encodingHint);
        }

        return Uri.UnescapeDataString(text);
    }

    /// <summary>
    /// Splits the text at the first occurrence of the separator.
    /// </summary>
    /// <returns>The text on each side, the right side is <see langword="null"/> if there is no separator.</returns>
    private static (string Left, string? Right) SplitOnce(string text, char separator)
    {
        var index = text.IndexOf(separator);
        return (index < 0) ? (text, null) : (text[..index], text[(index + 1)..]);
    }
}
