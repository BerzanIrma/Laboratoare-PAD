
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Xunit;

namespace HotelApi.IntegrationTests;

[Collection("Hotel API Integration")]
public class HotelsIntegrationTests
{
    private readonly HttpClient _client;
    private readonly IntegrationTestsFixture _fixture;

    public HotelsIntegrationTests(IntegrationTestsFixture fixture)
    {
        _fixture = fixture;
        _client = fixture.Factory.CreateClient();
    }

    private static object CreateHotel(
        string name = "Hotel Central",
        int stars = 4)
    {
        return new
        {
            name,
            city = "Chisinau",
            address = "Stefan cel Mare 1",
            stars,
            totalRooms = 50,
            pricePerNight = 100,
            updatedAt = DateTime.UtcNow
        };
    }

    private static object CreateReservation(string hotelId)
    {
        return new
        {
            hotelId,
            guestName = "Ion Popescu",
            guestEmail = "ion@example.com",
            checkIn = DateTime.UtcNow.AddDays(2),
            checkOut = DateTime.UtcNow.AddDays(5),
            rooms = 1,
            status = "confirmed",
            createdAt = DateTime.UtcNow
        };
    }

    private static string GetId(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.GetProperty("id").GetString()!;
    }

    [Fact]
    public async Task PostHotel_ThenGetHotel_ReturnsCreatedHotel()
    {
        var response = await _client.PostAsJsonAsync(
            "/hotels", CreateHotel());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var json = await response.Content.ReadAsStringAsync();
        var id = GetId(json);

        var getResponse = await _client.GetAsync($"/hotels/{id}");

        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
    }

    [Fact]
    public async Task GetHotel_FirstDatabase_ThenCache()
    {
        var post = await _client.PostAsJsonAsync(
            "/hotels", CreateHotel());

        Assert.Equal(HttpStatusCode.Created, post.StatusCode);

        var id = GetId(await post.Content.ReadAsStringAsync());

        var first = await _client.GetAsync($"/hotels/{id}");
        var second = await _client.GetAsync($"/hotels/{id}");

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);

        Assert.Equal(
            "database",
            first.Headers.GetValues("X-Data-Source").First());

        Assert.Equal(
            "cache",
            second.Headers.GetValues("X-Data-Source").First());
    }

    [Fact]
    public async Task PutHotel_ThenGet_ReturnsUpdatedData()
    {
        var post = await _client.PostAsJsonAsync(
            "/hotels", CreateHotel());

        var id = GetId(await post.Content.ReadAsStringAsync());

        var update = await _client.PutAsJsonAsync(
            $"/hotels/{id}", CreateHotel("Updated Hotel", 5));

        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);

        var get = await _client.GetAsync($"/hotels/{id}");

        Assert.Equal(HttpStatusCode.OK, get.StatusCode);

        Assert.Equal(
            "database",
            get.Headers.GetValues("X-Data-Source").First());

        var hotel = await get.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            "Updated Hotel",
            hotel.GetProperty("name").GetString());
    }

    [Fact]
    public async Task GetHotels_AcceptXml_ReturnsXml()
    {
        var post = await _client.PostAsJsonAsync(
            "/hotels", CreateHotel());

        Assert.Equal(HttpStatusCode.Created, post.StatusCode);

        using var request = new HttpRequestMessage(
            HttpMethod.Get, "/hotels");

        request.Headers.Accept.Add(
            new MediaTypeWithQualityHeaderValue("application/xml"));

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();

        Assert.Contains("<ArrayOfHotel", content);
    }

    [Fact]
    public async Task PostHotel_InvalidStars_ReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync(
            "/hotels", CreateHotel("Invalid Hotel", 7));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostReservation_ReturnsCreatedAndShardHeader()
    {
        var postHotel = await _client.PostAsJsonAsync(
            "/hotels", CreateHotel());

        var hotelId = GetId(
            await postHotel.Content.ReadAsStringAsync());

        // simulam SyncService: hotelul trebuie sa existe si in baza shard-ului lui
        await _fixture.SyncHotelAsync(hotelId);

        var response = await _client.PostAsJsonAsync(
            $"/hotels/{hotelId}/reservations",
            CreateReservation(hotelId));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.True(response.Headers.Contains("X-Shard"));
    }

    [Fact]
    public async Task DeleteReservation_CancelsReservation()
    {
        var postHotel = await _client.PostAsJsonAsync(
            "/hotels", CreateHotel());

        var hotelId = GetId(
            await postHotel.Content.ReadAsStringAsync());

        // simulam SyncService: hotelul trebuie sa existe si in baza shard-ului lui
        await _fixture.SyncHotelAsync(hotelId);

        var postReservation = await _client.PostAsJsonAsync(
            $"/hotels/{hotelId}/reservations",
            CreateReservation(hotelId));

        Assert.Equal(HttpStatusCode.Created, postReservation.StatusCode);

        var reservationId = GetId(
            await postReservation.Content.ReadAsStringAsync());

        var delete = await _client.DeleteAsync(
            $"/hotels/{hotelId}/reservations/{reservationId}");

        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

        var get = await _client.GetAsync(
            $"/hotels/{hotelId}/reservations/{reservationId}");

        Assert.Equal(HttpStatusCode.OK, get.StatusCode);

        var reservation =
            await get.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            "cancelled",
            reservation.GetProperty("status").GetString());
    }

    [Fact]
    public async Task DeleteHotel_ThenGet_ReturnsNotFound()
    {
        var post = await _client.PostAsJsonAsync(
            "/hotels", CreateHotel());

        var id = GetId(await post.Content.ReadAsStringAsync());

        var delete = await _client.DeleteAsync($"/hotels/{id}");

        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

        var get = await _client.GetAsync($"/hotels/{id}");

        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
    }
}
