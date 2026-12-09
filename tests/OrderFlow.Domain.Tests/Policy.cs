using OrderFlow.Domain;

namespace OrderFlow.Domain.Tests;

/// <summary>Single source for the three variant-18 policy values.</summary>
public static class Policy
{
    public const decimal PromoMinimum = 200.00m;
    public const int ParcelSize = 30;
    public const decimal FreeShippingThreshold = 2500.00m;
    public static QuoteRules Rules => new()
    {
        PromoMinimum = PromoMinimum,
        ParcelSize = ParcelSize,
        FreeShippingThreshold = FreeShippingThreshold
    };

    public static IEnumerable<object[]> PromoBoundaryData => new[]
    {
        new object[] { PromoMinimum - 0.01m, true, CustomerTier.Regular, false }, // T12: one cent below M
        new object[] { PromoMinimum, true, CustomerTier.Regular, true }, // T13: exactly M qualifies
        new object[] { PromoMinimum + 0.01m, true, CustomerTier.Regular, true }, // T14: one cent above M
    };

    public static IEnumerable<object[]> ParcelBoundaryData => new[]
    {
        new object[] { 0, 0 }, // T22: empty quantity
        new object[] { 1, 1 }, // T23: one item
        new object[] { ParcelSize - 1, 1 }, // T24: one below P
        new object[] { ParcelSize, 1 }, // T25: exactly P
        new object[] { ParcelSize + 1, 2 }, // T26: one over P
        new object[] { 2 * ParcelSize, 2 }, // T27: exactly two parcels
        new object[] { 2 * ParcelSize + 1, 3 }, // T28: one over 2P
    };

    public static IEnumerable<object[]> FreeShippingBoundaryData => new[]
    {
        new object[] { FreeShippingThreshold - 0.01m, 100m }, // T29: one cent below F
        new object[] { FreeShippingThreshold, 100m }, // T30: at F still costs two parcels
        new object[] { FreeShippingThreshold + 0.01m, 0m }, // T31: one cent over F
    };
}
