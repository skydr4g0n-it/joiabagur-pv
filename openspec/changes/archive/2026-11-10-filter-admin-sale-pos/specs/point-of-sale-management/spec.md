# Spec Delta

## MODIFIED Requirements

### Requirement: Point of Sale Retrieval

The system SHALL provide appropriate point of sale information based on user roles, including manual sale price edit policy metadata and `AllowAdminSale` required by sales forms.

#### Scenario: Administrator views all points of sale

- **GIVEN** an authenticated administrator
- **WHEN** the administrator requests the list of points of sale
- **THEN** the system returns all points of sale (active and inactive)
- **AND** includes complete information (id, name, code, address, phone, email, isActive, allowManualPriceEdit, allowAdminSale)
- **AND** results are paginated

#### Scenario: Administrator views single point of sale

- **GIVEN** an authenticated administrator
- **WHEN** the administrator requests a specific point of sale by ID
- **THEN** the system returns complete point of sale information
- **AND** includes assigned operators and payment methods
- **AND** includes allowManualPriceEdit and allowAdminSale

#### Scenario: Operator views assigned points of sale

- **GIVEN** an authenticated operator
- **WHEN** the operator requests points of sale
- **THEN** the system returns only points of sale where the operator has an active assignment and the point of sale is active
- **AND** includes basic information (id, name, code, address, allowManualPriceEdit, allowAdminSale)
- **AND** includes a point of sale whose AllowAdminSale is false when the operator is assigned to it

#### Scenario: Operator views unassigned point of sale

- **GIVEN** an authenticated operator
- **WHEN** the operator requests a specific point of sale they are not assigned to
- **THEN** the system returns 403 Forbidden
- **AND** provides message "No tiene acceso a este punto de venta"

## ADDED Requirements

### Requirement: Administrator Sale Availability Configuration

The system SHALL let administrators set `AllowAdminSale` on a point of sale. The value SHALL default to true on create and for rows that already exist. It SHALL stay independent of `IsActive`.

#### Scenario: Create defaults the flag to true

- **GIVEN** an authenticated administrator
- **WHEN** the administrator creates a point of sale without sending AllowAdminSale
- **THEN** the stored AllowAdminSale is true

#### Scenario: Administrator turns the flag off

- **GIVEN** an active point of sale with AllowAdminSale true
- **WHEN** an administrator updates that point of sale with AllowAdminSale false
- **THEN** the system stores AllowAdminSale false
- **AND** IsActive stays true

#### Scenario: Deactivation does not change the flag

- **GIVEN** a point of sale with AllowAdminSale true
- **WHEN** an administrator deactivates that point of sale
- **THEN** IsActive is false
- **AND** AllowAdminSale stays true

#### Scenario: Operator cannot change the flag

- **GIVEN** an authenticated operator
- **WHEN** the operator attempts to create or update AllowAdminSale
- **THEN** the system returns 403 Forbidden
- **AND** the stored value is unchanged

### Requirement: Administrator Sale Availability List Column

The points-of-sale management table SHALL show `AllowAdminSale` for each row.

#### Scenario: Administrator reads the flag from the list

- **GIVEN** one point of sale with AllowAdminSale true and another with AllowAdminSale false
- **WHEN** an administrator opens the points-of-sale list
- **THEN** each row shows its own AllowAdminSale value
