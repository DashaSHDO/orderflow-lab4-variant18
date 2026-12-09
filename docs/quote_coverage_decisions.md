# Coverage decisions — Lab 4, variant 18

## Measurements

All measurements use the same 87-test Domain suite and the same variant policy (M=200.00, P=30, F=2,500.00). The red measurement is the intentionally defective 1.3 engine; failed assertions still execute and count toward coverage.

| Checkpoint | Domain line coverage | Domain branch coverage | `Quoting` line coverage | `Quoting` branch coverage |
|---|---:|---:|---:|---:|
| Red, before six fixes | 69.2% (90/130) | 97.9% (47/48) | 100% | 97.22% (35/36) |
| Green, after fixes and MC/DC | 69.2% (90/130) | 100% (48/48) | 100% | 100% |

Source evidence: `evidence/lab4-variant18-red-coverage.txt` and `evidence/lab4-final-coverage.txt`; Cobertura files are in the local `TestResults` folder and are not committed. ReportGenerator summaries are under `evidence/coverage-before-fixes-87` and `evidence/coverage-final-87`.

## Gap and branch decisions

The only partial branch in the red checkpoint is the combined promo predicate at `Quoting.cs:62`: `CodeMatches && subtotal >= PromoMinimum && (isFirstOrder || tier == VIP)`. At M exactly, the defective strict `>` condition returns false early, so the later eligibility branch is not fully reached. T13 and the MC/DC rows made the missing path explicit; the code fix changes `>` to `>=`, after which all 48 Domain branches are exercised.

The previously unexecuted lines are now explicitly reached: null collection guard by T48, non-positive parcel guard by T22, VIP bonus arm by T9–T11, unsupported-tier guard by T49, and negative-price guard by T43. These are deliberate defensive checks. Null collection and unknown enum are outside the normal inputs described by policy; tests document the method-level guards rather than claim product flows generate them.

## Pricing and entities outside the quote engine

1. `Pricing.cs` has 93.3% line coverage in this suite. One Stryker mutation of the legacy `PricingRules.PromoCode` default survives: the legacy domain API receives `promoApplies` as a Boolean, so its pricing tests do not read or assert that string initializer. Quote code has a separate `QuoteRules.PromoCode` and is tested directly.
2. `Customer` has 75% line coverage. R9 tests `FullAddress`, but default values of `Name`, `Email`, `Address`, `City`, and `Country` are not the quote policy; the name and email fields remain outside scope. The R9 test sets address components explicitly.
3. `Product`, `Order`, and `Invoice` fields have no direct line execution in this domain-only suite. Their persistence/API behavior belongs to integration/smoke coverage; this quote-policy exercise does not instantiate their workflows.

A percentage describes executed statements/branches, not correctness. Full `Quoting` coverage helped locate the path missed by the strict-boundary defect; it did not alone prove the output values.
