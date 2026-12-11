import React, { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useAuth } from './AuthContext';

export function LoginPage() {
  const { login } = useAuth();
  const navigate = useNavigate();
  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    setError(null);
    setBusy(true);
    try {
      await login(username, password);
      navigate('/tables', { replace: true });
    } catch (err: any) {
      setError(err?.message ?? 'Đăng nhập thất bại.');
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="login-wrap">
      <div className="card login-card">
        <h1 style={{ marginTop: 0, marginBottom: 4 }}>☕ CafeHub</h1>
        <p className="muted" style={{ marginTop: 0, marginBottom: 18 }}>
          Hệ thống nội bộ — Nhân viên &amp; Quản trị
        </p>

        {error && <div className="alert alert-error">{error}</div>}

        <form onSubmit={handleSubmit}>
          <div className="field">
            <label>Tên đăng nhập</label>
            <input
              value={username}
              onChange={(e) => setUsername(e.target.value)}
              placeholder="admin hoặc nv01"
              autoFocus
              required
            />
          </div>
          <div className="field">
            <label>Mật khẩu</label>
            <input
              type="password"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              placeholder="••••••••"
              required
            />
          </div>
          <button className="btn btn-primary" style={{ width: '100%' }} disabled={busy}>
            {busy ? 'Đang đăng nhập...' : 'Đăng nhập'}
          </button>
        </form>

        <div className="muted" style={{ marginTop: 16, fontSize: 12 }}>
          Tài khoản mẫu: <b>admin</b> / <code>Admin@123</code> hoặc <b>nv01</b> / <code>Staff@123</code>
        </div>
      </div>
    </div>
  );
}
