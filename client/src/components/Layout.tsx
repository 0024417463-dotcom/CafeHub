import React from 'react';
import { NavLink, Outlet, useNavigate } from 'react-router-dom';
import { useAuth } from '../features/auth/AuthContext';

export function Layout() {
  const { user, logout } = useAuth();
  const navigate = useNavigate();

  function handleLogout() {
    logout();
    navigate('/login');
  }

  return (
    <div className="app-shell">
      <aside className="sidebar">
        <div className="brand">☕ CafeHub</div>

        <div className="nav-section">Quầy phục vụ</div>
        <NavLink to="/tables" className="nav-link">Sơ đồ bàn</NavLink>
        <NavLink to="/kitchen" className="nav-link">Hàng đợi pha chế</NavLink>
        <NavLink to="/admin/menu" className="nav-link">Thực đơn &amp; Kho</NavLink>

        {user?.role === 'Admin' && (
          <>
            <div className="nav-section">Quản trị</div>
            <NavLink to="/admin/reports" className="nav-link">Báo cáo</NavLink>
            <NavLink to="/admin/coupons" className="nav-link">Mã giảm giá</NavLink>
            <NavLink to="/admin/users" className="nav-link">Tài khoản</NavLink>
            <NavLink to="/admin/settings" className="nav-link">Cấu hình &amp; Nhật ký</NavLink>
          </>
        )}

        <div className="sidebar-footer">
          <div style={{ fontWeight: 600 }}>{user?.fullName}</div>
          <div style={{ opacity: 0.7, marginBottom: 10 }}>
            {user?.username} · {user?.role === 'Admin' ? 'Quản trị' : 'Nhân viên'}
          </div>
          <button className="btn btn-sm" style={{ width: '100%' }} onClick={handleLogout}>
            Đăng xuất
          </button>
        </div>
      </aside>

      <main className="main-content">
        <Outlet />
      </main>
    </div>
  );
}
