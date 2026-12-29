# Spec Delta

## ADDED Requirements

### Requirement: Classic exchange replacement sales are not ordinary sales
A classic exchange SHALL create replacement sales so stock and component movements stay tied to a sale. Those replacement sales SHALL NOT add their full price to ordinary sale totals. Only the charged difference SHALL count as new revenue. History MAY list the replacement sale and SHALL identify it as an exchange replacement.

#### Scenario: Same-price replacement does not add a day sale total
- **GIVEN** a classic exchange of 80.00 EUR for 80.00 EUR
- **WHEN** ordinary sales totals for that day are calculated
- **THEN** the replacement contributes 0.00 EUR

#### Scenario: Dearer replacement adds only the difference
- **GIVEN** a classic exchange of 80.00 EUR for 120.00 EUR
- **WHEN** ordinary sales totals for that day are calculated
- **THEN** the exchange contributes 40.00 EUR
