import { api } from './http';

export type ProductStatus = 'Active' | 'OutOfStock' | 'Discontinued';

export interface CategoryDto {
  id: string;
  name: string;
  sortOrder: number;
  isActive: boolean;
  productCount: number;
}

export interface ToppingDto {
  id: string;
  name: string;
  price: number;
  isActive: boolean;
}

export interface ProductSizeDto {
  id: string;
  name: string;
  price: number;
  isActive: boolean;
}

export interface ProductDto {
  id: string;
  categoryId: string;
  categoryName: string;
  name: string;
  description: string | null;
  status: ProductStatus;
  trackStock: boolean;
  stockQuantity: number | null;
  sizes: ProductSizeDto[];
  toppings: ToppingDto[];
  version: string;
}

export interface MenuCategoryDto {
  id: string;
  name: string;
  products: ProductDto[];
}

export const menuApi = {
  getCounterMenu: () => api<MenuCategoryDto[]>('/api/menu'),
  getCategories: () => api<CategoryDto[]>('/api/categories'),
  createCategory: (name: string, sortOrder: number) =>
    api<CategoryDto>('/api/categories', { method: 'POST', body: JSON.stringify({ name, sortOrder, isActive: true }) }),
  getProducts: (search?: string) =>
    api<ProductDto[]>(`/api/products${search ? `?search=${encodeURIComponent(search)}` : ''}`),
  createProduct: (payload: {
    categoryId: string;
    name: string;
    description: string | null;
    trackStock: boolean;
    initialStock: number | null;
    sizes: { id?: string | null; name: string; price: number; isActive: boolean }[];
    toppingIds: string[];
  }) => api<ProductDto>('/api/products', { method: 'POST', body: JSON.stringify(payload) }),
  changeStatus: (id: string, status: ProductStatus) =>
    api<ProductDto>(`/api/products/${id}/status`, { method: 'PATCH', body: JSON.stringify({ status }) }),
  adjustStock: (id: string, delta: number, reason: string) =>
    api<ProductDto>(`/api/products/${id}/stock-adjustments`, {
      method: 'POST',
      body: JSON.stringify({ delta, reason }),
    }),
  getToppings: () => api<ToppingDto[]>('/api/toppings'),
  createTopping: (name: string, price: number) =>
    api<ToppingDto>('/api/toppings', { method: 'POST', body: JSON.stringify({ name, price, isActive: true }) }),
};
