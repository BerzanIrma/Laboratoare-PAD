using System.ComponentModel;
using System.Net.Http.Json;
using ModelContextProtocol.Server;

namespace HotelMcp.Tools;

// Tool-urile MCP: fiecare metoda devine un tool pe care asistentul AI il poate chema.
// Descrierile ([Description]) ajung la AI, ca sa stie cand si cum sa foloseasca tool-ul.
[McpServerToolType]
public static class HotelTools
{
    // ---------- Hoteluri ----------

    [McpServerTool(Name = "list_hotels"), Description("Lists hotels with pagination, optionally filtered by city.")]
    public static async Task<string> ListHotels(
        HttpClient http,
        [Description("How many hotels to skip (default 0)")] int offset = 0,
        [Description("How many hotels to return (default 10, max 50)")] int limit = 10,
                [Description("Optional city filter, e.g. Chisinau. Leave empty for all cities")] string city = "")
    {
        var url = $"hotels?offset={offset}&limit={Math.Clamp(limit, 1, 50)}";
        if (!string.IsNullOrWhiteSpace(city)) url += $"&city={Uri.EscapeDataString(city)}";
        return await Send(http, HttpMethod.Get, url);
    }

    [McpServerTool(Name = "get_hotel"), Description("Returns one hotel by its id (24 hex characters).")]
    public static async Task<string> GetHotel(
        HttpClient http,
        [Description("Hotel id, 24 hex characters")] string id)
        => await Send(http, HttpMethod.Get, $"hotels/{id}");

    [McpServerTool(Name = "create_hotel"), Description("Creates a new hotel and returns it with its new id.")]
    public static async Task<string> CreateHotel(
        HttpClient http,
        [Description("Hotel name")] string name,
        [Description("City")] string city,
        [Description("Street address")] string address,
        [Description("Stars, from 1 to 5")] int stars,
        [Description("Total number of rooms")] int totalRooms,
        [Description("Price per night")] decimal pricePerNight)
        => await Send(http, HttpMethod.Post, "hotels",
            new { name, city, address, stars, totalRooms, pricePerNight });

    [McpServerTool(Name = "update_hotel"), Description("Replaces all the data of an existing hotel.")]
    public static async Task<string> UpdateHotel(
        HttpClient http,
        [Description("Hotel id, 24 hex characters")] string id,
        [Description("Hotel name")] string name,
        [Description("City")] string city,
        [Description("Street address")] string address,
        [Description("Stars, from 1 to 5")] int stars,
        [Description("Total number of rooms")] int totalRooms,
        [Description("Price per night")] decimal pricePerNight)
        => await Send(http, HttpMethod.Put, $"hotels/{id}",
            new { name, city, address, stars, totalRooms, pricePerNight });

    [McpServerTool(Name = "delete_hotel"), Description("Deletes a hotel by its id.")]
    public static async Task<string> DeleteHotel(
        HttpClient http,
        [Description("Hotel id, 24 hex characters")] string id)
        => await Send(http, HttpMethod.Delete, $"hotels/{id}");

    // ---------- Rezervari ----------

    [McpServerTool(Name = "list_reservations"), Description("Lists the reservations of one hotel.")]
    public static async Task<string> ListReservations(
        HttpClient http,
        [Description("Hotel id, 24 hex characters")] string hotelId,
        [Description("How many reservations to skip (default 0)")] int offset = 0,
        [Description("How many reservations to return (default 10, max 50)")] int limit = 10)
        => await Send(http, HttpMethod.Get,
            $"hotels/{hotelId}/reservations?offset={offset}&limit={Math.Clamp(limit, 1, 50)}");

    [McpServerTool(Name = "create_reservation"), Description("Creates a reservation at a hotel. Dates use the format YYYY-MM-DD.")]
    public static async Task<string> CreateReservation(
        HttpClient http,
        [Description("Hotel id, 24 hex characters")] string hotelId,
        [Description("Guest full name")] string guestName,
        [Description("Guest email")] string guestEmail,
        [Description("Check-in date, YYYY-MM-DD")] string checkIn,
        [Description("Check-out date, YYYY-MM-DD")] string checkOut,
        [Description("Number of rooms (default 1)")] int rooms = 1)
        => await Send(http, HttpMethod.Post, $"hotels/{hotelId}/reservations",
            new { hotelId, guestName, guestEmail, checkIn, checkOut, rooms, status = "confirmed" });

    [McpServerTool(Name = "cancel_reservation"), Description("Cancels a reservation (its status becomes cancelled).")]
    public static async Task<string> CancelReservation(
        HttpClient http,
        [Description("Hotel id, 24 hex characters")] string hotelId,
        [Description("Reservation id, 24 hex characters")] string reservationId)
        => await Send(http, HttpMethod.Delete, $"hotels/{hotelId}/reservations/{reservationId}");

    // ---------- Ajutor comun ----------

    // Trimite cererea la Gateway si intoarce: codul HTTP, header-ele noastre
    // (instanta, sursa datelor, shard-ul) si corpul raspunsului.
    private static async Task<string> Send(HttpClient http, HttpMethod method, string url, object? body = null)
    {
        using var request = new HttpRequestMessage(method, url);
        if (body != null) request.Content = JsonContent.Create(body);

        try
        {
            using var response = await http.SendAsync(request);
            var text = await response.Content.ReadAsStringAsync();

            return $"HTTP {(int)response.StatusCode} {response.StatusCode}\n" +
                   $"X-Instance: {Header(response, "X-Instance")}\n" +
                   $"X-Data-Source: {Header(response, "X-Data-Source")}\n" +
                   $"X-Shard: {Header(response, "X-Shard")}\n\n" +
                   (string.IsNullOrWhiteSpace(text) ? "(fara continut)" : text);
        }
        catch (Exception ex)
        {
            return $"Eroare la apelul {method} {url}: {ex.Message}";
        }
    }

    private static string Header(HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues(name, out var values) ? string.Join(",", values) : "-";
}
