# Licensing technical file

The technical part of the company's license application, as a design-stage draft. This README is internal and is not submitted.

## Source check

**Result: not checked against the source.** The official document could not be downloaded, so nobody compared the reading in PLAN-02, section 3, with it. The file follows that reading as it is.

| Field | Value |
| --- | --- |
| Document | The standard licensing regulation, decision 33 of 2021-08-28, a scanned PDF on the site of the authority |
| Address | The link to `sytpra.gov.sy` in the sources of [BUILD-PLAN](../reference/BUILD-PLAN.md) |
| Date of the attempts | 2026-12-22 |
| What happened | The name `sytpra.gov.sy` did not resolve: `curl: (6) Could not resolve host` twice, a DNS server failure from the resolver, and `EAI_AGAIN` from a second fetcher. Other names resolved at the same time |
| Size and SHA-256 | None. No byte of the file was received, and no copy is in the repository |

What follows from it:

- Every row below, and R-21 to R-24 in [10-compliance.md](../spec/10-compliance.md), rests on the planner's reading of a scan through an automatic reader.
- The planner marked items 4, 9 and 13 of Annex 1 as uncertain. They stay uncertain.
- No search for further technical requirements in the document was possible. There may be some that neither PLAN-02 nor R-01 to R-24 has.
- The check must be repeated before a submission: download the file to `docs/reference/licensing-regulation-2021.pdf`, read Articles 2 and 3, Annex 1 and the form, and fill the column "Result".

| Part of the regulation, as read | Result |
| --- | --- |
| Annex 1, item 1: technical description of the service, the database and the platform | not checked against the source |
| Annex 1, item 2: servers in Syria, at licensed providers or capable public bodies | not checked against the source |
| Annex 1, item 3: approval before an update of the approved app version | not checked against the source |
| Annex 1, item 4: privacy policy and terms in two languages, with acceptance (uncertain) | not checked against the source |
| Annex 1, item 5: location, phone and storage only | not checked against the source |
| Annex 1, item 6: accounts with a Syrian mobile number, verified by SMS | not checked against the source |
| Annex 1, item 7: unique trip identifier by SMS | not checked against the source |
| Annex 1, item 8: rider's phone number for the call about the pickup point | not checked against the source |
| Annex 1, item 9: link with electronic payment systems (uncertain) | not checked against the source |
| Annex 1, item 10: no personal data in exported technical logs | not checked against the source |
| Annex 1, item 11: sharing with third parties only for the service and with consent | not checked against the source |
| Annex 1, item 12: keyboard cache off on sensitive inputs | not checked against the source |
| Annex 1, item 13: automatic completion off on sensitive text fields (uncertain) | not checked against the source |
| Annex 1, item 14: passwords and PINs not exposed | not checked against the source |
| Annex 1, item 15: read-only access to the database | not checked against the source |
| Annex 1, item 16: periodic security tests by the named body | not checked against the source |
| Article 3, item 3: hardware and software components | not checked against the source |
| Article 3, item 3: arrangements for the law on online communication and cybercrime | not checked against the source |
| Article 3, item 3: tracking devices from licensed providers only | not checked against the source |
| Article 3, item 3: proposed local place of hosting | not checked against the source |
| Article 3, item 3: how the service is delivered through the app | not checked against the source |
| Article 3, item 3: database structure | not checked against the source |
| Article 3, item 3: environment that the app is built on | not checked against the source |
| Article 2 and the form: list of technical staff | not checked against the source |
