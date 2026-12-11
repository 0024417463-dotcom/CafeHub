import { api } from './http';
import type { OrderDto } from './orderApi';

export type TableStatus = 'Empty' | 'Serving' | 'Locked';
export type SessionStatus = 'Open' | 'Locked' | 'Closed';

export interface SessionSummaryDto {
  id: string;
  status: SessionStatus;
  openedAt: string;
  orderCount: number;
  runningOrderCount: number;
  subtotal: number;
  isOverdue: boolean;
}

export interface TableDto {
  id: string;
  number: string;
  area: string;
  status: TableStatus;
  session: SessionSummaryDto | null;
  version: string;
}

export interface SessionDto {
  id: string;
  tableId: string;
  tableNumber: string;
  area: string;
  status: SessionStatus;
  openedAt: string;
  closedAt: string | null;
  openedBy: string;
  mergedIntoSessionId: string | null;
  orders: OrderDto[];
  subtotal: number;
  pendingBillId: string | null;
  paidBillId: string | null;
  isOverdue: boolean;
  version: string;
}

export const tableApi = {
  getTables: () => api<TableDto[]>('/api/tables'),
  createTable: (number: string, area: string) =>
    api<TableDto>('/api/tables', { method: 'POST', body: JSON.stringify({ number, area }) }),
  lockTable: (id: string) => api<void>(`/api/tables/${id}/lock`, { method: 'POST' }),
  unlockTable: (id: string) => api<void>(`/api/tables/${id}/unlock`, { method: 'POST' }),
  openSession: (tableId: string) =>
    api<{ sessionId: string }>(`/api/tables/${tableId}/sessions`, { method: 'POST' }),
  getSession: (id: string) => api<SessionDto>(`/api/sessions/${id}`),
  transfer: (sessionId: string, targetTableId: string) =>
    api<void>(`/api/sessions/${sessionId}/transfer`, {
      method: 'POST',
      body: JSON.stringify({ targetTableId }),
    }),
  merge: (sessionId: string, targetSessionId: string) =>
    api<void>(`/api/sessions/${sessionId}/merge`, {
      method: 'POST',
      body: JSON.stringify({ targetSessionId }),
    }),
  closeWithoutPayment: (sessionId: string) =>
    api<void>(`/api/sessions/${sessionId}/close`, { method: 'POST' }),
};
