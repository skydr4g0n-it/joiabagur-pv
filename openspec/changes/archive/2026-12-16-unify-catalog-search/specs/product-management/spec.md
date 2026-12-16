# Spec Delta

## MODIFIED Requirements

### Requirement: Product Catalog Listing API
The system SHALL provide a paginated product catalog endpoint with role-based filtering: administrators see all products, operators see only products with Inventory records at their assigned points of sale. The endpoint SHALL accept an optional text `query` parameter for catalog search. **Product photos SHALL include accessible URL fields for display in UI.**

#### Scenario: Ignore short or missing catalog query
- **WHEN** an authenticated user requests GET /api/products without `query`, or with `query` shorter than 2 characters
- **THEN** the text query is ignored
- **AND** the response uses only role, inactive, classification, sort, and pagination parameters

#### Scenario: Filter catalog by text query
- **WHEN** an authenticated user requests GET /api/products with `query` of at least 2 characters
- **THEN** results are limited to products whose SKU matches exactly (case-insensitive) or whose name contains the query (case-insensitive)
- **AND** text filtering is applied after role, inactive, and classification filters and before sort and pagination

#### Scenario: Order SKU exact match before name matches
- **WHEN** an authenticated user requests GET /api/products with a valid `query` that exactly matches one product SKU and partially matches other products by name
- **THEN** the SKU exact match is ordered before name-only matches
- **AND** ordering within each group follows `sortBy` and `sortDirection`

#### Scenario: Administrator retrieves full product catalog
- **WHEN** an authenticated administrator requests GET /api/products with page=1, pageSize=50
- **THEN** the system returns a paginated result with up to 50 products from the global Product table
- **AND** includes pagination metadata (totalCount, totalPages, currentPage)
- **AND** each product includes Id, SKU, Name, Price, PrimaryPhotoUrl, and AvailableQuantity
- **AND** PrimaryPhotoUrl is a complete, accessible URL (not just filename) if a primary photo exists

#### Scenario: Operator retrieves filtered product catalog
- **WHEN** an authenticated operator requests GET /api/products with page=1, pageSize=50
- **THEN** the system returns ONLY products that have Inventory records at operator's assigned points of sale
- **AND** includes products with Quantity = 0 if Inventory record exists
- **AND** excludes products with no Inventory records at assigned POS
- **AND** aggregates quantities from all assigned POS for multi-POS operators

#### Scenario: Sort products by name
- **WHEN** an authenticated user requests GET /api/products?sortBy=Name
- **THEN** the products are returned sorted alphabetically by name (filtered by role)

#### Scenario: Sort products by creation date
- **WHEN** an authenticated user requests GET /api/products?sortBy=CreatedAt
- **THEN** the products are returned sorted by creation date (filtered by role)

#### Scenario: Navigate to next page
- **WHEN** an authenticated user requests GET /api/products?page=2&pageSize=50
- **THEN** the system returns products 51-100 with correct pagination metadata (filtered by role)

#### Scenario: Paginate text-filtered catalog
- **WHEN** an authenticated administrator requests GET /api/products?query=Anillo&page=2&pageSize=50
- **AND** more than 50 accessible products match the text query after other filters
- **THEN** the system returns page 2 of matching products
- **AND** totalCount reflects all matching accessible products across pages

#### Scenario: Combine text query with classification filter
- **WHEN** an authenticated administrator requests GET /api/products?query=Anillo&classificationFilter=pending&page=1&pageSize=50
- **THEN** only products that match the text query AND the classification filter are returned
- **AND** pagination metadata reflects the combined filter

#### Scenario: Operator with no assigned products
- **WHEN** an operator has no products in Inventory at assigned points of sale
- **THEN** GET /api/products returns an empty array with totalCount=0

#### Scenario: Require authentication for catalog access
- **WHEN** an unauthenticated user requests GET /api/products
- **THEN** the request is rejected with 401 Unauthorized

### Requirement: Product Search API
The system SHALL provide a dedicated search endpoint at GET /api/products/search that performs SKU exact match and name partial match with role-based filtering for short autocomplete-style lookups (sales, returns, scan). It is not used for the paginated catalog grid. **Product photos in search results SHALL include accessible URL fields.**

#### Scenario: Administrator searches by exact SKU match
- **WHEN** an authenticated administrator requests GET /api/products/search?query=JOY-001
- **AND** a product with SKU "JOY-001" exists in the global catalog
- **THEN** the system returns the matching product with its primary photo
- **AND** the primary photo URL is a complete, accessible URL (not just filename)

#### Scenario: Operator searches by exact SKU match in assigned inventory
- **WHEN** an authenticated operator requests GET /api/products/search?query=JOY-001
- **AND** a product with SKU "JOY-001" has Inventory records at operator's assigned POS
- **THEN** the system returns the matching product with its primary photo and quantity
- **AND** the primary photo URL is a complete, accessible URL if photo exists

#### Scenario: Operator searches for product not in assigned inventory
- **WHEN** an authenticated operator requests GET /api/products/search?query=JOY-999
- **AND** a product with SKU "JOY-999" exists but has NO Inventory records at operator's assigned POS
- **THEN** the system returns an empty array (product is hidden from operator)

#### Scenario: Administrator searches by partial name match
- **WHEN** an authenticated administrator requests GET /api/products/search?query=Anillo
- **AND** products with names containing "Anillo" exist (case-insensitive)
- **THEN** the system returns matching products from the global catalog up to the endpoint result cap

#### Scenario: Operator searches by partial name match
- **WHEN** an authenticated operator requests GET /api/products/search?query=Anillo
- **AND** products with names containing "Anillo" exist
- **THEN** the system returns ONLY matching products that have Inventory records at assigned POS up to the endpoint result cap

#### Scenario: Search returns no results
- **WHEN** an authenticated user searches for a term that matches no accessible products
- **THEN** the system returns an empty array (not 404)

#### Scenario: Search with minimum query length
- **WHEN** an authenticated user provides a query with less than 2 characters
- **THEN** the request is rejected with 400 Bad Request and validation error

#### Scenario: Search result limit
- **WHEN** a search query on GET /api/products/search matches more than 50 accessible products
- **THEN** only the first 50 results are returned (filtered by role)

#### Scenario: Require authentication for search
- **WHEN** an unauthenticated user requests the search endpoint
- **THEN** the request is rejected with 401 Unauthorized

### Requirement: Product Catalog Frontend
The system SHALL provide a user interface for browsing the product catalog with pagination and visual product cards. Content is filtered by the backend based on user role (admin sees all, operator sees only assigned products). Text search, sort, inactive, and classification filters SHALL share one catalog data path and URL-synchronized state.

#### Scenario: Display product catalog page
- **WHEN** an authenticated user navigates to the product catalog page
- **THEN** products are displayed in a grid or card layout
- **AND** each card shows SKU, name, price, quantity (if operator), and primary photo thumbnail
- **AND** pagination controls are displayed at the bottom when totalPages is greater than 1
- **AND** products with quantity = 0 display a warning badge or indicator

#### Scenario: Navigate through pages
- **WHEN** an authenticated user clicks the next page button
- **THEN** the next page of products is loaded and displayed
- **AND** the current page indicator is updated
- **AND** active text search and admin filters from the URL are included in the request

#### Scenario: Navigate to product edit
- **WHEN** an authenticated administrator clicks on a product card
- **THEN** the user is navigated to the product edit page

#### Scenario: Restore catalog after browser back with search query
- **WHEN** an authenticated administrator searched the catalog, opened product edit, and uses the browser back control
- **AND** the catalog URL still contains a search query of at least 2 characters
- **THEN** matching products are displayed in the grid
- **AND** skeleton loaders are not shown indefinitely

#### Scenario: Empty catalog display
- **WHEN** no products exist in the catalog
- **THEN** an empty state message is displayed
- **AND** prompts the user to import or create products

#### Scenario: Catalog loading state
- **WHEN** the catalog is being loaded
- **THEN** skeleton loaders are displayed in the card layout
- **AND** loaders are cleared when the catalog request completes whether or not a text search query is active

#### Scenario: Mobile responsive catalog
- **WHEN** an authenticated user views the catalog on mobile
- **THEN** the layout adjusts to a single column with responsive cards

### Requirement: Product Search Frontend
The system SHALL provide a search interface integrated into the product catalog for real-time product lookup via the paginated catalog API. Search results are filtered by the backend based on user role. Admin sort, classification, and inactive controls SHALL remain available alongside an active search query.

#### Scenario: Search with real-time filtering
- **WHEN** an authenticated user types in the search input
- **THEN** the search is triggered after 300ms debounce delay
- **AND** matching accessible products are loaded through the paginated catalog endpoint with the query parameter
- **AND** products with quantity = 0 display a warning indicator
- **AND** page resets to 1 when the query changes

#### Scenario: Display SKU exact match prominently
- **WHEN** a search matches a product by exact SKU
- **THEN** the matching product appears before name-only matches in the grid order

#### Scenario: Display partial name matches
- **WHEN** a search matches products by partial name
- **THEN** matching products are displayed in the catalog grid with pagination when results exceed one page

#### Scenario: Clear search results
- **WHEN** an authenticated user clicks the clear search button
- **THEN** the search query is cleared
- **AND** the full catalog is displayed again

#### Scenario: No search results
- **WHEN** a search returns no matching products
- **THEN** a "No results found" message is displayed
- **AND** suggests trying different search terms

#### Scenario: Search loading indicator
- **WHEN** a search is in progress
- **THEN** a loading indicator is displayed in the search input

### Requirement: Catalog classification actions

The product catalog admin UI SHALL offer batch classification analyze for selected products and SHALL display classification review status badges (pending, approved, rejected, not analyzed). The entry control SHALL be labeled «Clasificación automática». The run control SHALL be labeled «Empezar clasificación». While selection mode is on, the UI SHALL offer «Seleccionar todos los filtrados», which selects every product matching the current search, classification filter, and inactive filter, on every page. The catalog list itself SHALL stay paginated at a maximum of 50 rows per page.

#### Scenario: Batch analyze from catalog

- **WHEN** an administrator selects products and chooses «Empezar clasificación»
- **THEN** the frontend calls the batch analyze API with those ids
- **AND** shows a summary toast with analyzed and skipped counts

#### Scenario: Select every filtered product

- **GIVEN** the active filter matches 80 products across two pages
- **WHEN** the administrator chooses «Seleccionar todos los filtrados»
- **THEN** all 80 ids are selected
- **AND** the grid still shows at most 50 rows

#### Scenario: Select every filtered product with text search

- **GIVEN** a text search query matches 80 products across two catalog pages
- **WHEN** the administrator chooses «Seleccionar todos los filtrados»
- **THEN** all 80 ids are selected by paging through the catalog API with the same query and filters

#### Scenario: Filter by classification state

- **WHEN** an administrator filters the catalog by pending classification
- **THEN** only products with pending drafts appear