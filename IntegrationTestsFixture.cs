
using DotNet.Testcontainers.Builders;
using Testcontainers.MongoDb;
using Testcontainers.Redis;
using Xunit;

namespace HotelApi.IntegrationTests;

public class IntegrationTestsFixture : IAsyncLifetime
{
    private readonly MongoDbContainer _mongoA;
    private readonly MongoDbContainer _mongoB;
    private readonly RedisContainer _redis;

    public HotelApiFactory Factory { get; private set; } = null!;

    public IntegrationTestsFixture()
    {
        _mongoA = new MongoDbBuilder()
            .WithImage("mongo:7.0")
            .Build();

        _mongoB = new MongoDbBuilder()
            .WithImage("mongo:7.0")
            .Build();

        _redis = new RedisBuilder()
            .WithImage("redis:7.2-alpine")
            .Build();
    }

    public async Task InitializeAsync()
    {
        await _mongoA.StartAsync();
        await _mongoB.StartAsync();
        await _redis.StartAsync();

        Environment.SetEnvironmentVariable(
            "MONGO_A", _mongoA.GetConnectionString());

        Environment.SetEnvironmentVariable(
            "MONGO_B", _mongoB.GetConnectionString());

        Environment.SetEnvironmentVariable(
            "REDIS", _redis.GetConnectionString());

        Environment.SetEnvironmentVariable("API_GROUP", "A");

        Factory = new HotelApiFactory();
    }

    public async Task DisposeAsync()
    {
        Factory?.Dispose();

        Environment.SetEnvironmentVariable("MONGO_A", null);
        Environment.SetEnvironmentVariable("MONGO_B", null);
        Environment.SetEnvironmentVariable("REDIS", null);
        Environment.SetEnvironmentVariable("API_GROUP", null);

        await _mongoA.DisposeAsync();
        await _mongoB.DisposeAsync();
        await _redis.DisposeAsync();
    }
}

[CollectionDefinition("Hotel API Integration")]
public class HotelApiCollection :
    ICollectionFixture<IntegrationTestsFixture>
{
}
