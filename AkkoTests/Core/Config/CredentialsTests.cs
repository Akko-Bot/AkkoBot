using AkkoCore.Commands.Modules.Self.Services;
using AkkoCore.Common;
using AkkoCore.Config;
using AkkoCore.Config.Models;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace AkkoTests.Core.Config;

public sealed class CredentialsTests
{
    [Fact]
    internal void SaveAndLoadAfterOwnerChangeTest()
    {
        var configLoader = new ConfigLoader();
        var creds = new Credentials()
        {
            Token = new string('x', 60),
            Database = new Dictionary<string, string>()
            {
                ["role"] = "my_role",
                ["password"] = "p@: #/%'\"~",
                ["custom_connection_string"] = "postgresql://user:p%40ss@host/db?sslmode=require"
            }
        };

        creds.OwnerIds.Add(123456789012345678);
        Directory.CreateDirectory(AkkoEnvironment.ConfigDirectory);

        try
        {
            new BotConfigService(null, configLoader, null, null).SaveCredentials(creds);
            var result = configLoader.LoadCredentials(AkkoEnvironment.CredsPath);

            Assert.Equal(creds.Token, result.Token);
            Assert.Equal(creds.Database, result.Database);
            Assert.Equal(creds.OwnerIds.Order(), result.OwnerIds.Order());
        }
        finally
        {
            File.Delete(AkkoEnvironment.CredsPath);
        }
    }

    [Theory]
    [InlineData(null, "has been generated")]
    [InlineData("", "token")]
    [InlineData("token: s3cret", "token")]
    [InlineData("token: [s3cret", "error near line")]
    [InlineData("token: xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx\ndatabase:\n  role: s3cret", "database password")]
    [InlineData("token: xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx\ndatabase:", "database password")]
    internal void InvalidCredentialsWithoutTerminalTest(string content, string expectedMessage)
    {
        var directory = Directory.CreateTempSubdirectory("akko-tests-");
        var filePath = Path.Combine(directory.FullName, "credentials.yaml");

        try
        {
            if (content is not null)
                File.WriteAllText(filePath, content);

            var exception = Assert.Throws<InvalidCredentialsException>(() => new ConfigLoader(isInteractive: false).LoadCredentials(filePath));

            Assert.Contains(expectedMessage, exception.Message);
            Assert.DoesNotContain("s3cret", exception.Message);
            Assert.True(File.Exists(filePath));
        }
        finally
        {
            directory.Delete(true);
        }
    }
}
