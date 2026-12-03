
using HotelApi.Services;
using Moq;
using StackExchange.Redis;
using Xunit;

namespace HotelApi.UnitTests;

public class CacheServiceTests
{
    private readonly Mock<IConnectionMultiplexer> _redisMock;
    private readonly Mock<IDatabase> _databaseMock;
    private readonly CacheService _cacheService;

    public CacheServiceTests()
    {
        _redisMock = new Mock<IConnectionMultiplexer>();
        _databaseMock = new Mock<IDatabase>();

        _redisMock
            .Setup(redis => redis.GetDatabase(
                It.IsAny<int>(),
                It.IsAny<object>()))
            .Returns(_databaseMock.Object);

        _cacheService = new CacheService(_redisMock.Object);
    }

    [Fact]
    public async Task GetAsync_MissingKey_ReturnsDefault()
    {
        _databaseMock
            .Setup(db => db.StringGetAsync(
                It.IsAny<RedisKey>(),
                It.IsAny<CommandFlags>()))
            .ReturnsAsync(RedisValue.Null);

        var result = await _cacheService.GetAsync<string>("missing-key");

        Assert.Null(result);
    }

    [Fact]
    public async Task GetAsync_ExistingKey_ReturnsObject()
    {
        // CacheService salveaza cu System.Text.Json implicit, deci proprietatile au majuscula (Name)
        var json = """{"Name":"Hotel Central"}""";

        _databaseMock
            .Setup(db => db.StringGetAsync(
                It.IsAny<RedisKey>(),
                It.IsAny<CommandFlags>()))
            .ReturnsAsync((RedisValue)json);

        var result = await _cacheService.GetAsync<TestHotel>("hotel-1");

        Assert.NotNull(result);
        Assert.Equal("Hotel Central", result.Name);
    }

    [Fact]
    public async Task SetAsync_Uses60SecondsExpirationByDefault()
    {
        await _cacheService.SetAsync("hotel-1", new TestHotel
        {
            Name = "Hotel Central"
        });

        // StackExchange.Redis 3.x foloseste o varianta noua a StringSetAsync, cu tipul
        // Expiration ("EX 60" = expira in 60 de secunde), deci verificam apelul efectuat.
        var call = Assert.Single(_databaseMock.Invocations,
            invocation => invocation.Method.Name == "StringSetAsync");

        Assert.Equal("hotel-1", call.Arguments[0]?.ToString());
        Assert.Equal("EX 60", call.Arguments[2]?.ToString());
    }

    private class TestHotel
    {
        public string Name { get; set; } = string.Empty;
    }
}
