# Spec Delta

## MODIFIED Requirements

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
