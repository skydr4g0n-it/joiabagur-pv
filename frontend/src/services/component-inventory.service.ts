import apiClient from './api.service';

export interface ComponentInventoryRow {
  id: string;
  componentId: string;
  pointOfSaleId: string;
  description: string;
  kind: number;
  quantity: number;
  isActive: boolean;
  masterSalePrice: number | null;
}

export interface ComponentInventoryPage {
  items: ComponentInventoryRow[];
  totalCount: number;
}

export const componentInventoryService = {
  list: async (pointOfSaleId: string): Promise<ComponentInventoryPage> => {
    const response = await apiClient.get<ComponentInventoryPage>('/component-inventory', {
      params: { pointOfSaleId, page: 1, pageSize: 50 },
    });
    return response.data;
  },

  assign: async (componentId: string, pointOfSaleId: string): Promise<ComponentInventoryRow> => {
    const response = await apiClient.post<ComponentInventoryRow>('/component-inventory/assign', {
      componentId,
      pointOfSaleId,
    });
    return response.data;
  },

  unassign: async (id: string): Promise<void> => {
    await apiClient.post(`/component-inventory/${id}/unassign`);
  },

  adjust: async (
    pointOfSaleId: string,
    reason: string,
    lines: { componentInventoryId: string; delta: number }[],
  ): Promise<void> => {
    await apiClient.post('/component-inventory/adjustments', {
      pointOfSaleId,
      reason,
      lines,
    });
  },
};
