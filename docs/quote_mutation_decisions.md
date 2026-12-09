# Mutation decisions — Lab 4, variant 18

## Baseline before quote tests

Stryker.NET 5.0.0 targeted `**/Quoting.cs` at commit `8672439`, before quote-specific tests. It created 115 mutants: 2 compile errors, 62 with no test coverage, 5 filtered by covered-block filtering, and 46 outside the selected mutation target. No mutants were executed against a quote test and the quote-engine score was 0.00%. Log: `evidence/stryker-baseline-no-quote-tests.txt`.

## Quote engine after tests

The final full-domain Stryker run uses 87 passing tests and mutates `Quoting.cs`, `Pricing.cs`, and `Entities.cs`. In `Quoting.cs`, 62 mutants were killed; one survived; none had no coverage; two failed compilation. Quote-engine mutation score: 98.41% (62 killed out of 63 score-counted mutants). Full-domain score: 86.92% (93 killed); it includes unrelated entity strings and the legacy pricing configuration.

| Mutant / line | Why it survived or did not run | Verdict |
|---|---|---|
| `Quoting.cs:67`: `totalQuantity <= 0` becomes `< 0` | On valid quote input, the total quantity is nonnegative. For zero, both the early return and integer parcel formula produce zero. Negative aggregate quantity cannot be built from valid lines because every line must have quantity at least 1. | Equivalent over the documented input domain; do not add a test to distinguish invalid private implementation states. |
| `Quoting.cs:34`: invert empty-lines check | The generated mutation is a compile error in the `Quote` return context, so Stryker cannot execute it. | Tool-generated compile error; no test verdict. |
| `Quoting.cs:34`: replace `Count()` with `Sum()` | The mutation does not compile for `IReadOnlyCollection<OrderLine>` in that expression. | Tool-generated compile error; no test verdict. |
| `Pricing.cs:10`: replace default promo string `WELCOME` with empty string | The tests pass `promoApplies` directly to legacy `Pricing`; they do not consume this initializer. Quote logic uses a separate `QuoteRules` type. | Missing test if the legacy default is a contract; outside this quote policy's behavior. |

The two compile errors are excluded from the score. “No coverage” means no test executed the mutated line; “survived” means tests executed it but observed no changed result. The remaining nine un-killed entries in Stryker’s table include block-filtered/ignored mutants; the JSON report distinguishes them from the one behaviorally equivalent quote mutant.

## Interpretation

The original score of zero said the quote engine had no tests that reached its behavior; it did not measure whether the engine was correct. The final quote score shows assertions detect nearly every executable behavioral mutation under this input design. The single equivalent mutant is expected. Full-domain score is lower because string defaults and entity properties are outside quote flows. Coverage and mutation score answer different questions: coverage shows what executed; mutation shows whether changed behavior was noticed.
