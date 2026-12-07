# Spec Delta

## ADDED Requirements

### Requirement: Catalog classification admin navigation

The frontend SHALL expose catalog classification under the Productos module with user-facing Spanish labels “Clasificación de catálogo” and “Revisión de clasificación”. The frontend SHALL NOT use “IA”, “enrichment”, or “perfil IA” in labels for this feature.

#### Scenario: Review route under products

- **WHEN** an administrator opens the Productos section
- **THEN** a menu entry leads to the classification review queue
- **AND** the route is not nested only under Configuración

#### Scenario: Catalog batch action label

- **WHEN** an administrator enables selection mode on the product catalog
- **THEN** the batch action reads as analizar clasificación (or equivalent approved copy)

### Requirement: Classification vocabulary from API

The review and product classification UI SHALL load closed vocabulary options from the backend API rather than a static frontend-only mirror for piece types, materials, and stones used in validation.

#### Scenario: Review dropdown matches server vocabulary

- **WHEN** the review form loads
- **THEN** material options match the vocabulary API response
- **AND** submitting an option not in that list is prevented client-side and rejected server-side

### Requirement: Simplified review fields

The classification review UI SHALL edit piece type, materials, stones, and conditional chain/thread fields. The UI SHALL NOT present size, color, style, or occasion fields for this feature.

#### Scenario: No size field in review

- **WHEN** an administrator opens the classification review screen
- **THEN** no size or talla field is shown for classification