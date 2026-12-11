import { api } from './http';

export type UserRole = 'Staff' | 'Admin';

export interface UserDto {
  id: string;
  username: string;
  fullName: string;
  role: UserRole;
  isActive: boolean;
  lockoutUntil: string | null;
  createdAt: string;
}

export interface LoginResponse {
  accessToken: string;
  expiresAt: string;
  user: UserDto;
}

export const authApi = {
  login: (username: string, password: string) =>
    api<LoginResponse>('/api/auth/login', {
      method: 'POST',
      body: JSON.stringify({ username, password }),
    }),
  me: () => api<UserDto>('/api/auth/me'),
  changePassword: (currentPassword: string, newPassword: string) =>
    api<void>('/api/auth/change-password', {
      method: 'POST',
      body: JSON.stringify({ currentPassword, newPassword }),
    }),
  listUsers: () => api<UserDto[]>('/api/users'),
  createUser: (payload: { username: string; fullName: string; password: string; role: UserRole }) =>
    api<UserDto>('/api/users', { method: 'POST', body: JSON.stringify(payload) }),
  updateUser: (id: string, payload: { fullName: string; role: UserRole }) =>
    api<UserDto>(`/api/users/${id}`, { method: 'PUT', body: JSON.stringify(payload) }),
  disableUser: (id: string) => api<void>(`/api/users/${id}/disable`, { method: 'POST' }),
  enableUser: (id: string) => api<void>(`/api/users/${id}/enable`, { method: 'POST' }),
  resetPassword: (id: string, newPassword: string) =>
    api<void>(`/api/users/${id}/reset-password`, {
      method: 'POST',
      body: JSON.stringify({ newPassword }),
    }),
  deleteUser: (id: string) => api<void>(`/api/users/${id}`, { method: 'DELETE' }),
};
