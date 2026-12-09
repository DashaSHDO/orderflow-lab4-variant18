using FluentAssertions;
using OrderFlow.Domain;

namespace OrderFlow.Domain.Tests;

public class QuotingTests
{
    private readonly QuoteRules _rules = new() { PromoMinimum = 200m, ParcelSize = 30, FreeShippingThreshold = 2500m };

    [Theory]
    [InlineData(1000, 0)] [InlineData(1000.01, .10)] [InlineData(5000, .10)] [InlineData(5000.01, .15)]
    public void Volume_rate_uses_strict_boundaries(decimal subtotal, decimal expected)
        => Quoting.VolumeRate(subtotal, CustomerTier.Regular, _rules).Should().Be(expected);

    [Theory]
    [InlineData(200, true, true)] [InlineData(200.01, false, false)] [InlineData(200, false, false)]
    public void Promo_minimum_is_inclusive(decimal subtotal, bool firstOrder, bool expected)
        => Quoting.PromoApplies(" welcome ", subtotal, firstOrder, CustomerTier.Regular, _rules)
            .Should().Be(expected);

    [Theory]
    [InlineData(29, 1)] [InlineData(30, 1)] [InlineData(31, 2)] [InlineData(60, 2)] [InlineData(61, 3)]
    public void Every_started_parcel_counts(int quantity, int expected)
        => Quoting.Parcels(quantity, _rules).Should().Be(expected);

    [Theory]
    [InlineData(2499.99, 50)] [InlineData(2500, 50)] [InlineData(2500.01, 0)]
    public void Free_shipping_is_strictly_over_threshold(decimal net, decimal expected)
        => Quoting.ShippingFor(net, 1, _rules).Should().Be(expected);

    [Theory]
    [InlineData(1, true)] [InlineData(100, true)] [InlineData(0, false)] [InlineData(101, false)]
    public void Quantity_boundaries_are_inclusive(int quantity, bool accepted)
    {
        var action = () => Quoting.Calculate(new[] { Line(quantity) }, CustomerTier.Regular, null, false, _rules);
        if (accepted) action.Should().NotThrow();
        else action.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(1.005, 1.01)] [InlineData(-1.005, -1.01)]
    public void Half_cent_rounds_away_from_zero(decimal amount, decimal expected)
        => Quoting.Round(amount).Should().Be(expected);

    [Fact]
    public void Empty_order_has_zero_quote()
        => Quoting.Calculate(Array.Empty<OrderLine>(), CustomerTier.VIP, "WELCOME", true, _rules)
            .Should().Be(default(Quote));

    [Fact]
    public void Policy_example_one_is_computed_as_documented()
    {
        var lines = new[] { Line(2, 499m), Line(1, 189m), Line(1, 12.90m), Line(1, .10m) };
        Quoting.Calculate(lines, CustomerTier.Regular, "WELCOME", true, _rules)
            .Should().Be(new Quote(1200m, 180m, 1020m, 1, 50m, 214m, 1284m));
    }

    private static OrderLine Line(int quantity, decimal price = 1m) => new()
    { ProductName = "Test product", UnitPrice = price, Quantity = quantity };
}
