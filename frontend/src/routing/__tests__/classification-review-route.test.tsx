import { describe, it, expect, vi } from 'vitest';
import { render, screen } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { AdminRoute } from '@/components/auth';
import { ROUTES } from '@/routing/routes';

vi.mock('@/providers', () => ({
  useAuth: vi.fn(),
}));

import { useAuth } from '@/providers';

function ClassificationReviewStub() {
  return <span>Clasificación de catálogo</span>;
}

function OperatorBlockedTest() {
  return (
    <MemoryRouter initialEntries={[ROUTES.PRODUCTS.CLASSIFICATION_REVIEW]}>
      <Routes>
        <Route element={<AdminRoute />}>
          <Route
            path={ROUTES.PRODUCTS.CLASSIFICATION_REVIEW}
            element={<ClassificationReviewStub />}
          />
        </Route>
      </Routes>
    </MemoryRouter>
  );
}

describe('classification-review route guard', () => {
  it('denies operators', () => {
    vi.mocked(useAuth).mockReturnValue({
      isAuthenticated: true,
      isLoading: false,
      user: { role: 'Operator', id: 'op-1', email: 'op@test', name: 'Op' },
    } as ReturnType<typeof useAuth>);

    render(<OperatorBlockedTest />);

    expect(screen.getByText('Acceso Denegado')).toBeInTheDocument();
    expect(screen.queryByText('Clasificación de catálogo')).not.toBeInTheDocument();
  });
});