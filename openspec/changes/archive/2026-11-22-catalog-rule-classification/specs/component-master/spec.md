# Spec Delta

## ADDED Requirements

### Requirement: Component kind classification

The system SHALL store a `Kind` on each `ProductComponent` with values Material, Piedra, Cadena, and Hilo. Existing components without kind SHALL default to Material during migration unless inferable from description heuristics documented in migration notes.

#### Scenario: List components includes kind

- **WHEN** an administrator lists or searches components
- **THEN** each component includes its Kind

#### Scenario: Canonical auto-created component uses kind

- **WHEN** classification accept auto-creates a stone master for Amatista
- **THEN** Kind is Piedra
- **WHEN** auto-creating Baño de oro
- **THEN** Kind is Material

### Requirement: Canonical description on auto-create

When classification accept auto-creates a component, the Description SHALL be the canonical display label from vocabulary (for example “Plata”, “Baño de oro”) and SHALL satisfy the existing 35-character and uniqueness rules.

#### Scenario: Auto-create respects length limit

- **WHEN** vocabulary canonical is at most 35 characters
- **THEN** auto-create succeeds
- **WHEN** canonical would exceed 35 characters
- **THEN** accept fails with validation error before creating master