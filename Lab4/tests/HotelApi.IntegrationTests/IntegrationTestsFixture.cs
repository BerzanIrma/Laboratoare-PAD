
using DotNet.Testcontainers.Builders;
using MongoDB.Bson;
using MongoDB.Driver;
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

    // In cloud, SyncService copiaza hotelurile intre baza A si baza B.
    // In teste nu ruleaza SyncService, asa ca simulam copierea: hotelul creat
    // de API (grupul A) e copiat si in baza B. Altfel, pentru un hotel al carui
    // ID cade in shard-ul B, API-ul nu l-ar gasi la crearea unei rezervari.
    public async Task SyncHotelAsync(string hotelId)
    {
        var hotelsA = new MongoClient(_mongoA.GetConnectionString())
            .GetDatabase("hotelsdb").GetCollection<BsonDocument>("hotels");
        var hotelsB = new MongoClient(_mongoB.GetConnectionString())
            .GetDatabase("hotelsdb").GetCollection<BsonDocument>("hotels");

        var filter = ObjectId.TryParse(hotelId, out var objectId)
            ? Builders<BsonDocument>.Filter.Or(
                Builders<BsonDocument>.Filter.Eq("_id", objectId),
                Builders<BsonDocument>.Filter.Eq("_id", hotelId))
            : Builders<BsonDocument>.Filter.Eq("_id", hotelId);

        var hotel = await hotelsA.Find(filter).FirstOrDefaultAsync();
        if (hotel != null)
        {
            await hotelsB.ReplaceOneAsync(filter, hotel, new ReplaceOptions { IsUpsert = true });
        }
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
