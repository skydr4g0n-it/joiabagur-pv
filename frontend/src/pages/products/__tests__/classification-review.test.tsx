import { describe, it, expect, vi, beforeEach } from 'vitest';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import ClassificationReviewPage from '../classification-review';
import { catalogClassificationService } from '@/services/catalog-classification.service';

vi.mock('@/services/catalog-classification.service');
vi.mock('@/services/component.service', () => ({
  componentService: { searchComponents: vi.fn() },
}));
vi.mock('sonner', () => ({
  toast: { success: vi.fn(), error: vi.fn(), info: vi.fn() },
}));

const queueItem = {
  draftId: 'draft-1',
  productId: 'prod-1',
  sku: 'SKU-1',
  name: 'Anillo plata',
  reviewStatus: 'Pending',
  jewelryPieceTypeId: 'pt-anillo',
  materialTags: [
    { id: 'mat-assigned', description: 'Plata', origin: 'assigned' as const },
    { id: 'mat-suggested', description: 'Oro', origin: 'suggested' as const },
  ],
  stoneTags: [],
  chainTags: [],
  threadTags: [],
  arosTags: [{ id: 'aros-1', description: 'Aros oro', origin: 'assigned' as const }],
};

describe('ClassificationReviewPage', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    vi.mocked(catalogClassificationService.getVocabulary).mockResolvedValue({
      pieceTypes: [{ id: 'pt-anillo', code: 'anillo', displayName: 'Anillo' }],
      materials: [],
      stones: [],
    });
    vi.mocked(catalogClassificationService.getReviewQueue).mockResolvedValue({
      items: [queueItem],
      totalCount: 1,
      page: 1,
      pageSize: 50,
    });
  });

  it('should show every finding field when the piece type is anillo', async () => {
    render(
      <MemoryRouter>
        <ClassificationReviewPage />
      </MemoryRouter>,
    );

    await waitFor(() => {
      expect(screen.getByText('Materiales')).toBeInTheDocument();
      expect(screen.getByText('Piedras')).toBeInTheDocument();
      expect(screen.getByText('Fornitura de colgante')).toBeInTheDocument();
      expect(screen.getByText('Fornitura de pulsera/tobillera')).toBeInTheDocument();
      expect(screen.getByText('Aros')).toBeInTheDocument();
    });

    expect(screen.queryByText(/^Cadena$/)).not.toBeInTheDocument();
    expect(screen.queryByText(/^Hilo$/)).not.toBeInTheDocument();
  });

  it('should hide the description when the review card opens', async () => {
    render(
      <MemoryRouter>
        <ClassificationReviewPage />
      </MemoryRouter>,
    );

    await waitFor(() => {
      expect(screen.getByText('Materiales')).toBeInTheDocument();
    });

    expect(screen.queryByLabelText(/descripción/i)).not.toBeInTheDocument();
    expect(screen.queryByText(/descripción de prueba/i)).not.toBeInTheDocument();
    expect(screen.getByText('Aros')).toBeInTheDocument();
    expect(screen.getByText('Aros oro')).toBeInTheDocument();
  });

  it('should color assigned and suggested tags differently', async () => {
    render(
      <MemoryRouter>
        <ClassificationReviewPage />
      </MemoryRouter>,
    );

    await waitFor(() => {
      expect(screen.getByText('Plata')).toBeInTheDocument();
      expect(screen.getByText('Oro')).toBeInTheDocument();
    });

    const plata = screen.getByText('Plata').closest('[data-tag-origin]');
    const oro = screen.getByText('Oro').closest('[data-tag-origin]');
    expect(plata?.getAttribute('data-tag-origin')).toBe('assigned');
    expect(oro?.getAttribute('data-tag-origin')).toBe('suggested');
  });
});