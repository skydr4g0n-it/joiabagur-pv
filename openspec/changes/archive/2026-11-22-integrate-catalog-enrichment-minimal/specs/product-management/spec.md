# product-management (delta)

## ADDED Requirements

### Requirement: Admin catalog lists AI review hints

The administrator product catalog SHALL indicate when a product has no `ProductAiProfile`, a pending profile, or an approved profile, so admins can prioritize enrichment and review.

#### Scenario: Pending profile badge
- **GIVEN** a product has `ProductAiProfile` with `ReviewStatus` `Pending`
- **WHEN** an administrator views the catalog list
- **THEN** the product row shows a visible pending indicator
- **AND** operators without catalog admin scope do not see enrichment controls