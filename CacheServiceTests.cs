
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
        var json = """{"name":"Hotel Central"}""";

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
        _databaseMock
            .Setup(db => db.StringSetAsync(
                It.IsAny<RedisKey>(),
                It.IsAny<RedisValue>(),
                It.IsAny<TimeSpan?>(),
                It.IsAny<When>(),
                It.IsAny<CommandFlags>()))
            .ReturnsAsync(true);

        await _cacheService.SetAsync("hotel-1", new TestHotel
        {
            Name = "Hotel Central"
        });

        _databaseMock.Verify(db => db.StringSetAsync(
            It.IsAny<RedisKey>(),
            It.IsAny<RedisValue>(),
            It.Is<TimeSpan?>(expiration =>
                expiration == TimeSpan.FromSeconds(60)),
            It.IsAny<When>(),
            It.IsAny<CommandFlags>()),
            Times.Once);
    }

    private class TestHotel
    {
        public string Name { get; set; } = string.Empty;
    }
}
