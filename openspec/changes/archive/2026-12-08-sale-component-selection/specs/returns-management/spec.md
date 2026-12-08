# Spec Delta

## ADDED Requirements

### Requirement: Return restores the sold component
When a return includes a sale that stored a component, the system SHALL increase that component's inventory at the sale's point of sale by the returned quantity, in the same transaction as the product stock increase. One returned product unit SHALL restore one component unit. A sale with no stored component SHALL NOT change component stock. The restore SHALL run even when `AllowComponentSelection` is now false.

#### Scenario: Partial return restores the same number of chains
- **GIVEN** a sale of 3 colgantes that stored a Cadena
- **WHEN** a user returns 2 units of that sale through the classic return flow
- **THEN** the product stock increases by 2
- **AND** that Cadena's stock at the same point of sale increases by 2

#### Scenario: Two sales restore two different components
- **GIVEN** one returned sale that stored Hilo A for 1 unit
- **AND** another returned sale that stored Hilo B for 1 unit
- **WHEN** both are included in the same return
- **THEN** Hilo A increases by 1
- **AND** Hilo B increases by 1

#### Scenario: A sale without a component restores only the product
- **GIVEN** a sale that stored no component
- **WHEN** a user returns that sale
- **THEN** the product stock increases by the returned quantity
- **AND** no component inventory quantity changes

#### Scenario: Restore after the flag is turned off
- **GIVEN** a sale that stored a Cadena
- **AND** the point of sale now has `AllowComponentSelection` false
- **WHEN** a user returns that sale
- **THEN** that Cadena's stock increases by the returned quantity
