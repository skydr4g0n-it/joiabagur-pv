# QA manual — catalog-rule-classification

Playwright smoke deferred; use this checklist for release sign-off.

## Admin batch analyze + accept (smoke)

1. Login as Administrator.
2. Open `/products/catalog`, enable selection, choose 1–3 products, **Analizar clasificación**.
3. Confirm toast with analyzed count > 0.
4. Open `/products/classification-review`, select a pending item.
5. Choose piece type, confirm materials/stones, **Aceptar y publicar**.
6. Open product edit: `JewelryPieceTypeDisplayName` / piece type visible after refresh; component assignments merged.

## Pass criteria

- No HTTP call to `/api/ai/catalog/enrich-batch` during analyze (network tab).
- `AiGateway:Enabled` remains false in production settings.