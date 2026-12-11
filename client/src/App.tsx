import React from 'react';
import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';
import { AuthProvider } from './features/auth/AuthContext';
import { LoginPage } from './features/auth/LoginPage';
import { ProtectedRoute } from './routes/ProtectedRoute';
import { Layout } from './components/Layout';
import { TablesPage } from './features/tables/TablesPage';
import { SessionDetailPage } from './features/tables/SessionDetailPage';
import { OrderCounterPage } from './features/order/OrderCounterPage';
import { KitchenQueuePage } from './features/order/KitchenQueuePage';
import { BillCheckoutPage } from './features/bill/BillCheckoutPage';
import { MenuManagePage } from './features/menu/MenuManagePage';
import { ReportsPage } from './features/admin/ReportsPage';
import { UsersPage } from './features/admin/UsersPage';
import { CouponsPage } from './features/admin/CouponsPage';
import { SettingsAuditPage } from './features/admin/SettingsAuditPage';

export default function App() {
  return (
    <AuthProvider>
      <BrowserRouter>
        <Routes>
          <Route path="/login" element={<LoginPage />} />
          <Route
            element={
              <ProtectedRoute>
                <Layout />
              </ProtectedRoute>
            }
          >
            <Route path="/" element={<Navigate to="/tables" replace />} />
            <Route path="/tables" element={<TablesPage />} />
            <Route path="/sessions/:id" element={<SessionDetailPage />} />
            <Route path="/sessions/:id/order" element={<OrderCounterPage />} />
            <Route path="/kitchen" element={<KitchenQueuePage />} />
            <Route path="/bills/:id" element={<BillCheckoutPage />} />
            <Route path="/admin/menu" element={<MenuManagePage />} />
            <Route path="/admin/reports" element={<ProtectedRoute adminOnly><ReportsPage /></ProtectedRoute>} />
            <Route path="/admin/users" element={<ProtectedRoute adminOnly><UsersPage /></ProtectedRoute>} />
            <Route path="/admin/coupons" element={<ProtectedRoute adminOnly><CouponsPage /></ProtectedRoute>} />
            <Route path="/admin/settings" element={<ProtectedRoute adminOnly><SettingsAuditPage /></ProtectedRoute>} />
          </Route>
          <Route path="*" element={<Navigate to="/tables" replace />} />
        </Routes>
      </BrowserRouter>
    </AuthProvider>
  );
}
