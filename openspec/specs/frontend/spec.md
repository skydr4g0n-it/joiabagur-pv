# frontend Specification

## Purpose

Define the React + Metronic SPA shell, routing, layout, and shared UI patterns used across authenticated features.

## Requirements

### Requirement: Layout Configuration

The frontend SHALL use Metronic Layout 8 (sidebar navigation) as the primary application layout, providing consistent navigation structure across all authenticated pages.

#### Scenario: Default Layout Rendering
- **WHEN** user navigates to any authenticated route
- **THEN** Layout 8 renders with sidebar, header, and main content area
- **AND** sidebar displays project-specific navigation menu

#### Scenario: Responsive Behavior
- **WHEN** application is viewed on mobile device
- **THEN** sidebar collapses to hamburger menu
- **AND** navigation remains accessible via drawer

### Requirement: Project Routing Structure

The frontend SHALL implement a modular routing structure organized by business domain (epic), with lazy loading for optimal bundle size.

#### Scenario: Route Organization
- **WHEN** navigating to a module
- **THEN** URL reflects the module path (e.g., `/products`, `/inventory`, `/sales`)
- **AND** appropriate page component is rendered within Layout 8

#### Scenario: Default Route
- **WHEN** user navigates to root path `/`
- **THEN** user is redirected to `/dashboard`

#### Scenario: Lazy Loading
- **WHEN** page component is requested
- **THEN** component is loaded on demand
- **AND** initial bundle size remains under 500KB

#### Scenario: Dashboard role bifurcation
- **WHEN** authenticated user navigates to `/dashboard`
- **THEN** the dashboard page component determines user role from auth context
- **AND** renders AdminDashboard for Administrator role
- **AND** renders OperatorDashboard for Operator role

### Requirement: Sidebar Navigation Menu

The frontend SHALL display a role-based sidebar menu with icons and clear labels in Spanish, showing different navigation options based on user role.

#### Scenario: Administrator Menu Structure
- **WHEN** sidebar is visible for an Administrator user
- **THEN** menu displays: Dashboard, Inventario, Ventas, Devoluciones, Reportes, Configuración
- **AND** Configuración contains submenu: Productos, Métodos de Pago, Usuarios, Puntos de Venta
- **AND** each item has an appropriate icon

#### Scenario: Operator Menu Structure
- **WHEN** sidebar is visible for an Operator user
- **THEN** menu displays: Dashboard, Ventas, Devoluciones, Inventario
- **AND** no access to Configuración, Reportes, or administrative functions
- **AND** each item has an appropriate icon

#### Scenario: Active State
- **WHEN** user is on a specific module page
- **THEN** corresponding sidebar menu item is visually highlighted

#### Scenario: Menu Rendering Based on Auth Context
- **WHEN** user role changes or user logs in
- **THEN** sidebar menu re-renders with appropriate menu for the role

### Requirement: API Client Configuration

The frontend SHALL provide a centralized HTTP client service configured with the backend API base URL from environment variables.

#### Scenario: Environment-based Configuration
- **WHEN** application starts
- **THEN** API client reads base URL from `VITE_API_BASE_URL`
- **AND** all API requests use this base URL

#### Scenario: Request Interceptor Support
- **WHEN** API request is made
- **THEN** request passes through interceptor chain
- **AND** Authorization header can be added (when auth is implemented)

#### Scenario: Error Handling
- **WHEN** API request fails
- **THEN** error is captured by response interceptor
- **AND** appropriate error handling can be applied

### Requirement: Type Definitions

The frontend SHALL provide TypeScript type definitions for common API response patterns and shared domain types.

#### Scenario: API Response Types
- **WHEN** API response is received
- **THEN** response can be typed with generic wrapper types
- **AND** TypeScript provides autocomplete and type checking

#### Scenario: Pagination Types
- **WHEN** paginated data is requested
- **THEN** response includes typed pagination metadata
- **AND** page size is limited to 50 items maximum per project constraints

### Requirement: Environment Configuration

The frontend SHALL support environment-based configuration via `.env` files compatible with Vite.

#### Scenario: Development Environment
- **WHEN** running in development mode
- **THEN** `.env.development` values are loaded
- **AND** API points to local backend

#### Scenario: Environment Variable Prefix
- **WHEN** accessing environment variables
- **THEN** only variables prefixed with `VITE_` are exposed to client code
- **AND** sensitive values are not leaked

### Requirement: Folder Organization

The frontend SHALL maintain a consistent folder structure separating concerns: pages by module, shared services, reusable types, and context providers.

#### Scenario: Service Location
- **WHEN** creating a new API service
- **THEN** service is placed in `services/` directory
- **AND** follows naming convention `[module].service.ts`

#### Scenario: Type Location
- **WHEN** creating shared types
- **THEN** types are placed in `types/` directory
- **AND** domain-specific types are in `[domain].types.ts`

#### Scenario: Page Location
- **WHEN** creating module pages
- **THEN** pages are placed in `pages/[module]/` directory
- **AND** main page is named `page.tsx` or `index.tsx`

### Requirement: Currency and Localization

The frontend SHALL display all monetary values using Euro (EUR) currency format with Spanish (Spain) locale formatting conventions.

#### Scenario: Price Display Format
- **WHEN** displaying product prices, sale totals, or any monetary value
- **THEN** the currency symbol € (Euro) is shown
- **AND** numbers are formatted using Spanish locale (es-ES) with comma as decimal separator
- **AND** minimum 2 decimal places are displayed

#### Scenario: Currency Formatting with Intl API
- **WHEN** using Intl.NumberFormat for currency display
- **THEN** locale is set to 'es-ES'
- **AND** currency is set to 'EUR'
- **AND** style is set to 'currency'

#### Scenario: Simple Price Display
- **WHEN** displaying prices without full Intl formatting
- **THEN** the € symbol precedes the numeric value
- **AND** two decimal places are shown (e.g., €299.99)

### Requirement: Operator Dashboard Layout

The frontend SHALL provide an OperatorLayout wrapper for the operator dashboard that hides the Metronic sidebar and displays a sticky bottom action bar, optimizing screen real estate for mobile/tablet POS use.

#### Scenario: Sidebar hidden on operator dashboard
- **WHEN** authenticated operator views the dashboard
- **THEN** the Layout 8 sidebar is hidden or collapsed
- **AND** the full viewport width is available for dashboard content

#### Scenario: Sidebar visible on other operator pages
- **WHEN** authenticated operator navigates away from the dashboard
- **THEN** the Layout 8 sidebar returns to its normal behavior
- **AND** standard navigation is available

#### Scenario: Admin layout unaffected
- **WHEN** authenticated administrator views the dashboard
- **THEN** the Layout 8 sidebar remains visible in its standard configuration
- **AND** no OperatorLayout wrapper is applied

### Requirement: Dashboard Chart Components

The frontend SHALL use Recharts for rendering line, bar, and donut chart components on the dashboard, keeping bundle impact minimal through lazy loading.

#### Scenario: Chart library loaded on demand
- **WHEN** user navigates to the dashboard
- **THEN** Recharts components are loaded as part of the lazy-loaded dashboard page
- **AND** chart library does not increase the initial bundle size

#### Scenario: Charts display with Euro formatting
- **WHEN** charts display monetary values on axes or tooltips
- **THEN** values are formatted using Intl.NumberFormat with locale 'es-ES' and currency 'EUR'

### Requirement: Persistent Sales Cart State
The frontend SHALL provide a sales cart state container that persists cart lines in browser storage and restores them across page reloads.

#### Scenario: Cart state survives reload
- **WHEN** the operator adds one or more lines to the sales cart
- **AND** reloads the browser tab
- **THEN** the cart state is restored from persisted storage
- **AND** line metadata needed for UI rendering remains available

### Requirement: Cart Expiration Policy
The frontend SHALL apply a cart time-to-live policy of 10 hours of inactivity so stale carts are automatically invalidated.

#### Scenario: Expire stale cart on next access
- **WHEN** cart data exceeds 10 hours since last cart activity
- **THEN** frontend clears stale cart data before checkout interactions
- **AND** informs the user that the previous cart expired

### Requirement: Cart Composition Constraints
The frontend SHALL enforce single point-of-sale and single payment-method composition rules while adding new lines to cart.

#### Scenario: Reject line with different point of sale
- **WHEN** cart already contains lines from one point of sale
- **AND** operator attempts to add a line with a different point of sale
- **THEN** frontend blocks the addition
- **AND** displays a validation message explaining the mismatch

#### Scenario: Reject line with different payment method when fixed
- **WHEN** cart already has an established payment method context
- **AND** operator attempts to add a line with a different payment method
- **THEN** frontend blocks the addition
- **AND** keeps existing cart unchanged

### Requirement: Sales Cart Page and Checkout Confirmation
The frontend SHALL provide route `/sales/cart` with line listing, line removal, totals, payment method selection, and a confirmation dialog before bulk submission.

#### Scenario: Remove line from cart
- **WHEN** operator removes a line in `/sales/cart`
- **THEN** the line is deleted from cart state
- **AND** totals and badge count update immediately

#### Scenario: Confirm bulk checkout from cart
- **WHEN** operator opens checkout confirmation in `/sales/cart`
- **THEN** dialog shows line count, total amount, selected payment method, and global note input
- **AND** confirming sends a bulk request to the backend

### Requirement: Per-Line Stock Revalidation in Cart
The frontend SHALL revalidate stock for each cart line against the selected point of sale before allowing checkout. A line that stores a component SHALL also revalidate that component's quantity at the same point of sale.

#### Scenario: Stock insufficient for one or more lines
- **WHEN** revalidation detects `quantity > available stock` for any line
- **THEN** frontend marks affected lines as insufficient stock
- **AND** disables the checkout action
- **AND** communicates which lines must be removed before retrying

#### Scenario: Component stock insufficient for one line
- **GIVEN** a cart line for 2 colgantes that stores a Cadena
- **WHEN** that Cadena has quantity 1 at the cart point of sale
- **THEN** the frontend marks that line as insufficient component stock
- **AND** disables the checkout action

### Requirement: Cart line stores the thread or chain choice
The cart SHALL store, for each pulsera, colgante, or pendientes line at a point of sale with `AllowComponentSelection` true, either a component id or the explicit choice of no component, whenever at least one matching component has quantity greater than 0. The line price SHALL show the official price plus the sale-price delta. Changing the choice SHALL update the line price before checkout.

#### Scenario: Adding a pendant stores the default chain at the official price
- **GIVEN** an empty cart
- **AND** a point of sale with `AllowComponentSelection` true
- **AND** a colgante whose official price is 100.00 and whose default Cadena has master sale price 10.00 and quantity greater than 0
- **WHEN** the operator adds one unit of that colgante
- **THEN** the cart line stores that Cadena
- **AND** the line price is 100.00

#### Scenario: Choosing no chain subtracts the default sale price
- **GIVEN** a cart line for that colgante
- **WHEN** the operator chooses to sell without a chain
- **THEN** the line stores no component
- **AND** the line price is 90.00

#### Scenario: A dearer chain raises the line price
- **GIVEN** that colgante and another in-stock Cadena whose master sale price is 20.00
- **WHEN** the operator selects that Cadena
- **THEN** the line price is 110.00

#### Scenario: A point of sale with the flag off has no selector
- **GIVEN** a point of sale with `AllowComponentSelection` false
- **AND** a colgante whose official price is 30.00 and whose only Cadena has stock
- **WHEN** the operator adds that colgante
- **THEN** the cart line shows no component selector
- **AND** the line price is 30.00

### Requirement: No product-photo recognition navigation
The frontend SHALL NOT list "Modelo de IA" in the sidebar and SHALL NOT register routes for `/admin/ai-model` or `/sales/new/image`.

#### Scenario: Administrator menu omits the model entry
- **GIVEN** an authenticated administrator
- **WHEN** the sidebar is rendered
- **THEN** no menu item is labeled "Modelo de IA"
- **AND** no menu item links to `/admin/ai-model`

#### Scenario: Retired paths are not routed
- **GIVEN** the application router
- **WHEN** a user navigates to `/admin/ai-model` or `/sales/new/image`
- **THEN** no recognition page component is loaded
- **AND** the existing catch-all navigates to `/dashboard`

### Requirement: Sales Entry Points and Cart Visibility
The frontend SHALL expose cart access from the manual sales page and sales navigation, including a line-count badge. The frontend SHALL NOT expose an image-recognition sales page.

#### Scenario: Add to cart from manual sales page
- **GIVEN** an operator on `/sales/new`
- **WHEN** the operator completes valid form data
- **THEN** the frontend provides the action "Añadir al carrito"
- **AND** the added line appears in the cart count immediately

#### Scenario: Cart badge in sales layout
- **GIVEN** a user navigating inside `/sales/*`
- **WHEN** the sales layout is shown
- **THEN** the sales layout or nav displays a cart badge with the current line count
- **AND** clicking the badge navigates to `/sales/cart`

#### Scenario: Image sales page is not a cart entry point
- **GIVEN** the cart has at least one line
- **WHEN** the user opens `/sales/new/image`
- **THEN** the application does not render a recognition page with "Ver carrito"
- **AND** the existing catch-all navigates to `/dashboard`

### Requirement: Catalog classification admin navigation

The frontend SHALL expose catalog classification under the Productos module with user-facing Spanish labels “Clasificación de catálogo” and “Revisión de clasificación”. The frontend SHALL NOT use “IA”, “enrichment”, or “perfil IA” in labels for this feature. On `/products/catalog` the control that enters selection mode SHALL read «Clasificación automática», and the control that runs analysis SHALL read «Empezar clasificación».

#### Scenario: Review route under products

- **WHEN** an administrator opens the Productos section
- **THEN** a menu entry leads to the classification review queue
- **AND** the route is not nested only under Configuración

#### Scenario: Catalog batch action label

- **WHEN** an administrator is not in selection mode on the product catalog
- **THEN** the entry control reads «Clasificación automática»
- **WHEN** the administrator has selected at least one product
- **THEN** the run control reads «Empezar clasificación»

### Requirement: Classification vocabulary from API

The review and product classification UI SHALL load piece types from the backend API. Materiales, Piedras, Fornitura de colgante, Fornitura de pulsera/tobillera, and Aros SHALL search active components of that kind from the backend. The UI SHALL NOT keep a static list of those options for validation.

#### Scenario: Review dropdown matches server vocabulary

- **GIVEN** the vocabulary API has returned the selectable piece types
- **WHEN** the review form loads
- **THEN** the piece-type options match the vocabulary API response
- **AND** Collar, Cinturón, Diadema, and Broche are absent
- **AND** submitting a component that is not an active component of that kind is prevented client-side and rejected server-side

### Requirement: Simplified review fields

The classification review UI SHALL edit piece type and the tag fields Materiales, Piedras, Fornitura de colgante, Fornitura de pulsera/tobillera, and Aros. It SHALL show all of those fields for every piece type. Assigned tags and suggested tags SHALL use different background colors. The UI SHALL NOT show the product description. The UI SHALL NOT present size, color, style, or occasion fields for this feature.

#### Scenario: No size field in review

- **GIVEN** a pending classification
- **WHEN** an administrator opens the classification review screen
- **THEN** no size or talla field is shown for classification
- **AND** no description block is shown

#### Scenario: Two tag colors

- **GIVEN** one material is already assigned and another is only suggested
- **WHEN** the administrator views Materiales
- **THEN** the two tags have different background colors

#### Scenario: Every piece type shows every finding field

- **GIVEN** a pending product whose piece type is anillo
- **WHEN** an administrator opens that review
- **THEN** the fields Materiales, Piedras, Fornitura de colgante, Fornitura de pulsera/tobillera, and Aros are all shown
- **AND** the titles Cadena and Hilo are absent

### Requirement: Finding labels on inventory and sale choice
The component inventory page SHALL name the tracked kinds «Fornitura de colgante», «Fornitura de pulsera/tobillera», and Aros. The sale empty choice SHALL read «Sin fornitura de colgante» for a colgante, «Sin fornitura de pulsera/tobillera» for a pulsera, and «Sin aros» for pendientes.

#### Scenario: Inventory page names the findings
- **GIVEN** an administrator
- **WHEN** the administrator opens the component inventory page
- **THEN** the page describes the stock as fornitura de colgante, fornitura de pulsera/tobillera, and aros
- **AND** the search placeholder is «Fornitura de colgante»

#### Scenario: Pendant sale offers the empty finding
- **GIVEN** a colgante sale whose point of sale allows component selection
- **AND** at least one in-stock Cadena is offered
- **WHEN** the operator opens the component choice
- **THEN** one option reads «Sin fornitura de colgante»

#### Scenario: Bracelet sale offers the empty finding
- **GIVEN** a pulsera sale whose point of sale allows component selection
- **AND** at least one in-stock Hilo is offered
- **WHEN** the operator opens the component choice
- **THEN** one option reads «Sin fornitura de pulsera/tobillera»

### Requirement: Cash register navigation and page
The frontend SHALL add a «Caja» item for administrators and operators. The cash page SHALL let the user pick a point of sale they can access, show current cash, open, adjust, and close, and list history with discrepancy highlighting. UI copy SHALL be Spanish. Amounts SHALL use EUR and `es-ES`.

#### Scenario: Operator opens the cash page
- **GIVEN** an authenticated operator assigned to POS A with AllowCashRegister true
- **WHEN** the operator opens Caja
- **THEN** the page lists POS A
- **AND** shows current cash, register state, and the actions allowed in that state

#### Scenario: Administrator sees every cash-enabled POS
- **GIVEN** an authenticated administrator
- **AND** POS A and POS B with AllowCashRegister true
- **WHEN** the administrator opens Caja
- **THEN** both points of sale are available

### Requirement: Cash register pending banner
When an **operator** works on a point of sale with `AllowCashRegister = true`, the frontend SHALL show a persistent banner if that register is closed or a session is still open. Administrators SHALL NOT see this banner (nor the same inline alert copy on sales flows). Both roles SHALL remain blocked from submitting when the register is closed. The banner SHALL offer a control that opens the cash page.

#### Scenario: Closed register banner
- **GIVEN** an operator working on POS A with AllowCashRegister true and no open session
- **WHEN** an authenticated page is shown
- **THEN** a banner states that the register is closed
- **AND** the banner opens the cash page
