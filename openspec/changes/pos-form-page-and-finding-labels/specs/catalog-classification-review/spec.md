# Spec Delta

## MODIFIED Requirements

### Requirement: Review fields are component tags

The review screen SHALL edit piece type plus Materiales, Piedras, Fornitura de colgante, Fornitura de pulsera/tobillera, and Aros. It SHALL show all of those fields for every piece type. Each of those fields SHALL be a tag picker limited to active components of that kind. The screen SHALL NOT show the product description.

#### Scenario: Description is not on the review card

- **GIVEN** a pending product whose description is «2007»
- **WHEN** an administrator opens that review
- **THEN** the card shows the SKU and the link to the product sheet
- **AND** the text «2007» is not shown

#### Scenario: Picker rejects free text

- **GIVEN** a review field for one component kind
- **WHEN** an administrator types a label that matches no active component of that kind
- **THEN** the screen does not add a tag

#### Scenario: Anillo still shows every finding field

- **GIVEN** a pending product whose piece type is anillo
- **WHEN** an administrator opens that review
- **THEN** Materiales, Piedras, Fornitura de colgante, Fornitura de pulsera/tobillera, and Aros are all shown
