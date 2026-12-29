using System;

namespace AkkoCore.Services.Database;

/// <summary>
/// Occurs when the database connection string defined by the user cannot be used.
/// </summary>
/// <remarks>The message must never contain any part of the connection string, as it may include secrets.</remarks>
public sealed class InvalidConnectionStringException : FormatException
{
    /// <summary>
    /// Creates an exception for an invalid connection string.
    /// </summary>
    /// <param name="reason">The reason why the connection string is invalid.</param>
    public InvalidConnectionStringException(string reason) : base("The database connection string is invalid: " + reason)
    {
    }
}
