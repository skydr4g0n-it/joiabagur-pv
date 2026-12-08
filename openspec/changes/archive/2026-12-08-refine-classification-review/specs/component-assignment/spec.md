# Spec Delta

## REMOVED Requirements

### Requirement: Classification accept adds assignments only

**Reason**: Accept now deletes Material, Piedra, Cadena, and Hilo assignments that the reviewer cleared.
**Migration**: Use the requirement «Classification accept matches selected components».

## ADDED Requirements

### Requirement: Classification accept matches selected components

When an administrator accepts a catalog classification review, the system SHALL make assignments of kinds Material, Piedra, Cadena, and Hilo match the selected component ids. It SHALL insert missing rows, delete unselected rows of those kinds, and leave Otros unchanged.

#### Scenario: New assignment from classification

- **WHEN** accept resolves material Plata and Plata is not yet assigned to the product
- **THEN** a new assignment is created with quantity 1
- **AND** prices follow the same rules as manual add (master pre-fill when present, otherwise 0)

#### Scenario: No change to existing assignment

- **WHEN** Plata is already assigned with custom override prices and Plata remains selected
- **THEN** accept does not change quantity or prices of that assignment

#### Scenario: Cleared classification assignment is removed

- **GIVEN** Oro is assigned and is not in the accepted selection
- **AND** a component with kind Otros is assigned to the same product
- **WHEN** the administrator accepts
- **THEN** the Oro assignment is deleted
- **AND** the Otros assignment is unchanged
