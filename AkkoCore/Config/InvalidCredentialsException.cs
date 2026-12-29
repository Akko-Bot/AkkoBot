using System;

namespace AkkoCore.Config;

/// <summary>
/// Occurs when the credentials are missing or invalid and there is no user to correct them.
/// </summary>
public sealed class InvalidCredentialsException : Exception
{
    /// <summary>
    /// Creates an exception for invalid credentials.
    /// </summary>
    /// <param name="message">What the user must do to correct the credentials.</param>
    public InvalidCredentialsException(string message) : base(message)
    {
    }
}
