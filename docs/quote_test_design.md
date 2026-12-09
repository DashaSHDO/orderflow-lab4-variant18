# Quote engine test design — variant 18

**System:** OrderFlow 1.3, `Quoting` domain engine  
**Variant parameters:** `M = PromoMinimum = 200.00`, `P = ParcelSize = 30`, `F = FreeShippingThreshold = 2,500.00`  
**Design basis:** approved `kit/QUOTE_POLICY.md`; tests are black-box with respect to `Quoting.cs` until the red run is recorded.

## 1. Inputs, outputs, and equivalence classes

| Input | Type / domain | Policy says | Policy does not say |
|---|---|---|---|
| Order lines | Collection of product, unit price, quantity | Qty 1..100 inclusive; price nonnegative; subtotal is sum of line totals; empty collection is zero quote | Maximum collection length, currency overflow behavior, null collection behavior |
| Customer tier | Regular or VIP | VIP bonus applies when a volume band applies; promo can apply to first order or VIP | Other/future tiers |
| Promo code | Nullable text | WELCOME; case and outer spaces ignored; subtotal >= M; first order OR VIP | Unicode normalization, locale-sensitive matching |
| First-order flag | Boolean | Promo eligibility condition | How the application establishes purchase history |
| Policy parameters | Decimal rates/thresholds and integer P/quantity | Defaults are explicit; variant changes M/P/F only | Invalid parameter configurations |
| Result | Quote with seven fields | Empty quote all zero; arithmetic and rounding rules specified | Serialization or persistence representation |

Output classes: empty quote; rejected quote (invalid quantity or negative price); valid quote without volume discount; volume band; large-order band; quote with promo; quote with parcels charged; quote with free shipping. Every valid quote includes subtotal, discount, net, parcels, shipping, VAT and total.

Input equivalence classes:

- Lines: empty; one valid line; multiple valid lines; quantity below 1; quantity 1; interior 2..99; quantity 100; quantity above 100; price zero; positive price; negative price.
- Tier: Regular; VIP.
- Promo: null/empty; wrong code; matching code with case/space variation.
- Subtotal for volume: <=1000; (1000,5000]; >5000.
- Subtotal for promo: <200; =200; >200.
- First order: false; true.
- Total quantity relative to P=30: zero; 1..29; 30; 31..59; 60; 61+.
- Net relative to F=2500: <2500; =2500; >2500.
- Money midpoint: below half-cent; positive half-cent; negative half-cent.

Interaction classes: subtotal × tier selects band and VIP bonus; promo match × minimum × first-order × VIP selects the added promo rate; subtotal and discount determine net, then net × F determines free shipping; sum of line quantities × P determines parcel count; net + shipping × VAT rate determines VAT and total.

## 2. Policy example experiment

Before inspecting implementation, calculate the two examples in `QUOTE_POLICY.md` from the written arithmetic. Example 1 yields subtotal 1,200.00, discount 180.00, net 1,020.00, one parcel, shipping 50.00, VAT 214.00, total 1,284.00. For variant 18, example 2 retains subtotal 5,214.20, discount 1,042.84, net 4,171.36, VAT 834.27, total 5,005.63; its parcel count is **2**, because variant 18 has P=30 rather than the home-market P=20. Shipping remains zero because net exceeds F=2,500.00.

## 3. Boundaries and test points

| Rule / boundary | On-boundary point | Just below / outside | Expected behavior |
|---|---:|---:|---|
| Volume threshold 1,000.00, regular | 1,000.00 | 999.99 / 1,000.01 | No discount at or below; 10% immediately above |
| Large-order threshold 5,000.00, regular | 5,000.00 | 4,999.99 / 5,000.01 | 10% through equality; 15% immediately above |
| Promo minimum M=200.00 | 200.00 | 199.99 / 200.01 | Exactly M qualifies when code and C∨D are true |
| Parcel capacity P=30 | 30, 60 | 29/31; 59/61 | 1/2 parcels at capacity; next item starts another |
| Free shipping F=2,500.00 | 2,500.00 | 2,499.99 / 2,500.01 | Equality still pays per parcel; strictly above is free |
| Line minimum quantity 1 | 1 | 0 / 2 | 1 accepted; 0 rejected; 2 remains valid |
| Line maximum quantity 100 | 100 | 99 / 101 | 100 accepted; 101 rejected |
| Price lower bound 0 | 0.00 | -0.01 / 0.01 | Zero and positive valid; negative rejected |
| Half-cent rounding | +1.005 / -1.005 | 1.004 | Half-cent rounds away from zero; 1.004 rounds to 1.00 |
| Rates / VAT rate | Defaults 10%, 15%, 5%, 20% | Not a threshold | Verify the rates via concrete band, promo, VAT examples; not a boundary partition |

Threshold equality has two adjacent outside points because a strict rule has distinct values on both sides of equality. For all integer quantity boundaries, the smallest neighboring integer is used.

## 4. Test cases and rationale

Each ID maps to a data row/comment in `QuoteTests.cs` or `Policy.cs`. Exception cases are isolated so a single rule explains a failure.

| ID | Case | Reason |
|---|---|---|
| T1 | Regular 999.99 | Below volume threshold |
| T2 | Regular 1000.00 | Equality on strict threshold |
| T3 | Regular 1000.01 | First cent above threshold |
| T4 | Regular 4999.99 | Just below large band boundary |
| T5 | Regular 5000.00 | Equality remains in 10% band |
| T6 | Regular 5000.01 | First cent in 15% band |
| T7 | VIP 999.99 | No VIP bonus without band |
| T8 | VIP 1000.00 | Equality still no band |
| T9 | VIP 1000.01 | 10% band plus 5-point bonus |
| T10 | VIP 5000.00 | Included lower band plus bonus |
| T11 | VIP 5000.01 | Large band plus bonus |
| T12 | Correct promo, subtotal 199.99, first Regular | Below variant M |
| T13 | Correct promo, subtotal 200.00, first Regular | M equality qualifies |
| T14 | Correct promo, subtotal 200.01, first Regular | Immediately above M |
| T15 | `welcome` | Case-insensitive code match |
| T16 | ` WELCOME ` | Outer spaces ignored |
| T17 | Wrong code | A=false |
| T18 | Empty code | No promo |
| T19 | Repeat Regular at M | C=false and D=false, promo denied |
| T20 | Repeat VIP at M | D=true, promo allowed |
| T21 | First Regular at M | C=true, promo allowed |
| T22 | Quantity sum 0 | Loop boundary: empty/zero parcel calculation |
| T23 | Quantity sum 1 | Smallest positive parcel quantity |
| T24 | P−1 = 29 | Just below first parcel boundary |
| T25 | P = 30 | Exact parcel capacity |
| T26 | P+1 = 31 | One item starts parcel two |
| T27 | 2P = 60 | Exact two-parcel boundary |
| T28 | 2P+1 = 61 | First item in parcel three |
| T29 | Net F−.01, two parcels | Still charged below F |
| T30 | Net F, two parcels | Equality still charged |
| T31 | Net F+.01, two parcels | First cent over F is free |
| T32 | Quantity 1 | Inclusive lower accepted quantity |
| T33 | Quantity 100 | Inclusive upper accepted quantity |
| T34 | Quantity 0 | Below valid range, isolated rejection |
| T35 | Quantity −1 | Negative quantity, isolated rejection |
| T36 | Quantity 101 | First above valid range, isolated rejection |
| T37 | Quantity 150 | Invalid class, isolated rejection |
| T38 | +1.005 | Positive midpoint rounding |
| T39 | −1.005 | Negative midpoint rounding |
| T40 | 1.004 | Below midpoint |
| T41 | Empty order | Zero line-loop iterations and zero result |
| T42 | Price 0.00 | Lowest valid price |
| T43 | Price −0.01 | Invalid price, isolated rejection |
| T44 | Two lines at 2×12.50 and 3×1.00 | Multiple line iterations and subtotal sum |
| T45 | Written Regular first-order example | Cross-rule integration and all seven amounts |
| T46 | Written VIP large-order example with P=30 | Large band, VIP, parcel variant, free shipping and VAT |
| T47 | Two lines of 20 items each | Sum across lines crosses P even though neither line does alone |
| T48 | Null lines collection | Explicit method guard; policy does not equate null with empty |
| T49 | Unsupported enum value | Explicit domain guard for an input outside documented tiers |

Exception cases (T34–T37 and T43) are not combined with promo or threshold cases: combining unrelated causes would make a rejection ambiguous. The tests intentionally exercise the line loop zero times (T41), once (T32/T42), and several times (T44–T46).

## 5. MC/DC decision table

`PromoApplies = A && B && (C || D)`: A=code matches, B=subtotal >= M, C=first order, D=VIP.

| Row | A | B | C | D | Decision |
|---:|:-:|:-:|:-:|:-:|:-:|
| 1 | 0 | 0 | 0 | 0 | 0 |
| 2 | 0 | 0 | 0 | 1 | 0 |
| 3 | 0 | 0 | 1 | 0 | 0 |
| 4 | 0 | 0 | 1 | 1 | 0 |
| 5 | 0 | 1 | 0 | 0 | 0 |
| 6 | 0 | 1 | 0 | 1 | 0 |
| 7 | 0 | 1 | 1 | 0 | 0 |
| 8 | 0 | 1 | 1 | 1 | 0 |
| 9 | 1 | 0 | 0 | 0 | 0 |
| 10 | 1 | 0 | 0 | 1 | 0 |
| 11 | 1 | 0 | 1 | 0 | 0 |
| 12 | 1 | 0 | 1 | 1 | 0 |
| 13 | 1 | 1 | 0 | 0 | 0 |
| 14 | 1 | 1 | 0 | 1 | 1 |
| 15 | 1 | 1 | 1 | 0 | 1 |
| 16 | 1 | 1 | 1 | 1 | 1 |

Chosen five rows in `PromoMcdcTests.cs`: 7/15 prove A; 11/15 prove B; 13/15 prove C; 13/14 prove D. Each pair holds the other relevant conditions fixed. Another minimal set uses rows 14, 10, 6, 13, 15 (base row 14; A pair 6, B pair 10, C pair 15, D pair 13); row 16 can be an alternate base with corresponding counterexamples. The test maps code/subtotal/tier/first-order inputs directly to these conditions.

## 6. Exploratory cases not generated by partitions

- A null collection may throw `ArgumentNullException`; the policy only describes an order with no lines, so null is an API-contract question, not assumed equivalent to empty.
- Extremely large prices/line counts may exceed decimal or collection limits; no numeric maximum is specified, so this needs an operational limit from product/engineering.
- Duplicate products across lines may be combined or retained; the policy defines subtotal as the sum of lines but does not say whether quote output preserves line identity.

T48 and T49 cover defensive method contracts that are not specified as ordinary product behavior. Extreme monetary limits and duplicate-line handling remain follow-up questions, not asserted defects.
