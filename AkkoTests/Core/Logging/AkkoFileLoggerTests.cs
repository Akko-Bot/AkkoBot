using AkkoCore.Common;
using AkkoCore.Services.Logging;
using System;
using System.IO;
using Xunit;

namespace AkkoTests.Core.Logging;

public sealed class AkkoFileLoggerTests
{
    [Fact]
    internal void LogsAreSavedInTheLogsDirectoryTest()
    {
        var id = Guid.NewGuid().ToString("N");
        var filePath = Path.Combine(AkkoEnvironment.LogsDirectory, $"AkkoLog_{id}.txt");

        try
        {
            using (var logger = new AkkoFileLogger(timeFormat: $"'{id}'"))
                logger.CacheLogging("test");

            Assert.Equal("test", File.ReadAllText(filePath));
        }
        finally
        {
            File.Delete(filePath);
        }
    }
}
