
using HotelApi.Services;
using Xunit;

namespace HotelApi.UnitTests;

public class ShardingServiceTests
{
    private readonly ShardingService _service = new();

    [Theory]
    [InlineData("507f1f77bcf86cd799439010", "A")]
    [InlineData("507f1f77bcf86cd799439012", "A")]
    [InlineData("507f1f77bcf86cd799439011", "B")]
    [InlineData("507f1f77bcf86cd799439013", "B")]
    public void GetShard_ReturnsCorrectShard(
        string hotelId,
        string expectedShard)
    {
        var result = _service.GetShard(hotelId);

        Assert.Equal(expectedShard, result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("A")]
    [InlineData(null)]
    public void GetShard_InvalidId_ThrowsArgumentException(
        string? hotelId)
    {
        Assert.Throws<ArgumentException>(
            () => _service.GetShard(hotelId!));
    }
}
