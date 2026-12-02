
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using HotelApi.Models;
using Xunit;

namespace HotelApi.UnitTests;

public class HotelValidationTests
{
    private static bool IsValid(Hotel hotel)
    {
        var context = new ValidationContext(hotel);
        var results = new List<ValidationResult>();

        return Validator.TryValidateObject(
            hotel,
            context,
            results,
            validateAllProperties: true);
    }

    private static Hotel CreateValidHotel(int stars)
    {
        return new Hotel
        {
            Name = "Hotel Central",
            City = "Chisinau",
            Address = "Strada Stefan cel Mare",
            Stars = stars,
            TotalRooms = 50,
            PricePerNight = 100,
            UpdatedAt = DateTime.UtcNow
        };
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(4, true)]
    [InlineData(6, false)]
    public void Hotel_StarsValidation(
        int stars,
        bool expected)
    {
        var hotel = CreateValidHotel(stars);

        Assert.Equal(expected, IsValid(hotel));
    }
}
