using AkkoCore.Common;
using AkkoCore.Config.Abstractions;
using AkkoCore.Config.Models;
using AkkoCore.Extensions;
using AkkoCore.Services.Database;
using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using YamlDotNet.Core;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace AkkoCore.Config;

/// <summary>
/// Saves and loads Yaml configuration files.
/// </summary>
public sealed class ConfigLoader : IConfigLoader
{
    private readonly ISerializer _serializer;
    private readonly IDeserializer _deserializer;
    private readonly bool _isInteractive;

    /// <summary>
    /// Initializes a configuration loader.
    /// </summary>
    /// <param name="serializer">The serializer to be used. By default, it uses the snake_case convention for naming variables.</param>
    /// <param name="deserializer">The deserializer to be used. By default, it uses the snake_case convention for naming variables.</param>
    /// <param name="isInteractive">Defines whether there is a user to correct the credentials. By default, it depends on whether a terminal is attached.</param>
    public ConfigLoader(ISerializer? serializer = default, IDeserializer? deserializer = default, bool? isInteractive = default)
    {
        _isInteractive = isInteractive ?? !Console.IsInputRedirected;
        _serializer = serializer ?? new SerializerBuilder().WithNamingConvention(UnderscoredNamingConvention.Instance).Build();
        _deserializer = deserializer ?? new DeserializerBuilder().WithNamingConvention(UnderscoredNamingConvention.Instance).Build();
    }

    public Credentials LoadCredentials(string filePath)
    {
        while (true)
        {
            if (TryLoadCredentials(filePath, out var creds))
                return creds;
        }
    }

    public T LoadConfig<T>(string filePath) where T : new()
    {
        // Load the config file
        if (!File.Exists(filePath))
            return CreateConfigFile<T>(filePath);

        using var reader = new StreamReader(File.OpenRead(filePath));
        return reader.FromYaml<T>(_deserializer);
    }

    public void SaveConfig<T>(T config, string filePath)
    {
        using var writer = File.CreateText(filePath);
        config?.ToYaml(writer, _serializer);
    }

    /// <summary>
    /// Serializes a <typeparamref name="T"/> object to a Yaml file in the specified path.
    /// </summary>
    /// <typeparam name="T">The data type to be serialized.</typeparam>
    /// <param name="filePath">Path to the credentials file, with its name and extension.</param>
    /// <returns>The <typeparamref name="T"/> that has been serialized.</returns>
    private T CreateConfigFile<T>(string filePath) where T : new()
    {
        var fileDirectory = AkkoEnvironment.GetFileDirectoryPath(filePath);

        // Ensure the folder exists
        if (!Directory.Exists(fileDirectory))
            Directory.CreateDirectory(fileDirectory);

        // Serialize to a file
        var result = new T();
        using var writer = File.CreateText(filePath);
        result.ToYaml(writer, _serializer);

        return result;
    }

    /// <summary>
    /// Attempts to load the credentials and asks the user to correct them if they seem to be invalid.
    /// </summary>
    /// <param name="filePath">Path to the credentials file, with its name and extension.</param>
    /// <param name="creds">The credentials, <see langword="null"/> if they are not valid.</param>
    /// <returns><see langword="true"/> if the credentials seem to be valid, <see langword="false"/> otherwise.</returns>
    /// <exception cref="InvalidCredentialsException">Occurs when the credentials are not valid and there is no interactive terminal.</exception>
    private bool TryLoadCredentials(string filePath, [NotNullWhen(true)] out Credentials? creds)
    {
        creds = default;

        if (!File.Exists(filePath))
        {
            CreateConfigFile<Credentials>(filePath);

            PauseProgram(
                @"A credentials file has been generated for you at:" +
                Environment.NewLine + Environment.NewLine + filePath + Environment.NewLine + Environment.NewLine +
                @"Please, add your data to it and"
            );

            return false;
        }

        try
        {
            using var reader = new StreamReader(File.OpenRead(filePath));
            creds = reader.FromYaml<Credentials>(_deserializer);
        }
        catch (YamlException ex)
        {
            // The message of the exception may contain secrets, so don't show it
            PauseProgram(
                $"Your credentials file has an error near line {ex.Start.Line}." + Environment.NewLine +
                "Please, correct it and"
            );

            return false;
        }

        // Check if token and database password are remotely valid.
        if (creds?.Token is not { Length: >= 50 })
        {
            PauseProgram(
                "Your token is probably invalid." + Environment.NewLine +
                "Please, add a valid token and"
            );

            return false;
        }
        else if (string.IsNullOrWhiteSpace(DbConnectionString.GetSetting(creds, "custom_connection_string"))
            && (string.IsNullOrWhiteSpace(DbConnectionString.GetSetting(creds, "password"))
            || DbConnectionString.GetSetting(creds, "password") is "postgres_password_here"))
        {
            PauseProgram(
                "You forgot to set your database password." + Environment.NewLine +
                "Please, add it and"
            );

            return false;
        }

        return true;
    }

    /// <summary>
    /// Pauses the program for the user to read the <paramref name="message"/>.
    /// </summary>
    /// <param name="message">A message to be displayed to the user.</param>
    /// <exception cref="InvalidCredentialsException">Occurs when there is no interactive terminal.</exception>
    private void PauseProgram(string message)
    {
        if (!_isInteractive)
            throw new InvalidCredentialsException(message + " start the bot again.");

        Console.WriteLine(message + " press Enter when you are ready.");

        // The input is null when the terminal is closed
        if (Console.ReadLine() is null)
            throw new InvalidCredentialsException("The terminal has been closed.");
    }
}