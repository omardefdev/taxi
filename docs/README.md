# Documentation map

This folder holds the plans, the specification and the decisions of the taxi system: a rider app, a driver app and an admin panel for a local taxi company.

## Folders and files

| Path | What it holds | Who changes it |
| --- | --- | --- |
| [reference/BUILD-PLAN.md](reference/BUILD-PLAN.md) | The approved build plan (Arabic) | Nobody. Read-only copy |
| [plans/ROADMAP.md](plans/ROADMAP.md) | The 74 plans in four waves (Arabic) | Nobody. Read-only copy |
| `plans/PLAN-NN-<slug>.md` | One plan: scope, deliverables, acceptance criteria, what is out of scope | The owner |
| `plans/execution/PLAN-NN-AGENT-PROMPT.md` | The prompt that executes the plan | The owner |
| [spec/](spec/00-overview.md) | The specification that every later plan implements and tests | The plan that owns the change |
| [DECISIONS.md](DECISIONS.md) | Decision register | Every plan that takes a decision |
| [dev/](dev/README.md) | The developer guide: tools, commands, module contract, architecture rules, CI, merge flow | Every plan that changes how the code is built |
| [licensing/](licensing/README.md) | The technical part of the license application: eleven Arabic files, a design-stage draft, and an internal README | PLAN-02, then PLAN-45 |
| `reference/licensing-regulation-2021.pdf` | The official licensing regulation. Not in the repository yet: PLAN-02 could not download it | Nobody. Read-only copy |
| [client/feature-list.ar.md](client/feature-list.ar.md) | Arabic feature list for the company's approval | PLAN-01, then the owner |

Outside this folder:

| Path | What it holds |
| --- | --- |
| `reports/planNN-progress.md` | Progress log of a plan, one line per step |
| `reports/planNN-final-report.md` | Final report of a plan |
| `tools/spec_check.py` | Mechanical checker of the specification and the licensing file |
| `tools/ci.py` | The pipeline, the same on a developer's computer and in CI |
| `api/openapi.v1.json` | The description of the interface of the apps. The Dart client is generated from it |
| `api/realtime.v1.json` | The description of the realtime channel: the hubs, the envelope and the events. The Dart types are generated from it |
| `db/` | The preparation of an empty database, and one script per module with everything that its migrations do |

## Specification

| File | Content |
| --- | --- |
| [00-overview.md](spec/00-overview.md) | Actors, surfaces, releases, scope boundaries, status legend |
| [01-glossary.md](spec/01-glossary.md) | Shared vocabulary in English and Arabic |
| [02-conventions.md](spec/02-conventions.md) | Interface conventions |
| [03-parity-matrix.md](spec/03-parity-matrix.md) | Every feature and capability with its release and plans |
| [04-roles-permissions.md](spec/04-roles-permissions.md) | Roles, record-level rules, permissions |
| [05-trip-lifecycle.md](spec/05-trip-lifecycle.md) | Trip states, transitions, cancellation, timeouts |
| [06-settings.md](spec/06-settings.md) | Every configurable value and its default |
| [07-notifications.md](spec/07-notifications.md) | Every notification with its texts |
| [08-screens.md](spec/08-screens.md) | Screen inventory |
| [09-non-functional.md](spec/09-non-functional.md) | Measurable non-functional requirements |
| [10-compliance.md](spec/10-compliance.md) | Compliance requirements and how they are met |
| [11-open-questions.md](spec/11-open-questions.md) | Open questions with proposed defaults |
| [_template.md](spec/_template.md) | Template of a feature or capability spec |
| `spec/features/` | 35 feature specs |
| `spec/capabilities/` | 16 capability specs |

## Identifiers

An identifier never changes its meaning and is never reused.

| Form | Meaning | Defined in |
| --- | --- | --- |
| `F-NN` | Parity feature | `spec/features/` |
| `C-NN` | Company-specific or cross-cutting capability | `spec/capabilities/` |
| `R-NN` | Compliance requirement | `spec/10-compliance.md` |
| `T-NN` | Trip state transition | `spec/05-trip-lifecycle.md` |
| `N-NN` | Non-functional requirement | `spec/09-non-functional.md` |
| `S-R-NN`, `S-D-NN`, `S-A-NN`, `S-P-NN`, `S-W-NN` | Screen of the rider app, driver app, admin panel, public pages, rider web | `spec/08-screens.md` |
| `Q-NN` | Open question | `spec/11-open-questions.md` |
| `D-NNN` | Decision | `DECISIONS.md` |
| `RL-N` | Record-level rule | `spec/04-roles-permissions.md` |
| `BR-N` | Business rule, numbered inside one spec | the spec file |
| `F-NN/AC-N`, `C-NN/AC-N` | Acceptance criterion | the spec file |
| `cfg.<area>.<name>` | Setting | `spec/06-settings.md` |
| `perm.<module>.<resource>.<action>` | Permission | `spec/04-roles-permissions.md` |
| `ntf.<event>` | Notification | `spec/07-notifications.md` |

## How to change the specification

1. Change the file that defines the item. Other files cite the item and do not repeat it.
2. Add a setting, permission or notification to its own file before you cite it.
3. Record a decision in [DECISIONS.md](DECISIONS.md) and close its question in [11-open-questions.md](spec/11-open-questions.md).
4. Run `python tools/spec_check.py` from the repository root. It must exit with 0. On a machine where Python 3 has another command name, use that name.
