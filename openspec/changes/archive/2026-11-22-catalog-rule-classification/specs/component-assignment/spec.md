# Spec Delta

## ADDED Requirements

### Requirement: Classification accept adds assignments only

When an administrator accepts a catalog classification review, the system SHALL insert new `ProductComponentAssignment` rows for each resolved component that is not already assigned. The system SHALL NOT delete or update existing assignments from that accept operation.

#### Scenario: New assignment from classification

- **WHEN** accept resolves material Plata and Plata is not yet assigned to the product
- **THEN** a new assignment is created with quantity 1
- **AND** prices follow the same rules as manual add (master pre-fill when present)

#### Scenario: No change to existing assignment

- **WHEN** Plata is already assigned with custom override prices
- **THEN** accept does not change quantity or prices of that assignment