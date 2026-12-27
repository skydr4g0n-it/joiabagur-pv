/**
 * Application Route Constants
 * Centralized route definitions for the application
 */

export const ROUTES = {
  // Public routes
  AUTH: {
    LOGIN: '/auth/login',
  },

  // Protected routes
  DASHBOARD: '/dashboard',

  // Module routes - organized by epic
  PRODUCTS: {
    ROOT: '/products',
    CATALOG: '/products/catalog',
    CREATE: '/products/create',
    EDIT: (id: string) => `/products/${id}/edit`,
    IMPORT: '/products/import',
    COMPONENTS: '/products/components',
    COMPONENT_TEMPLATES: '/products/component-templates',
    CLASSIFICATION_REVIEW: '/products/classification-review',
  },
  INVENTORY: {
    ROOT: '/inventory',
    STOCK: '/inventory/stock',
    ASSIGN: '/inventory/assign',
    IMPORT: '/inventory/import',
    ADJUST: '/inventory/adjust',
    TRANSFER: '/inventory/transfer',
    MOVEMENTS: '/inventory/movements',
    CENTRALIZED: '/inventory/centralized',
    COMPONENTS: '/inventory/components',
  },
  SALES: {
    ROOT: '/sales',
    NEW: '/sales/new',
    NEW_SCAN: '/sales/new/scan',
    CART: '/sales/cart',
    HISTORY: '/sales/history',
    DETAIL: (id: string) => `/sales/${id}`,
  },
  RETURNS: {
    ROOT: '/returns',
    NEW: '/returns/new',
    HISTORY: '/returns/history',
    DETAIL: (id: string) => `/returns/${id}`,
  },
  CASH: '/cash',
  GIFT_CARDS: {
    ROOT: '/gift-cards',
    ISSUE: '/gift-cards/issue',
    DETAIL: (id: string) => `/gift-cards/${id}`,
    EXCHANGE: (id: string) => `/gift-cards/${id}/exchange`,
  },
  PAYMENT_METHODS: '/payment-methods',
  USERS: '/users',
  POINTS_OF_SALE: {
    ROOT: '/points-of-sale',
    NEW: '/points-of-sale/new',
    EDIT: (id: string) => `/points-of-sale/${id}/edit`,
  },
  REPORTS: {
    ROOT: '/reports',
    SALES: '/reports/sales',
    PRODUCT_MARGINS: '/reports/product-margins',
    PRODUCTS_WITHOUT_COMPONENTS: '/reports/products-without-components',
    INVENTORY_MOVEMENT_SUMMARY: '/reports/inventory-movement-summary',
  },
  /** @deprecated Use ROUTES.PRODUCTS.CLASSIFICATION_REVIEW */
  PROFILE_REVIEW: '/admin/profile-review',
} as const;

/**
 * Check if a route is public (doesn't require authentication)
 */
export function isPublicRoute(path: string): boolean {
  const publicRoutes = [ROUTES.AUTH.LOGIN];
  return publicRoutes.some((route) => path.startsWith(route));
}
