# Tasks

## 1. Schema and vocabulary

- [x] 1.1 Add `ProductComponentKind.Otros = 5` without renumbering existing values. Replace `ChainTerm` and `ThreadTerm` with JSON id arrays, and store component ids in `MaterialsJson` and `StonesJson`. Migration: point products whose piece type is collar at colgante; keep broche, diadema, and cinturon rows; drop `perla` from material terms; map `collar` and `gargantilla` to colgante. Do not change Kind on any existing component. Update `Documentos/modelo-de-datos.md` for Kind and the piece-type list. Verify with `dotnet ef` migration build and a schema test that collar products read as colgante and Otros is a stored value.

## 2. Component master

- [x] 2.1 Change create so an active case-insensitive description match throws «La descripción ya existe», and an inactive match reactivates that row, applies the request Kind and prices, and returns the same id. Edit still rejects a description owned by another id. Verify `ProductComponentServiceTests` methods `CreateAsync_InactiveDescription_ReactivatesSameId` and `CreateAsync_ActiveDescription_Throws`.
- [x] 2.2 Show Kind on the component list and as a required select (Material, Piedra, Cadena, Hilo, Otros) on create and edit. Search used by review accepts a kind and returns active components only; assignment search without kind stays unchanged. Verify the component page test `should show kind when the master list loads` and `should reactivate when the description matches an inactive component`.

## 3. Analyze

- [x] 3.1 During analyze, reuse or create the component for each proposed term in the draft transaction (inactive same kind is reactivated; a different kind fails that product only). Draft JSON stores ids. `perla` proposes a stone and not a material. Collar text proposes colgante. Raise `AnalyzeClassificationBatchRequest.MaxBatchSize` to 5000 and leave the AI enrich cap at 50. Verify unit tests `Analyze_MissingStone_CreatesComponent`, `Analyze_InactiveSameKind_Reactivates`, `Analyze_DifferentKind_FailsProduct`, `Analyze_CollarText_ProposesColgante`, `Analyze_Perla_StoneOnly`, and `AnalyzeBatch_5001Ids_Returns400`.

## 4. Review and accept

- [x] 4.1 Return review tags as `{ id, description, origin }` with origin `assigned` or `suggested` (assigned wins when both). Rewrite a legacy label draft to ids on read. Accept takes `materialIds`, `stoneIds`, `chainIds`, and `threadIds`, rejects unknown, inactive, or wrong-kind ids, and still rejects Cadena on anillo while allowing it on colgante. Verify `Accept_UnknownId_Returns400` and `GetQueue_LegacyLabels_RewritesIds`.
- [x] 4.2 On accept, for Material, Piedra, Cadena, and Hilo, insert missing assignments (quantity 1, master price or 0) and delete unselected ones. Do not change quantity or prices of rows that stay. Do not touch Otros. Verify `Accept_ClearedMaterial_DeletesAssignmentAndKeepsOtros` and `Accept_KeptAssignment_PreservesOverrides`.

## 5. Review and catalog UI

- [x] 5.1 On `/products/classification-review`, remove the description block, limit the piece-type select to the vocabulary API, and replace the four text fields with tag pickers labeled Materiales, Piedras, Cadena, and Hilo. Assigned tags use the secondary badge; suggested tags and tags added from search use the primary badge. Verify `should hide the description when the review card opens` and `should color assigned and suggested tags differently`.
- [x] 5.2 On `/products/catalog`, label the entry control «Clasificación automática» and the run control «Empezar clasificación». Add «Seleccionar todos los filtrados», paging the current catalog query at 50 rows and stopping at 5000 ids, with a toast when the filter is larger than 5000. Leave the edit-page label «Analizar clasificación». Verify `should select every filtered product when the admin chooses select all` and `should keep the edit-page analyze label`.
- [x] 5.3 Add `frontend/e2e/classification-review.spec.ts` covering the catalog labels, select-all, the review card without the description, and the two tag colors. Update `Documentos/Historias/HU-EP1-010.md` so the acceptance notes match this behavior and the change name. Verify the Playwright spec and that the historia mentions component tags and the 5000 batch cap.

## Workflow follow-up

- Archive the change after implementation and spec sync.