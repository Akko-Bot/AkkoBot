using AkkoCore.Config.Models;
using AkkoCore.Services.Database;
using Npgsql;
using System;
using System.Collections.Generic;
using Xunit;

namespace AkkoTests.Core.Services;

public sealed class DbConnectionStringTests
{
    [Theory]
    [InlineData("postgresql://user:pass@example.com:6543/akko", "example.com", 6543, "akko", "user", "pass")]
    [InlineData("postgres://user:pass@example.com/akko", "example.com", 5432, "akko", "user", "pass")]
    [InlineData("  POSTGRES://user:pass@example.com:/akko ", "example.com", 5432, "akko", "user", "pass")]
    [InlineData("postgresql://us%40er:p%40%3A%2F%23%25%3B%27%22+w@example.com/ak%20ko", "example.com", 5432, "ak ko", "us@er", "p@:/#%;'\"+w")]
    [InlineData("postgresql://user:pa:ss@example.com/akko", "example.com", 5432, "akko", "user", "pa:ss")]
    [InlineData("postgresql://user:pass@example.com", "example.com", 5432, "user", "user", "pass")]
    [InlineData("postgresql://user:pass@example.com/", "example.com", 5432, "user", "user", "pass")]
    [InlineData("postgresql://user:pass@example.com?sslmode=require", "example.com", 5432, "user", "user", "pass")]
    [InlineData("postgresql://user@example.com/akko", "example.com", 5432, "akko", "user", null)]
    [InlineData("postgresql://user:pass@[2001:db8::1]:6543/akko", "2001:db8::1", 6543, "akko", "user", "pass")]
    [InlineData("postgresql://user:pass@[::1]/akko", "::1", 5432, "akko", "user", "pass")]
    [InlineData("postgresql://user:pass@/akko", "127.0.0.1", 5432, "akko", "user", "pass")]
    internal void UriTest(string uri, string host, int port, string database, string username, string password)
    {
        var result = new NpgsqlConnectionStringBuilder(Get(uri));

        Assert.Equal(host, result.Host);
        Assert.Equal(port, result.Port);
        Assert.Equal(database, result.Database);
        Assert.Equal(username, result.Username);
        Assert.Equal(password, result.Password);
    }

    [Theory]
    [InlineData("disable", SslMode.Disable)]
    [InlineData("require", SslMode.Require)]
    [InlineData("verify-ca", SslMode.VerifyCA)]
    [InlineData("verify-full", SslMode.VerifyFull)]
    internal void UriSslModeTest(string sslMode, SslMode expected)
        => Assert.Equal(expected, new NpgsqlConnectionStringBuilder(Get("postgres://u:p@host/db?sslmode=" + sslMode)).SslMode);

    [Fact]
    internal void UriOptionsTest()
    {
        var result = new NpgsqlConnectionStringBuilder(
            Get("postgres://u:p@host/db?application_name=my%20bot&connect_timeout=7&channel_binding=require&Maximum%20Pool%20Size=9")
        );

        Assert.Equal("my bot", result.ApplicationName);
        Assert.Equal(7, result.Timeout);
        Assert.Equal(ChannelBinding.Require, result.ChannelBinding);
        Assert.Equal(9, result.MaxPoolSize);
    }

    [Theory]
    [InlineData("Host=example.com;Username=user;Password=pass;Database=akko")]
    [InlineData("Server=example.com;Port=5433;User Id=user;Password='a;b://c';Database=akko;CommandTimeout=20;")]
    internal void KeyValueTest(string connectionString)
        => Assert.Equal(connectionString, Get(connectionString));

    [Theory]
    [InlineData("mysql://user:s3cret@host/db", "postgresql://")]
    [InlineData("postgresql://user:s3cret@host/db?s3cret", "without a value")]
    [InlineData("postgresql://user:s3cret@host/db?unknown=s3cret", "\"unknown\" is not supported")]
    [InlineData("postgresql://user:s3cret@host/db?sslmode=s3cret", "\"sslmode\" is not supported")]
    [InlineData("postgresql://user:s3cret@host:port/db", "valid port")]
    [InlineData("postgresql://user:s3cret@host:70000/db", "valid port")]
    [InlineData("postgresql://user:s3cret@[::1/db", "closing bracket")]
    [InlineData("postgresql://user:s3cret@one,two/db", "multiple hosts")]
    [InlineData("postgresql://user:s3cret@@host/db", "percent-encoded")]
    [InlineData("postgresql://user:s3cret/a@host/db", "percent-encoded")]
    [InlineData("postgresql://user:12/s3cret@host/db", "percent-encoded")]
    [InlineData("postgresql://user:s3cret?a@host/db", "percent-encoded")]
    [InlineData("postgresql://user:s3cret#a@host/db", "percent-encoded")]
    [InlineData("postgresql://user:s3cret%@host/db", "percent-encoded")]
    [InlineData("Host=host;Username=user;Password=ab;s3cret=a", "unknown keyword")]
    [InlineData("Host=host;Port=s3cret", "unknown keyword")]
    [InlineData("Username=user;Password=s3cret", "missing the host")]
    [InlineData("s3cret", "unknown keyword")]
    internal void InvalidConnectionStringTest(string connectionString, string expectedMessage)
    {
        var exception = Assert.Throws<InvalidConnectionStringException>(() => Get(connectionString));

        Assert.Contains("database connection string is invalid", exception.Message);
        Assert.Contains(expectedMessage, exception.Message);
        Assert.DoesNotContain("s3cret", exception.ToString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    internal void FallbackTest(string connectionString)
    {
        var result = new NpgsqlConnectionStringBuilder(Get(connectionString, "my_role", "p;a'ss"));

        Assert.Equal("127.0.0.1", result.Host);
        Assert.Equal(5432, result.Port);
        Assert.Equal("AkkoBotDb", result.Database);
        Assert.Equal("my_role", result.Username);
        Assert.Equal("p;a'ss", result.Password);
        Assert.Equal(20, result.CommandTimeout);
    }

    [Fact]
    internal void MissingEntriesTest()
    {
        const string connectionString = "Host=example.com;Username=user";

        Assert.Equal(connectionString, DbConnectionString.Get(new() { Database = new() { ["custom_connection_string"] = connectionString } }));
        Assert.Equal(Environment.UserName, new NpgsqlConnectionStringBuilder(DbConnectionString.Get(new() { Database = new() })).Username);
        Assert.Equal(Environment.UserName, new NpgsqlConnectionStringBuilder(DbConnectionString.Get(new() { Database = null })).Username);
    }

    private static string Get(string connectionString, string role = "wrong", string password = "wrong")
    {
        return DbConnectionString.Get(new Credentials()
        {
            Database = new Dictionary<string, string>()
            {
                ["role"] = role,
                ["password"] = password,
                ["custom_connection_string"] = connectionString
            }
        });
    }
}
