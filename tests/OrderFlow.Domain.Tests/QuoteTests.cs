using FluentAssertions;
using OrderFlow.Domain;

namespace OrderFlow.Domain.Tests;

public class QuoteTests
{
    [Theory]
    [InlineData(999.99, 0.00)] // T1: below volume threshold
    [InlineData(1000.00, 0.00)] // T2: exactly on volume threshold
    [InlineData(1000.01, 0.10)] // T3: first cent above volume threshold
    [InlineData(4999.99, 0.10)] // T4: below large-order threshold
    [InlineData(5000.00, 0.10)] // T5: exactly on large-order threshold
    [InlineData(5000.01, 0.15)] // T6: first cent above large-order threshold
    public void A_regular_customer_gets_the_rate_for_their_subtotal(decimal subtotal, decimal expectedRate)
    {
        var rules = Policy.Rules;

        decimal rate = Quoting.VolumeRate(subtotal, CustomerTier.Regular, rules);

        rate.Should().Be(expectedRate);
    }

    [Theory]
    [InlineData(999.99, 0.00)] // T7: VIP does not earn a bonus without a volume rate
    [InlineData(1000.00, 0.00)] // T8: equality remains in the no-discount band
    [InlineData(1000.01, 0.15)] // T9: volume rate plus VIP bonus
    [InlineData(5000.00, 0.15)] // T10: large-order limit is included in volume band
    [InlineData(5000.01, 0.20)] // T11: large-order rate plus VIP bonus
    public void A_vip_gets_the_band_rate_plus_bonus_only_over_each_threshold(decimal subtotal, decimal expectedRate)
    {
        var rules = Policy.Rules;

        decimal rate = Quoting.VolumeRate(subtotal, CustomerTier.VIP, rules);

        rate.Should().Be(expectedRate);
    }

    [Theory]
    [MemberData(nameof(Policy.PromoBoundaryData), MemberType = typeof(Policy))]
    public void A_first_regular_order_needs_at_least_the_variant_minimum_for_promo(decimal subtotal, bool first,
        CustomerTier tier, bool expected)
    {
        var rules = Policy.Rules;

        bool applies = Quoting.PromoApplies("WELCOME", subtotal, first, tier, rules);

        applies.Should().Be(expected);
    }

    [Theory]
    [InlineData("welcome", true)] // T15: code comparison ignores letter case
    [InlineData(" WELCOME ", true)] // T16: surrounding spaces are ignored
    [InlineData("OTHER", false)] // T17: a different code does not qualify
    [InlineData("", false)] // T18: empty code does not qualify
    public void Promo_code_matching_is_case_and_outer_space_insensitive(string code, bool expected)
    {
        var rules = Policy.Rules;

        bool applies = Quoting.PromoApplies(code, Policy.PromoMinimum, true, CustomerTier.Regular, rules);

        applies.Should().Be(expected);
    }

    [Theory]
    [InlineData(false, CustomerTier.Regular, false)] // T19: neither first order nor VIP
    [InlineData(false, CustomerTier.VIP, true)] // T20: VIP qualifies on a repeat order
    [InlineData(true, CustomerTier.Regular, true)] // T21: first order qualifies for Regular
    public void Promo_requires_first_order_or_vip(bool first, CustomerTier tier, bool expected)
    {
        var rules = Policy.Rules;

        bool applies = Quoting.PromoApplies("WELCOME", Policy.PromoMinimum, first, tier, rules);

        applies.Should().Be(expected);
    }

    [Theory]
    [MemberData(nameof(Policy.ParcelBoundaryData), MemberType = typeof(Policy))]
    public void Every_started_variant_parcel_is_counted(int quantity, int expectedParcels)
    {
        var rules = Policy.Rules;

        int parcels = Quoting.Parcels(quantity, rules);

        parcels.Should().Be(expectedParcels);
    }

    [Theory]
    [MemberData(nameof(Policy.FreeShippingBoundaryData), MemberType = typeof(Policy))]
    public void Shipping_is_free_only_when_net_is_over_the_variant_threshold(decimal net, decimal expectedShipping)
    {
        var rules = Policy.Rules;

        decimal shipping = Quoting.ShippingFor(net, 2, rules);

        shipping.Should().Be(expectedShipping);
    }

    [Theory]
    [InlineData(1)] // T32: minimum accepted quantity
    [InlineData(100)] // T33: maximum accepted quantity
    public void A_line_quantity_inside_the_inclusive_range_is_accepted(int quantity)
    {
        var line = Line(quantity);
        var rules = Policy.Rules;

        Action calculate = () => Quoting.Calculate(new[] { line }, CustomerTier.Regular, null, false, rules);

        calculate.Should().NotThrow();
    }

    [Theory]
    [InlineData(0)] // T34: below minimum
    [InlineData(-1)] // T35: negative quantity
    public void A_line_below_one_is_rejected_with_the_product_name(int quantity)
    {
        var line = Line(quantity);
        var rules = Policy.Rules;

        Action calculate = () => Quoting.Calculate(new[] { line }, CustomerTier.Regular, null, false, rules);

        calculate.Should().Throw<DomainException>().WithMessage("*Test product*");
    }

    [Theory]
    [InlineData(101)] // T36: first quantity above maximum
    [InlineData(150)] // T37: another invalid quantity
    public void A_line_above_one_hundred_is_rejected_with_the_product_name(int quantity)
    {
        var line = Line(quantity);
        var rules = Policy.Rules;

        Action calculate = () => Quoting.Calculate(new[] { line }, CustomerTier.Regular, null, false, rules);

        calculate.Should().Throw<DomainException>().WithMessage("*Test product*");
    }

    [Theory]
    [InlineData(1.005, 1.01)] // T38: positive half-cent rounds away from zero
    [InlineData(-1.005, -1.01)] // T39: negative half-cent rounds away from zero
    [InlineData(1.004, 1.00)] // T40: just below half-cent
    public void Money_rounding_uses_away_from_zero_at_the_cent_boundary(decimal amount, decimal expected)
    {
        var rules = Policy.Rules;

        decimal rounded = Quoting.Round(amount);

        rounded.Should().Be(expected);
    }

    [Fact]
    public void An_empty_order_returns_zero_for_each_quote_amount() // T41: empty input skips line loop
    {
        var rules = Policy.Rules;

        Quote quote = Quoting.Calculate(Array.Empty<OrderLine>(), CustomerTier.VIP, "WELCOME", true, rules);

        quote.Should().Be(default(Quote));
    }

    [Fact]
    public void A_zero_price_line_is_allowed() // T42: lower valid price boundary
    {
        var line = Line(1, 0m);
        var rules = Policy.Rules;

        Action calculate = () => Quoting.Calculate(new[] { line }, CustomerTier.Regular, null, false, rules);

        calculate.Should().NotThrow();
    }

    [Fact]
    public void A_negative_price_line_is_rejected_with_the_product_name() // T43: outside valid price class
    {
        var line = Line(1, -0.01m);
        var rules = Policy.Rules;

        Action calculate = () => Quoting.Calculate(new[] { line }, CustomerTier.Regular, null, false, rules);

        calculate.Should().Throw<DomainException>().WithMessage("*Test product*");
    }

    [Fact]
    public void Subtotal_is_the_sum_of_unit_price_times_quantity_across_lines() // T44: one line and multiple lines
    {
        var lines = new[] { Line(2, 12.50m), Line(3, 1m) };
        var rules = Policy.Rules;

        Quote quote = Quoting.Calculate(lines, CustomerTier.Regular, null, false, rules);

        quote.Subtotal.Should().Be(28.00m, because: "two items at 12.50 plus three items at 1.00 total 28.00");
    }

    [Fact]
    public void The_written_regular_first_order_example_has_all_seven_amounts() // T45: policy example one
    {
        var lines = new[] { Line(2, 499m), Line(1, 189m), Line(1, 12.90m), Line(1, .10m) };
        var rules = Policy.Rules;

        Quote quote = Quoting.Calculate(lines, CustomerTier.Regular, "WELCOME", true, rules);

        quote.Should().Be(new Quote(1200m, 180m, 1020m, 1, 50m, 214m, 1284m));
    }

    [Fact]
    public void The_written_vip_large_order_example_has_all_seven_amounts() // T46: policy example two, with variant parcel size
    {
        var lines = new[] { Line(58, 89.90m) };
        var rules = Policy.Rules;

        Quote quote = Quoting.Calculate(lines, CustomerTier.VIP, null, false, rules);

        quote.Should().Be(new Quote(5214.20m, 1042.84m, 4171.36m, 2, 0m, 834.27m, 5005.63m));
    }

    [Fact]
    public void Parcel_count_uses_the_sum_of_quantities_across_lines() // T47: total 40 exceeds P even though each line does not
    {
        var lines = new[] { Line(20), Line(20) };
        var rules = Policy.Rules;

        Quote quote = Quoting.Calculate(lines, CustomerTier.Regular, null, false, rules);

        quote.Parcels.Should().Be(2, because: "40 items need two parcels of 30 even though neither line has 30 items");
    }

    [Fact]
    public void A_null_line_collection_is_rejected_as_an_invalid_argument() // T48: method input guard
    {
        var rules = Policy.Rules;

        Action calculate = () => Quoting.Calculate(null!, CustomerTier.Regular, null, false, rules);

        calculate.Should().Throw<ArgumentNullException>().WithParameterName("lines");
    }

    [Fact]
    public void An_unsupported_customer_tier_is_rejected() // T49: enum domain guard
    {
        var rules = Policy.Rules;

        Action calculate = () => Quoting.Calculate(new[] { Line(1, 1200m) }, (CustomerTier)999, null, false, rules);

        calculate.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("tier")
            .WithMessage("*unknown customer tier*");
    }

    private static OrderLine Line(int quantity, decimal price = 1m) => new()
    { ProductName = "Test product", UnitPrice = price, Quantity = quantity };
}

