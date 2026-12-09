using FluentAssertions;
using OrderFlow.Domain;

namespace OrderFlow.Domain.Tests;

public class PromoMcdcTests
{
    // Decision: A && B && (C || D). Rows 7, 11, 13-15 form five tests with independence pairs for all four conditions.
    [Theory]
    [InlineData("INVALID", 200.00, true, CustomerTier.Regular, false)] // row 7: A changes from true to false
    [InlineData("WELCOME", 200.00, true, CustomerTier.Regular, true)] // row 15: base true result
    [InlineData("WELCOME", 199.99, true, CustomerTier.Regular, false)] // row 11: B changes from true to false
    [InlineData("WELCOME", 200.00, false, CustomerTier.Regular, false)] // row 13: C changes from true to false
    [InlineData("WELCOME", 200.00, false, CustomerTier.VIP, true)] // row 14: D changes from false to true
    public void Promo_decision_uses_each_condition_independently(string code, decimal subtotal,
        bool firstOrder, CustomerTier tier, bool expected)
    {
        var rules = Policy.Rules;

        bool applies = Quoting.PromoApplies(code, subtotal, firstOrder, tier, rules);

        applies.Should().Be(expected);
    }
}
