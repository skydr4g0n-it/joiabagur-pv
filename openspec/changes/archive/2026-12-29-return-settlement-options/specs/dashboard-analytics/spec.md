# Spec Delta

## ADDED Requirements

### Requirement: Exchange and return-origin cards use economic amounts
Today, week, month, trend, and payment-mix totals SHALL count a classic exchange only by the charged difference. A gift-card exchange SHALL add only the cash charged that day. A return-origin gift card SHALL add 0.00 EUR. Later redemption of a return-origin card SHALL count the jewelry sale in full.

#### Scenario: Classic same-price exchange adds nothing today
- **GIVEN** a classic exchange today from 80.00 EUR to 80.00 EUR
- **WHEN** today's sales total is calculated
- **THEN** this exchange contributes 0.00 EUR

#### Scenario: Gift-card exchange on a later day adds only cash due
- **GIVEN** a 150.00 EUR product sold on an earlier day with 100.00 EUR gift-card coverage
- **AND** today that product is exchanged for a 180.00 EUR product with 30.00 EUR cash due
- **WHEN** today's sales total is calculated
- **THEN** this exchange contributes 30.00 EUR

#### Scenario: Return-origin card is not a sale today
- **GIVEN** a classic return today settled with a 75.00 EUR gift card
- **WHEN** today's sales total is calculated
- **THEN** the card contributes 0.00 EUR

## MODIFIED Requirements

### Requirement: Administrator Dashboard KPIs

The system SHALL provide an Administrator dashboard displaying today's sales count and total, monthly net revenue (gross sales minus returns for the same month, minus gift-card coverage dated in that month, using classic-exchange difference and gift-card-exchange cash due, and excluding return-origin gift cards) with year-over-year comparison, and monthly return count and total, sourced from a single pre-aggregated API endpoint.

#### Scenario: Display today's sales KPI

- **WHEN** authenticated administrator views the dashboard
- **THEN** system displays "Ventas hoy" card showing total sales count and total revenue across all POS for the current day
- **AND** today's revenue subtracts gift-card coverage dated today
- **AND** today's revenue counts classic-exchange difference and gift-card-exchange cash due
- **AND** data is fetched from GET /api/dashboard/stats (no posId parameter)

#### Scenario: Display monthly net revenue with year-over-year comparison

- **WHEN** authenticated administrator views the dashboard
- **THEN** system displays "Ingresos del mes" card showing NET revenue for the current month
- **AND** net revenue = gross sales revenue for the month MINUS total return value for returns registered in the same month MINUS gift-card coverage dated in that month
- **AND** classic exchange replacement sales contribute only the charged difference
- **AND** return-origin gift cards contribute 0.00 EUR
- **AND** displays percentage change vs. the same month of the previous year using that same formula
- **AND** if no data exists for the previous year, comparison is omitted

#### Scenario: Display monthly returns KPI

- **WHEN** authenticated administrator views the dashboard
- **THEN** system displays "Devoluciones del mes" card showing return count and total refunded amount for the current month

#### Scenario: Redemption day shows only the cash top-up

- **GIVEN** a 100.00 EUR gift card issued on an earlier day
- **AND** today a 150.00 EUR product is sold with 100.00 EUR coverage dated today
- **WHEN** the administrator views today's sales total
- **THEN** this checkout contributes 50.00 EUR to today's revenue
