import { api } from './http';

export type BillStatus = 'Pending' | 'Paid' | 'Cancelled';
export type PaymentMethod = 'Cash' | 'BankTransfer';
export type DiscountType = 'Percentage' | 'FixedAmount';

export interface BillDto {
  id: string;
  sessionId: string;
  tableNumber: string;
  status: BillStatus;
  lines: {
    productName: string;
    sizeName: string;
    toppings: string;
    unitPrice: number;
    quantity: number;
    lineTotal: number;
  }[];
  subtotal: number;
  discountAmount: number;
  couponCode: string | null;
  adjustmentAmount: number;
  adjustmentReason: string | null;
  total: number;
  createdAt: string;
  createdBy: string;
  payment: { method: PaymentMethod; amount: number; paidAt: string; receivedBy: string } | null;
  version: string;
}

export interface CouponDto {
  id: string;
  code: string;
  type: DiscountType;
  value: number;
  maxDiscount: number | null;
  minOrderAmount: number;
  validFrom: string | null;
  validTo: string | null;
  totalUses: number;
  remainingUses: number;
  isActive: boolean;
  isUsed: boolean;
}

export interface RevenueReportDto {
  from: string;
  to: string;
  totalRevenue: number;
  billCount: number;
  totalSubtotal: number;
  totalDiscount: number;
  totalAdjustment: number;
  byMethod: Record<PaymentMethod, number>;
  days: { date: string; revenue: number; billCount: number }[];
}

export interface TopProductDto {
  productId: string;
  productName: string;
  quantity: number;
  revenue: number;
}

export interface CancellationReportDto {
  totalOrders: number;
  cancelledOrders: number;
  cancellationRate: number;
  reasons: { orderId: string; tableNumber: string; reason: string; cancelledAt: string; cancelledBy: string | null }[];
}

export interface LowStockDto {
  productId: string;
  productName: string;
  stockQuantity: number;
  threshold: number;
}

export interface SettingDto {
  key: string;
  value: string;
  description: string;
  updatedAt: string | null;
}

export interface AuditLogDto {
  id: string;
  username: string | null;
  action: string;
  entityName: string;
  beforeValue: string | null;
  afterValue: string | null;
  reason: string | null;
  createdAt: string;
}

export const billApi = {
  startCheckout: (sessionId: string) =>
    api<BillDto>(`/api/sessions/${sessionId}/bill`, { method: 'POST' }),
  getBill: (id: string) => api<BillDto>(`/api/bills/${id}`),
  applyCoupon: (id: string, code: string) =>
    api<BillDto>(`/api/bills/${id}/coupon`, { method: 'POST', body: JSON.stringify({ code }) }),
  removeCoupon: (id: string) => api<BillDto>(`/api/bills/${id}/coupon`, { method: 'DELETE' }),
  applyAdjustment: (id: string, amount: number, reason: string) =>
    api<BillDto>(`/api/bills/${id}/adjustment`, {
      method: 'POST',
      body: JSON.stringify({ amount, reason }),
    }),
  pay: (id: string, method: PaymentMethod, cashReceived: number | null, version: string) =>
    api<{ bill: BillDto; change: number | null }>(`/api/bills/${id}/pay`, {
      method: 'POST',
      body: JSON.stringify({ method, cashReceived, version }),
    }),
  cancelCheckout: (id: string) => api<void>(`/api/bills/${id}/cancel`, { method: 'POST' }),
  getCoupons: () => api<CouponDto[]>('/api/coupons'),
  createCoupon: (payload: {
    code: string;
    type: DiscountType;
    value: number;
    maxDiscount: number | null;
    minOrderAmount: number;
    validFrom: string | null;
    validTo: string | null;
    totalUses: number;
  }) => api<CouponDto>('/api/coupons', { method: 'POST', body: JSON.stringify(payload) }),
  setCouponActive: (id: string, active: boolean) =>
    api<void>(`/api/coupons/${id}/${active ? 'activate' : 'deactivate'}`, { method: 'POST' }),
  getRevenue: (from?: string, to?: string) =>
    api<RevenueReportDto>(`/api/reports/revenue${from ? `?from=${from}&to=${to ?? from}` : ''}`),
  getTopProducts: (from?: string, to?: string) =>
    api<TopProductDto[]>(`/api/reports/top-products${from ? `?from=${from}&to=${to ?? from}` : ''}`),
  getCancellations: (from?: string, to?: string) =>
    api<CancellationReportDto>(`/api/reports/cancellations${from ? `?from=${from}&to=${to ?? from}` : ''}`),
  getLowStock: () => api<LowStockDto[]>('/api/reports/low-stock'),
  getSettings: () => api<SettingDto[]>('/api/settings'),
  updateSetting: (key: string, value: string) =>
    api<SettingDto>(`/api/settings/${encodeURIComponent(key)}`, {
      method: 'PUT',
      body: JSON.stringify({ value }),
    }),
  getAuditLogs: (page = 1) =>
    api<{ items: AuditLogDto[]; totalCount: number }>(`/api/audit-logs?page=${page}&pageSize=30`),
};
