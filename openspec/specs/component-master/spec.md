# component-master Specification

## Purpose

Maintain the administrator-managed master list of components (materials, labor, fees) with 4-decimal cost and sale prices.

## Requirements

### Requirement: Component Master Table Management
The system SHALL provide CRUD operations for a component master table that defines materials, labor, and other elements assignable to products. Only administrators can access this functionality.

#### Scenario: Create component with full data
- **WHEN** an authenticated administrator creates a component with Description "Oro 18k", Kind Material, CostPrice 150.0000, SalePrice 200.0000
- **THEN** the component is created with IsActive = true and Kind Material
- **AND** audit timestamps (CreatedAt, UpdatedAt) are set

#### Scenario: Create component without prices
- **WHEN** an authenticated administrator creates a component with only Description "Diamante" and Kind Piedra
- **AND** CostPrice and SalePrice are not provided
- **THEN** the component is created with null CostPrice and null SalePrice
- **AND** prices can be added later via edit

#### Scenario: Description validation
- **WHEN** an administrator attempts to create or edit a component
- **AND** the description is empty or exceeds 35 characters
- **THEN** the system rejects the request with a validation error

#### Scenario: Description uniqueness
- **WHEN** an administrator attempts to create a component with a description that already exists on an active component (case-insensitive)
- **THEN** the system rejects the request with error "La descripción ya existe"
- **AND** no second row is created

#### Scenario: Create reactivates an inactive match
- **GIVEN** an inactive component with description "Plata"
- **WHEN** an administrator creates a component with description "plata", Kind Material, and prices 10 and 12
- **THEN** the system returns that same component id
- **AND** IsActive is true
- **AND** Kind is Material and the prices are 10 and 12
- **AND** no second row is created

#### Scenario: Edit still rejects another component's description
- **GIVEN** an active component "Oro" and another component "Plata"
- **WHEN** an administrator edits "Oro" so its description is "Plata"
- **THEN** the system rejects the request with error "La descripción ya existe"

#### Scenario: Price validation
- **WHEN** an administrator provides CostPrice or SalePrice < 0
- **THEN** the system rejects the request with a validation error

#### Scenario: Edit component
- **WHEN** an authenticated administrator updates a component's description, Kind, CostPrice, or SalePrice
- **THEN** the component is updated
- **AND** UpdatedAt timestamp is refreshed
- **AND** existing product assignments are NOT affected (override prices are independent)

#### Scenario: Deactivate component
- **WHEN** an authenticated administrator deactivates a component
- **THEN** IsActive is set to false
- **AND** the component no longer appears in autocomplete for new assignments
- **AND** existing product assignments are preserved

#### Scenario: Reactivate component
- **WHEN** an authenticated administrator reactivates a previously deactivated component
- **THEN** IsActive is set to true
- **AND** the component becomes available for new assignments

#### Scenario: Unauthorized access
- **WHEN** an operator or unauthenticated user attempts to access component management
- **THEN** the request is rejected with 401 Unauthorized or 403 Forbidden

### Requirement: Component Master Table API
The system SHALL provide REST API endpoints for component CRUD operations restricted to administrators.

#### Scenario: List components with filters
- **WHEN** an authenticated administrator requests GET /api/product-components
- **AND** optionally provides filters: isActive (boolean), search (string, min 2 chars)
- **THEN** the system returns a paginated list of components matching the filters
- **AND** each item includes its Kind
- **AND** includes pagination metadata (totalCount, totalPages, currentPage)
- **AND** maximum 50 items per page

#### Scenario: Create component via API
- **WHEN** an authenticated administrator POSTs to /api/product-components with valid data, including Kind
- **THEN** the component is created and returned with its generated Id

#### Scenario: Create reactivates via API
- **GIVEN** an inactive component whose description matches the request, case-insensitive
- **WHEN** an authenticated administrator POSTs that description
- **THEN** the response returns the existing id
- **AND** that component is active with the request Kind and prices

#### Scenario: Update component via API
- **WHEN** an authenticated administrator PUTs to /api/product-components/{id} with valid data
- **THEN** the component is updated and the updated data is returned

#### Scenario: Get component by ID
- **WHEN** an authenticated administrator requests GET /api/product-components/{id}
- **THEN** the system returns the component details

#### Scenario: Component not found
- **WHEN** an authenticated administrator requests a non-existent component
- **THEN** the system returns 404 Not Found

### Requirement: Component Master Table Frontend
The system SHALL provide a UI for managing the component master table, integrated as a subsection within the Products section, visible only to administrators.

#### Scenario: Display component list
- **GIVEN** an authenticated administrator
- **WHEN** the administrator navigates to the component management page
- **THEN** a paginated table of components is displayed
- **AND** columns include Description, Kind, CostPrice (EUR), SalePrice (EUR), Status (Active/Inactive)
- **AND** filter controls for active/inactive and search by description are available
- **AND** a stored kind Cadena is shown as «Fornitura de colgante»
- **AND** a stored kind Hilo is shown as «Fornitura de pulsera/tobillera»
- **AND** stored kinds Material, Piedra, Otros, and Aros are shown with those words

#### Scenario: Create component via dialog
- **GIVEN** an authenticated administrator
- **WHEN** the administrator clicks "Create Component"
- **THEN** a dialog opens with fields: Description (required, max 35 chars), Kind (required), CostPrice (optional, >= 0, 4 decimals), SalePrice (optional, >= 0, 4 decimals)
- **AND** Kind offers Material, Piedra, «Fornitura de colgante», «Fornitura de pulsera/tobillera», Otros, and Aros
- **AND** the option labels are not Cadena or Hilo
- **AND** validation errors are shown inline
- **AND** on success, the list is refreshed

#### Scenario: Edit component via dialog
- **GIVEN** an authenticated administrator
- **WHEN** the administrator clicks "Edit" on a component
- **THEN** a dialog opens pre-populated with current values, including Kind
- **AND** the administrator can modify description, Kind, and prices
- **AND** on save, the list is refreshed

#### Scenario: Saving a finding label keeps the stored kind
- **GIVEN** an authenticated administrator creating a component
- **WHEN** the administrator selects «Fornitura de colgante» and saves
- **THEN** the stored kind is Cadena
- **AND** the component description is the text the administrator entered

#### Scenario: Toggle component active status
- **GIVEN** an authenticated administrator
- **WHEN** the administrator toggles the active/inactive status of a component
- **THEN** the component's IsActive state is updated
- **AND** a confirmation message is shown

#### Scenario: Operator cannot see component management
- **GIVEN** an operator is authenticated
- **WHEN** the operator uses the Products navigation
- **THEN** the component management subsection is not visible
- **AND** direct URL access returns 403 or redirects

### Requirement: Component kind classification

The system SHALL store a `Kind` on each `ProductComponent` with values Material, Piedra, Cadena, Hilo, Otros, and Aros. Existing components without kind SHALL default to Material during migration unless inferable from description heuristics documented in migration notes. This change SHALL NOT update Kind of a component because its description is Perla.

#### Scenario: List components includes kind

- **WHEN** an administrator lists or searches components
- **THEN** each component includes its Kind

#### Scenario: Canonical auto-created component uses kind

- **WHEN** classification analysis auto-creates a stone master for Amatista
- **THEN** Kind is Piedra
- **WHEN** auto-creating Baño de oro
- **THEN** Kind is Material

### Requirement: Canonical description on auto-create

When classification analysis auto-creates a component, the Description SHALL be the canonical display label from vocabulary (for example “Plata”, “Baño de oro”) and SHALL satisfy the existing 35-character and uniqueness rules.

#### Scenario: Auto-create respects length limit

- **WHEN** vocabulary canonical is at most 35 characters
- **THEN** auto-create succeeds
- **WHEN** canonical would exceed 35 characters
- **THEN** analysis fails that product with a validation error before creating the master

### Requirement: Earring finding kind
The system SHALL accept `Aros` as a component kind, distinct from Material, Piedra, Cadena, Hilo, and Otros. An administrator SHALL create and update a component with that kind. The system SHALL NOT add a separate price-modifier field on any component.

#### Scenario: Create an aros component
- **GIVEN** an authenticated administrator
- **WHEN** the administrator creates an active component with kind Aros, cost price 4, and sale price 10
- **THEN** the stored kind is Aros
- **AND** the stored sale price is 10

#### Scenario: Operator cannot create an aros component
- **GIVEN** an authenticated operator
- **WHEN** the operator creates a component with kind Aros
- **THEN** the system returns 403 Forbidden
