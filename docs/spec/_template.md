# Spec template

Copy the block below to `features/<ID>-<slug>.md` or `capabilities/<ID>-<slug>.md`. Keep the eight header fields and the twelve sections, in this order.

```markdown
# F-05 — Instant trip request, broadcast to drivers

| Field | Value |
| --- | --- |
| ID | F-05 |
| Arabic name | طلب رحلة فورية وتعميمه على السائقين |
| Release | 1 |
| Surfaces | R, D |
| Modules | Trips, Dispatch |
| Plans | 16, 18, 24, 28 |
| Parity basis | Row 5 of the parity matrix in BUILD-PLAN |
| Status | Proposed |

## 1. Summary
## 2. Actors and preconditions
## 3. Main flow
## 4. Alternate and failure flows
## 5. Business rules
## 6. Data
## 7. Interfaces
## 8. Permissions
## 9. Settings
## 10. Acceptance criteria
## 11. Out of scope
## 12. Open questions
```

## Rules

- No section is empty. Where one does not apply, write `None.` and a reason of a few words.
- `Modules` holds only these names: Identity, Catalog, Trips, Dispatch, Tracking, Payments, Messaging, Support, Admin.
- `Release`, `Surfaces` and `Plans` of a feature equal the fixed table of PLAN-01. For a capability, `Release` and `Plans` do.
- A row that holds several capabilities numbers them in the summary (`F-26.1`, `F-26.2`) and tags each rule and each acceptance criterion with the number.
- A business rule is one testable statement: `**BR-3** [proposed] — …`. Leave out `[proposed]` when the rule comes from BUILD-PLAN.
- An acceptance criterion tests one behaviour with concrete values: `**F-05/AC-2** — Given …, when …, then …`. At least 4 per spec, and at least 3 per numbered sub-capability.
- Fare amounts in a criterion are test values in currency units. They are not the company's prices.
- Cite transitions, settings, permissions, notifications and questions by their identifier in backticks. Define a new one in its own file first.
- "Data" names the entities of BUILD-PLAN and the fields that a rule depends on. An entity that BUILD-PLAN does not list is marked "new entity" and belongs to `Q-34`.
- "Interfaces" names endpoints and hub events by [02-conventions.md](02-conventions.md). Schemas belong to the plan that builds the interface.
- 60 to 150 lines. Rules and criteria, not prose. No code, no JSON, no screen layouts.
