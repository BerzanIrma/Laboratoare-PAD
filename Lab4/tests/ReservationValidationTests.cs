
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using HotelApi.Models;
using Xunit;

namespace HotelApi.UnitTests;

public class ReservationValidationTests
{
    [Fact]
    public void Reservation_MissingRequiredFields_ReturnsValidationErrors()
    {
        var reservation = new Reservation();

        var context = new ValidationContext(reservation);
        var results = new List<ValidationResult>();

        var isValid = Validator.TryValidateObject(
            reservation,
            context,
            results,
            validateAllProperties: true);

        Assert.False(isValid);
        Assert.NotEmpty(results);
    }
}
