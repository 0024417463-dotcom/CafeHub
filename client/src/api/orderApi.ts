import { api } from './http';

export type OrderState = 'Preparing' | 'Ready' | 'Completed' | 'Cancelled';
export type IceLevel = 'None' | 'Less' | 'Normal' | 'Extra';

export interface OrderItemDto {
  id: string;
  productId: string;
  productName: string;
  sizeName: string;
  basePrice: number;
  unitPrice: number;
  quantity: number;
  sugarLevel: number;
  iceLevel: IceLevel;
  toppings: { name: string; price: number }[];
  lineTotal: number;
}

export interface OrderDto {
  id: string;
  sessionId: string;
  tableNumber: string;
  state: OrderState;
  note: string | null;
  createdAt: string;
  createdBy: string;
  updatedAt: string | null;
  cancelReason: string | null;
  items: OrderItemDto[];
  total: number;
  version: string;
}

export interface CreateOrderItemPayload {
  productId: string;
  productSizeId: string;
  quantity: number;
  toppingIds: string[];
  sugarLevel: number;
  iceLevel: IceLevel;
}

export const orderApi = {
  createOrder: (
    sessionId: string,
    idempotencyKey: string,
    note: string | null,
    items: CreateOrderItemPayload[]
  ) =>
    api<OrderDto>(`/api/sessions/${sessionId}/orders`, {
      method: 'POST',
      idempotencyKey,
      body: JSON.stringify({ note, items }),
    }),
  getQueue: (states = 'Preparing,Ready') =>
    api<OrderDto[]>(`/api/orders?state=${encodeURIComponent(states)}`),
  markReady: (id: string, version: string) =>
    api<OrderDto>(`/api/orders/${id}/ready`, { method: 'POST', body: JSON.stringify({ version }) }),
  complete: (id: string, version: string) =>
    api<OrderDto>(`/api/orders/${id}/complete`, { method: 'POST', body: JSON.stringify({ version }) }),
  cancel: (id: string, reason: string, version: string) =>
    api<OrderDto>(`/api/orders/${id}/cancel`, {
      method: 'POST',
      body: JSON.stringify({ reason, version }),
    }),
};
