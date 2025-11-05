using FluentAssertions;
using ProductOrderAPI.Domain.ValueObjects;
using Xunit;

namespace ProductOrderAPI.Tests.Domain;

public class ValueObjectTests
{
    [Fact]
    public void Money_ShouldCreateValid_WithPositiveAmount()
    {
        // Arrange & Act
        var money = new Money(100.50m, "USD");

        // Assert
        money.Amount.Should().Be(100.50m);
        money.Currency.Should().Be("USD");
    }

    [Fact]
    public void Money_ShouldThrowException_WithNegativeAmount()
    {
        // Arrange & Act
        Action act = () => new Money(-10, "USD");

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("Amount cannot be negative*");
    }

    [Fact]
    public void Money_ShouldAdd_WithSameCurrency()
    {
        // Arrange
        var money1 = new Money(100, "USD");
        var money2 = new Money(50, "USD");

        // Act
        var result = money1.Add(money2);

        // Assert
        result.Amount.Should().Be(150);
        result.Currency.Should().Be("USD");
    }

    [Fact]
    public void Money_ShouldNotAdd_WithDifferentCurrency()
    {
        // Arrange
        var money1 = new Money(100, "USD");
        var money2 = new Money(50, "EUR");

        // Act
        Action act = () => money1.Add(money2);

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("Cannot add money with different currencies*");
    }

    [Fact]
    public void Money_ShouldMultiply_ByInteger()
    {
        // Arrange
        var money = new Money(25, "USD");

        // Act
        var result = money.Multiply(4);

        // Assert
        result.Amount.Should().Be(100);
        result.Currency.Should().Be("USD");
    }

    [Fact]
    public void Quantity_ShouldCreateValid_WithPositiveValue()
    {
        // Arrange & Act
        var quantity = new Quantity(10);

        // Assert
        quantity.Value.Should().Be(10);
    }

    [Fact]
    public void Quantity_ShouldThrowException_WithNegativeValue()
    {
        // Arrange & Act
        Action act = () => new Quantity(-5);

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("Quantity cannot be negative*");
    }

    [Fact]
    public void Quantity_ShouldAdd()
    {
        // Arrange
        var quantity1 = new Quantity(10);
        var quantity2 = new Quantity(5);

        // Act
        var result = quantity1.Add(quantity2);

        // Assert
        result.Value.Should().Be(15);
    }

    [Fact]
    public void Quantity_ShouldSubtract()
    {
        // Arrange
        var quantity1 = new Quantity(10);
        var quantity2 = new Quantity(3);

        // Act
        var result = quantity1.Subtract(quantity2);

        // Assert
        result.Value.Should().Be(7);
    }

    [Fact]
    public void Address_ShouldCreateValid_WithRequiredFields()
    {
        // Arrange & Act
        var address = new Address("123 Main St", "New York", "NY", "10001", "USA");

        // Assert
        address.Street.Should().Be("123 Main St");
        address.City.Should().Be("New York");
        address.State.Should().Be("NY");
        address.PostalCode.Should().Be("10001");
        address.Country.Should().Be("USA");
    }

    [Fact]
    public void Address_ShouldThrowException_WithEmptyStreet()
    {
        // Arrange & Act
        Action act = () => new Address("", "New York", "NY", "10001", "USA");

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("Street cannot be empty*");
    }

    [Fact]
    public void Address_ShouldThrowException_WithEmptyCity()
    {
        // Arrange & Act
        Action act = () => new Address("123 Main St", "", "NY", "10001", "USA");

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("City cannot be empty*");
    }

    [Fact]
    public void Address_ShouldThrowException_WithEmptyCountry()
    {
        // Arrange & Act
        Action act = () => new Address("123 Main St", "New York", "NY", "10001", "");

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("Country cannot be empty*");
    }
}
