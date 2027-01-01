# Settings

Every configurable value of the system. The server holds them, the panel changes them, and the apps read the ones they need from the server (C-12).

## Rules

- "Source" says where the default comes from: `BUILD-PLAN`, `owner` with the decision, or `proposed` when PLAN-01 chose it.
- "Changed by" is `Admin` for `perm.admin.setting.manage`, `Dispatch` for `perm.dispatch.parameter.manage`, `Catalog` for `perm.catalog.service_type.manage` and `Finance` for `perm.payments.commission.manage`.
- `[proposed]` Every change is validated against a minimum and a maximum, written to the audit log, and applied within one minute without a restart. This file holds the defaults only. The detailed plan that builds a setting chooses its limits and adds them here.
- `[proposed]` A change never alters a trip that is already open: the trip keeps the values it started with.
- Scope is `global` unless the row says otherwise.
- An amount is in units of `cfg.fare.currency`.

## Dispatch

| Key | Default | Unit | Scope | Changed by | Release | Source | Used by |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `cfg.dispatch.mode` | `Broadcast` | mode | per service type | Catalog | 1 | proposed, `Q-27` | F-05, F-15, C-02 |
| `cfg.dispatch.initial_radius_km` | 2 | km | global | Dispatch | 1 | BUILD-PLAN | F-05, C-02 |
| `cfg.dispatch.offer_timeout_s` | 15 | seconds | global | Dispatch | 1 | BUILD-PLAN | F-05, F-06, F-16, C-02 |
| `cfg.dispatch.broadcast_size` | 5 | drivers | global | Dispatch | 1 | BUILD-PLAN | F-05, C-02 |
| `cfg.dispatch.search_timeout_s` | 180 | seconds | global | Dispatch | 1 | BUILD-PLAN (3 minutes) | F-05, C-02 |
| `cfg.dispatch.radius_widenings` | 2 | times | global | Dispatch | 1 | BUILD-PLAN | C-02 |
| `cfg.dispatch.radius_factor` | 2 | multiplier | global | Dispatch | 1 | proposed, `Q-28` | C-02 |
| `cfg.dispatch.manual_search_timeout_s` | 600 | seconds | global | Dispatch | 1 | proposed | F-16, C-02 |
| `cfg.dispatch.favorite_max_eta_min` | 10 | minutes | global | Dispatch | 3 | proposed, `Q-55` | F-28 |

`[proposed]` `cfg.dispatch.mode` is a field of the service type, and staff change it in its form. Its default is what the form of a new type offers. The store of the settings has no row for it.

`[proposed]` The other seven settings of the dispatch are one group. A search reads them at its start and keeps them, so a change counts for the searches that begin after it. The time of an offer is never above the time of a search, and the store refuses a change that would break this. Whatever the values say, the radius never grows beyond 50 km.

## Location and tracking

| Key | Default | Unit | Scope | Changed by | Release | Source | Used by |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `cfg.tracking.interval_in_trip_s` | 5 | seconds | global | Admin | 1 | BUILD-PLAN | F-07 |
| `cfg.tracking.interval_idle_min_s` | 15 | seconds | global | Admin | 1 | BUILD-PLAN | F-06 |
| `cfg.tracking.interval_idle_max_s` | 30 | seconds | global | Admin | 1 | BUILD-PLAN | F-06 |
| `cfg.tracking.presence_ttl_s` | 60 | seconds | global | Admin | 1 | BUILD-PLAN | F-06, C-02 |
| `cfg.tracking.max_accuracy_m` | 50 | metres | global | Admin | 1 | BUILD-PLAN | F-07, C-11 |
| `cfg.tracking.max_speed_kmh` | 160 | km/h | global | Admin | 1 | proposed, `Q-59` | F-07, C-11 |
| `cfg.tracking.write_batch_s` | 1 | seconds | global | Admin | 1 | BUILD-PLAN | F-07 |
| `cfg.tracking.batch_max_points` | 100 | points | global | Admin | 1 | proposed, `Q-59` | F-07 |
| `cfg.tracking.queue_max_h` | 24 | hours | global | Admin | 1 | proposed (PLAN-09) | F-07 |
| `cfg.tracking.admin_broadcast_s` | 5 | seconds | global | Admin | 1 | BUILD-PLAN | F-14 |
| `cfg.tracking.signal_lost_s` | 30 | seconds | global | Admin | 1 | proposed, `Q-59` | F-07 |

## Sign-in and sessions

| Key | Default | Unit | Scope | Changed by | Release | Source | Used by |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `cfg.auth.phone_prefix` | `+9639` | prefix | global | Admin | 1 | BUILD-PLAN (Syrian mobile numbers) | F-01, C-11 |
| `cfg.auth.otp_length` | 6 | digits | global | Admin | 1 | BUILD-PLAN | F-01, C-11 |
| `cfg.auth.otp_ttl_s` | 120 | seconds | global | Admin | 1 | BUILD-PLAN (2 minutes) | F-01, C-11 |
| `cfg.auth.otp_max_attempts` | 5 | attempts | per code | Admin | 1 | BUILD-PLAN | F-01, C-11 |
| `cfg.auth.otp_max_sends` | 3 | messages | per number | Admin | 1 | BUILD-PLAN | F-01, C-11 |
| `cfg.auth.otp_send_window_min` | 10 | minutes | per number | Admin | 1 | BUILD-PLAN | F-01, C-11 |
| `cfg.auth.access_token_min` | 15 | minutes | global | Admin | 1 | BUILD-PLAN | F-01, C-11 |
| `cfg.auth.refresh_token_days` | 30 | days | global | Admin | 1 | owner, D-074 | F-01, C-11 |
| `cfg.auth.staff_lockout_attempts` | 5 | attempts | per account | Admin | 1 | proposed, `Q-39` | F-17, C-11 |
| `cfg.auth.staff_lockout_min` | 15 | minutes | per account | Admin | 1 | proposed, `Q-39` | F-17, C-11 |
| `cfg.auth.staff_idle_min` | 30 | minutes | global | Admin | 1 | proposed, `Q-39` | F-17, C-11 |

## Trip

| Key | Default | Unit | Scope | Changed by | Release | Source | Used by |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `cfg.trip.code_length` | 4 | digits | global | Admin | 1 | proposed, `Q-32` | C-05 |
| `cfg.trip.code_max_attempts` | 5 | attempts | per code | Admin | 1 | proposed, `Q-32` | C-05 |
| `cfg.trip.arrival_radius_m` | 150 | metres | global | Admin | 1 | proposed, `Q-59` | F-08 |
| `cfg.trip.no_show_wait_min` | 10 | minutes | global | Admin | 1 | proposed, `Q-04` | F-08 |
| `cfg.trip.max_active_per_rider` | 1 | trips | per rider | Admin | 1 | proposed | F-05 |
| `cfg.trip.cancel_fee` | 0 | amount | global | Admin | 1 | proposed, `Q-02` | F-05, F-08 |
| `cfg.trip.rating_window_h` | 72 | hours | global | Admin | 1 | proposed | F-11, F-28 |
| `cfg.trip.attention_payment_min` | 15 | minutes | global | Admin | 1 | proposed | F-09 |
| `cfg.trip.attention_no_signal_min` | 5 | minutes | global | Admin | 1 | proposed | F-07 |
| `cfg.trip.max_stops` | 3 | stops | per trip | Admin | 3 | proposed, `Q-53` | F-26 |
| `cfg.trip.free_wait_min` | 5 | minutes | per stop | Admin | 3 | proposed, `Q-54` | F-26 |
| `cfg.trip.max_preferences` | 3 | options | per trip | Admin | 3 | proposed, `Q-11` | F-27 |
| `cfg.trip.max_favorite_drivers` | 10 | drivers | per rider | Admin | 3 | proposed, `Q-55` | F-28 |

## Fare

| Key | Default | Unit | Scope | Changed by | Release | Source | Used by |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `cfg.fare.currency` | `SYP` | ISO 4217 | global | Admin | 1 | proposed, `Q-05` | F-04, C-08 |
| `cfg.fare.rounding_unit` | 1 | amount that a new fare rule offers | global | Admin | 1 | proposed, `Q-05` | F-04, C-08 |
| `cfg.fare.estimate_ttl_min` | 10 | minutes | global | Admin | 1 | proposed | F-04, F-05 |
| `cfg.fare.match_confidence_min_pct` | 50 | percent | global | Admin | 1 | proposed, `Q-59` | C-15 |
| `cfg.fare.difference_alert_pct` | 30 | percent | global | Admin | 1 | proposed, `Q-42` | C-15 |
| `cfg.fare.return_discount_pct` | 0 | percent | per service type | Admin | 3 | proposed, `Q-52` | F-26 |

## Cash

| Key | Default | Unit | Scope | Changed by | Release | Source | Used by |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `cfg.cash.day_start` | 00:00 | Damascus time | global | Admin | 1 | proposed, `Q-31` | C-04 |
| `cfg.cash.handover_overdue_h` | 24 | hours after the end of the day | global | Admin | 1 | proposed, `Q-31` | C-04 |

## Drivers

| Key | Default | Unit | Scope | Changed by | Release | Source | Used by |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `cfg.driver.permit_alert_days` | 30 | days before expiry | global | Admin | 1 | proposed, `Q-62` | C-03 |
| `cfg.driver.permit_alert_repeat_days` | 7 | days | global | Admin | 1 | proposed, `Q-62` | C-03 |
| `cfg.driver.distance_filter_min_km` | 2 | km | global | Dispatch | 3 | proposed, `Q-61` | F-32 |
| `cfg.driver.distance_filter_max_km` | 10 | km | global | Dispatch | 3 | proposed, `Q-61` | F-32 |

## Maps and addresses

| Key | Default | Unit | Scope | Changed by | Release | Source | Used by |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `cfg.maps.search_min_chars` | 2 | characters | global | Admin | 1 | proposed | F-03 |
| `cfg.maps.search_results` | 10 | results | global | Admin | 1 | proposed | F-03 |
| `cfg.maps.saved_addresses_max` | 20 | addresses | per rider | Admin | 1 | proposed | F-03 |
| `cfg.maps.service_area_required` | on | flag | global | Admin | 1 | proposed, `Q-29` | F-05, F-15 |

## Messaging

| Key | Default | Unit | Scope | Changed by | Release | Source | Used by |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `cfg.messaging.sms_events` | `ntf.otp_code,ntf.account_deletion_code,ntf.trip_code_rider` | list | global | Admin | 1 | BUILD-PLAN | F-12, C-05, C-16 |
| `cfg.messaging.sms_primary` | test provider | provider | global | Admin | 1 | proposed, `Q-22` | C-16 |
| `cfg.messaging.sms_fallback` | none | provider | global | Admin | 1 | proposed, `Q-22` | C-16 |
| `cfg.messaging.sms_delivery_timeout_s` | 60 | seconds | global | Admin | 1 | proposed | C-16 |
| `cfg.messaging.sms_failure_alert_pct` | 10 | percent of one hour | global | Admin | 1 | proposed | C-16 |
| `cfg.messaging.push_delay_s` | 5 | seconds | global | Admin | 1 | proposed | F-12 |
| `cfg.messaging.inbox_days` | 90 | days | global | Admin | 1 | proposed | F-12, F-33 |

## Apps

| Key | Default | Unit | Scope | Changed by | Release | Source | Used by |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `cfg.app.min_version_rider` | 1.0.0 | version | per platform | Admin | 1 | proposed | C-12 |
| `cfg.app.min_version_driver` | 1.0.0 | version | per platform | Admin | 1 | proposed | C-12 |
| `cfg.app.latest_version_rider` | 1.0.0 | version | per platform | Admin | 1 | proposed | C-12 |
| `cfg.app.latest_version_driver` | 1.0.0 | version | per platform | Admin | 1 | proposed | C-12 |
| `cfg.app.download_url_rider` | empty, so no address is sent | address | per platform | Admin | 1 | proposed | C-12 |
| `cfg.app.download_url_driver` | empty, so no address is sent | address | per platform | Admin | 1 | proposed | C-12 |
| `cfg.app.config_refresh_min` | 60 | minutes | global | Admin | 1 | proposed | C-12 |
| `cfg.app.poll_interval_s` | 5 | seconds | global | Admin | 1 | proposed | F-05, F-06, F-07, F-35 |
| `cfg.app.support_phone` | empty, so the button is hidden | phone | global | Admin | 1 | proposed, `Q-43` | F-08, F-31, F-32, C-12 |

## Support and panel

| Key | Default | Unit | Scope | Changed by | Release | Source | Used by |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `cfg.support.complaint_reply_h` | 24 | hours | global | Admin | 1 | proposed, `Q-41` | F-13 |
| `cfg.support.complaint_text_max` | 2000 | characters | global | Admin | 1 | proposed | F-13 |
| `cfg.admin.page_size` | 25 | rows | global | Admin | 1 | proposed | F-16 |
| `cfg.admin.export_max_rows` | 50000 | rows | global | Admin | 1 | proposed | F-34, C-13 |

## Security

| Key | Default | Unit | Scope | Changed by | Release | Source | Used by |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `cfg.security.api_rate_per_min` | 120 | requests | per user | Admin | 1 | proposed, `Q-63` | C-11 |
| `cfg.security.trip_requests_per_h` | 10 | requests | per rider | Admin | 1 | proposed, `Q-63` | F-05, C-11 |
| `cfg.security.tracking_lookup_per_h` | 20 | lookups | per address | Admin | 1 | proposed, `Q-63` | C-07 |
| `cfg.security.idempotency_ttl_h` | 24 | hours | global | Admin | 1 | proposed, `Q-35` | F-05 |
| `cfg.security.mock_location_block` | on | flag | global | Admin | 1 | BUILD-PLAN | C-11 |

## Retention

| Key | Default | Unit | Scope | Changed by | Release | Source | Used by |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `cfg.retention.ping_compaction_days` | 30 | days | global | Admin | 1 | BUILD-PLAN | C-10 |
| `cfg.retention.track_days` | 365, which is also the minimum | days | global | Admin | 1 | BUILD-PLAN (at least one year) | C-10 |
| `cfg.retention.log_days` | 90 | days | global | Admin | 1 | proposed, `Q-38` | C-10 |
| `cfg.retention.chat_days` | 365 | days | global | Admin | 3 | proposed, `Q-56` | F-30 |

## Payments (release 2)

| Key | Default | Unit | Scope | Changed by | Release | Source | Used by |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `cfg.payments.gateway_timeout_s` | 120 | seconds | per gateway | Admin | 2 | proposed | F-18, F-24 |
| `cfg.payments.gateway_failure_alert_pct` | 20 | percent of one hour | global | Admin | 2 | proposed | F-24 |
| `cfg.payments.topup_min` | 1 | amount | global | Finance | 2 | proposed, `Q-46` | F-18 |
| `cfg.payments.topup_max` | 0, which means no limit | amount | global | Finance | 2 | proposed, `Q-46` | F-18 |
| `cfg.payments.saved_cards_max` | 5 | cards | per rider | Admin | 2 | proposed | F-18 |
| `cfg.payments.tip_window_h` | 72 | hours | global | Finance | 2 | proposed, `Q-47` | F-19 |
| `cfg.payments.tip_max_pct` | 100 | percent of the fare | global | Finance | 2 | proposed, `Q-47` | F-19 |
| `cfg.payments.tip_driver_share_pct` | 100 | percent | global | Finance | 2 | proposed, `Q-47` | F-19 |
| `cfg.payments.coupons_per_trip` | 1 | coupons | per trip | Finance | 2 | proposed, `Q-48` | F-20 |
| `cfg.payments.gift_batch_max` | 1000 | cards | per batch | Finance | 2 | proposed | F-21 |
| `cfg.payments.gift_code_length` | 16 | characters | global | Admin | 2 | proposed | F-21 |
| `cfg.payments.gift_validity_days` | 365 | days | default of a new card | Finance | 2 | proposed, `Q-49` | F-21 |
| `cfg.payments.gift_attempts_per_h` | 5 | attempts | per rider | Admin | 2 | proposed, `Q-63` | F-21 |
| `cfg.payments.commission_pct` | 100, so the whole fare belongs to the company | percent of the fare | per service type | Finance | 2 | proposed, `Q-07` | F-22, F-23 |
| `cfg.payments.settlement_period` | month | period | global | Finance | 2 | proposed, `Q-07` | F-22, F-23 |

## Release 3

| Key | Default | Unit | Scope | Changed by | Release | Source | Used by |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `cfg.booking.min_lead_min` | 30 | minutes | global | Admin | 3 | proposed, `Q-50` | F-25 |
| `cfg.booking.max_days_ahead` | 7 | days | global | Admin | 3 | proposed, `Q-50` | F-25 |
| `cfg.booking.activation_lead_min` | 15 | minutes | global | Dispatch | 3 | proposed, `Q-50` | F-25 |
| `cfg.booking.max_open` | 3 | bookings | per rider | Admin | 3 | proposed, `Q-50` | F-25 |
| `cfg.share.link_ttl_min` | 30 | minutes after the end | global | Admin | 3 | proposed, `Q-13` | F-29 |
| `cfg.chat.message_max` | 500 | characters | global | Admin | 3 | proposed | F-30 |
| `cfg.chat.rate_per_min` | 20 | messages | per sender | Admin | 3 | proposed | F-30 |
| `cfg.sos.hold_s` | 3 | seconds | global | Admin | 3 | proposed, `Q-57` | F-31 |
| `cfg.sos.repeat_alert_s` | 30 | seconds | global | Admin | 3 | proposed, `Q-57` | F-31 |
| `cfg.announcement.max_active` | 3 | announcements | per audience | Admin | 3 | proposed, `Q-60` | F-33 |
| `cfg.web.session_h` | 12 | hours | global | Admin | 3 | proposed, `Q-58` | F-35 |

## Feature flags

A flag hides a feature in the apps and refuses its requests. `[proposed]` Every flag of a later release is off until the gate of that release passes.

| Key | Default | Unit | Scope | Changed by | Release | Source | Used by |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `cfg.feature.push` | on | flag | global | Admin | 1 | proposed, `Q-20` | F-12, C-12 |
| `cfg.feature.electronic_payment` | off | flag | global | Admin | 2 | proposed | F-18 |
| `cfg.feature.tipping` | off | flag | global | Admin | 2 | proposed | F-19 |
| `cfg.feature.coupons` | off | flag | global | Admin | 2 | proposed | F-20 |
| `cfg.feature.gift_cards` | off | flag | global | Admin | 2 | proposed | F-21 |
| `cfg.feature.driver_earnings` | off | flag | global | Admin | 2 | proposed | F-22 |
| `cfg.feature.scheduled_booking` | off | flag | global | Admin | 3 | proposed | F-25 |
| `cfg.feature.round_trip` | off | flag | global | Admin | 3 | proposed | F-26 |
| `cfg.feature.multi_stop` | off | flag | global | Admin | 3 | proposed | F-26 |
| `cfg.feature.paid_waiting` | off | flag | global | Admin | 3 | proposed | F-26 |
| `cfg.feature.ride_preferences` | off | flag | global | Admin | 3 | proposed | F-27 |
| `cfg.feature.favorite_driver` | off | flag | global | Admin | 3 | proposed | F-28 |
| `cfg.feature.rider_rating` | off | flag | global | Admin | 3 | proposed | F-28 |
| `cfg.feature.trip_sharing` | off | flag | global | Admin | 3 | proposed | F-29 |
| `cfg.feature.chat` | off | flag | global | Admin | 3 | proposed | F-30 |
| `cfg.feature.sos` | off | flag | global | Admin | 3 | proposed | F-31 |
| `cfg.feature.distance_filter` | off | flag | global | Admin | 3 | proposed, `Q-61` | F-32 |
| `cfg.feature.announcements` | off | flag | global | Admin | 3 | proposed | F-33 |
| `cfg.feature.rider_web` | off | flag | global | Admin | 3 | proposed | F-35 |

## Limits

`[proposed]` The allowed values of the settings that are built. A plan that builds another setting adds its row here. A setting with the scope "per platform" has one value for each of `android`, `ios` and `web`. A flag is `on` or `off`.

| Allowed values | Setting |
| --- | --- |
| 5 to 1440 | `cfg.app.config_refresh_min` |
| 2 to 10 | `cfg.app.poll_interval_s` |
| Three numbers with dots. Not above the newest released version | `cfg.app.min_version_rider`, `cfg.app.min_version_driver` |
| Three numbers with dots. Not below the minimum version | `cfg.app.latest_version_rider`, `cfg.app.latest_version_driver` |
| Empty, or an address that begins with `https://` | `cfg.app.download_url_rider`, `cfg.app.download_url_driver` |
| Empty, or a number in the form E.164 | `cfg.app.support_phone` |
| The code of the country, `+963`, and one to three digits more | `cfg.auth.phone_prefix` |
| 6 to 8 | `cfg.auth.otp_length` |
| 60 to 600 | `cfg.auth.otp_ttl_s` |
| 3 to 10 | `cfg.auth.otp_max_attempts` |
| 1 to 10 | `cfg.auth.otp_max_sends` |
| 5 to 1440 | `cfg.auth.otp_send_window_min` |
| 5 to 60 | `cfg.auth.access_token_min` |
| 1 to 90 | `cfg.auth.refresh_token_days` |
| 3 to 10 | `cfg.auth.staff_lockout_attempts` |
| 5 to 1440 | `cfg.auth.staff_lockout_min` |
| 5 to 120 | `cfg.auth.staff_idle_min` |
| 1 to 20 | `cfg.dispatch.initial_radius_km` |
| 5 to 60 | `cfg.dispatch.offer_timeout_s` |
| 1 to 20 | `cfg.dispatch.broadcast_size` |
| 30 to 900, and not below `cfg.dispatch.offer_timeout_s` | `cfg.dispatch.search_timeout_s` |
| 0 to 5 | `cfg.dispatch.radius_widenings` |
| 1 to 4 | `cfg.dispatch.radius_factor` |
| 60 to 3600 | `cfg.dispatch.manual_search_timeout_s` |
| 2 to 15 | `cfg.tracking.interval_in_trip_s` |
| 5 to 60 | `cfg.tracking.interval_idle_min_s` |
| 10 to 120, and not below `cfg.tracking.interval_idle_min_s` | `cfg.tracking.interval_idle_max_s` |
| 10 to 500 | `cfg.tracking.batch_max_points` |
| 1 to 72 | `cfg.tracking.queue_max_h` |
| 30 to 300, and not below `cfg.tracking.interval_idle_max_s` | `cfg.tracking.presence_ttl_s` |
| 10 to 500 | `cfg.tracking.max_accuracy_m` |
| 60 to 300 | `cfg.tracking.max_speed_kmh` |
| 1 to 5 | `cfg.tracking.write_batch_s` |
| 10 to 300 | `cfg.tracking.signal_lost_s` |
| Three capital letters, the code of ISO 4217 | `cfg.fare.currency` |
| 1 to 10000 | `cfg.fare.rounding_unit` |
| 1 to 60 | `cfg.fare.estimate_ttl_min` |
| 0 to 100 | `cfg.fare.match_confidence_min_pct` |
| 5 to 200 | `cfg.fare.difference_alert_pct` |
| 7 to 90 | `cfg.retention.ping_compaction_days` |
| 1 to 5 | `cfg.maps.search_min_chars` |
| 3 to 20 | `cfg.maps.search_results` |
| 1 to 50 | `cfg.maps.saved_addresses_max` |
| on or off | `cfg.maps.service_area_required` |
| 10 to 100 | `cfg.admin.page_size` |
| 1 to 5 | `cfg.trip.max_active_per_rider` |
| 30 to 1000 | `cfg.trip.arrival_radius_m` |
| 1 to 60 | `cfg.trip.no_show_wait_min` |
| 1 to 120 | `cfg.trip.attention_payment_min` |
| 1 to 60 | `cfg.trip.attention_no_signal_min` |
| 4 to 6 | `cfg.trip.code_length` |
| 3 to 10 | `cfg.trip.code_max_attempts` |
| 1 to 720 | `cfg.trip.rating_window_h` |
| 1 to 100 | `cfg.security.trip_requests_per_h` |
| 1 to 72 | `cfg.security.idempotency_ttl_h` |
| on or off | `cfg.security.mock_location_block` |
| 2 to 60 | `cfg.messaging.push_delay_s` |
| 7 to 365 | `cfg.messaging.inbox_days` |
| The keys of kinds in `07-notifications.md`, with a comma between two of them and each one once: always the verification code of a sign-in and the one of a deletion, and beside them the trip code and the kinds of the list that have a push. A list that was stored before a kind had to be in it gets that kind when it is read | `cfg.messaging.sms_events` |

`[proposed]` `cfg.tracking.signal_lost_s` goes to the rider app alone, since PLAN-25. The server reads it nowhere: what staff hear of a silent driver follows `cfg.trip.attention_no_signal_min`.

`[proposed]` Of the retention only `cfg.retention.ping_compaction_days` is built. `cfg.retention.track_days` and `cfg.retention.log_days` wait for PLAN-40, with the jobs that read them.
