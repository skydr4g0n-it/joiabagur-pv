import { describe, it, expect, vi } from 'vitest';
import { render, screen } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { AdminRoute } from '@/components/auth';
import { ROUTES } from '@/routing/routes';

vi.mock('@/providers', () => ({
  useAuth: vi.fn(),
}));

import { useAuth } from '@/providers';

function ProfileReviewStub() {
  return <a>Revisión de perfiles IA</a>;
}

function OperatorBlockedTest() {
  return (
    <MemoryRouter initialEntries={[ROUTES.PROFILE_REVIEW]}>
      <Routes>
        <Route element={<AdminRoute />}>
          <Route path={ROUTES.PROFILE_REVIEW} element={<ProfileReviewStub />} />
        </Route>
      </Routes>
    </MemoryRouter>
  );
}

describe('PROFILE_REVIEW route guard', () => {
  it('denies operators', () => {
    vi.mocked(useAuth).mockReturnValue({
      isAuthenticated: true,
      isLoading: false,
      user: { role: 'Operator', id: 'op-1', email: 'op@test', name: 'Op' },
    } as ReturnType<typeof useAuth>);

    render(<OperatorBlockedTest />);

    expect(screen.getByText('Acceso Denegado')).toBeInTheDocument();
    expect(screen.queryByText('Revisión de perfiles IA')).not.toBeInTheDocument();
  });
});