using Kotz.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;

namespace AkkoTests.Models;

/// <summary>
/// Dummy object used for testing.
/// </summary>
internal record MockObject(int Id, string Name);

[Service<ITestModel>(ServiceLifetime.Singleton)]
internal record MockSingleton(int Id, string Name) : ITestModel;

[Service<IEmpty>(ServiceLifetime.Singleton)]
internal record MockWrong(int Id, string Name) : ITestModel;