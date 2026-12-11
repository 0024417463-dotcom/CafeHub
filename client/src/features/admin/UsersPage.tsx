import React, { useEffect, useState } from 'react';
import { authApi, type UserDto, type UserRole } from '../../api/authApi';

export function UsersPage() {
  const [users, setUsers] = useState<UserDto[]>([]);
  const [username, setUsername] = useState('');
  const [fullName, setFullName] = useState('');
  const [password, setPassword] = useState('');
  const [role, setRole] = useState<UserRole>('Staff');
  const [error, setError] = useState<string | null>(null);

  async function load() {
    try {
      setUsers(await authApi.listUsers());
    } catch (e: any) {
      setError(e.message);
    }
  }

  useEffect(() => {
    load();
  }, []);

  async function createUser(e: React.FormEvent) {
    e.preventDefault();
    setError(null);
    try {
      await authApi.createUser({ username, fullName, password, role });
      setUsername('');
      setFullName('');
      setPassword('');
      load();
    } catch (e: any) {
      setError(e.message);
    }
  }

  async function toggleActive(u: UserDto) {
    setError(null);
    try {
      if (u.isActive) await authApi.disableUser(u.id);
      else await authApi.enableUser(u.id);
      load();
    } catch (e: any) {
      setError(e.message);
    }
  }

  async function resetPw(u: UserDto) {
    const pw = window.prompt(`Nhập mật khẩu mới cho ${u.username} (≥ 8 ký tự):`);
    if (!pw) return;
    setError(null);
    try {
      await authApi.resetPassword(u.id, pw);
      window.alert('Đã đặt lại mật khẩu và buộc đăng xuất phiên cũ.');
    } catch (e: any) {
      setError(e.message);
    }
  }

  return (
    <div>
      <div className="page-header"><h1>Quản lý tài khoản</h1></div>
      {error && <div className="alert alert-error">{error}</div>}

      <form className="card row" onSubmit={createUser}>
        <strong>Tạo tài khoản:</strong>
        <input value={username} onChange={(e) => setUsername(e.target.value)} placeholder="username" required />
        <input value={fullName} onChange={(e) => setFullName(e.target.value)} placeholder="Họ tên" required />
        <input type="password" value={password} onChange={(e) => setPassword(e.target.value)} placeholder="Mật khẩu (≥8 ký tự)" required />
        <select value={role} onChange={(e) => setRole(e.target.value as UserRole)}>
          <option value="Staff">Nhân viên</option>
          <option value="Admin">Quản trị</option>
        </select>
        <button className="btn btn-primary btn-sm">Tạo</button>
      </form>

      <div className="card">
        <table>
          <thead>
            <tr><th>Tên đăng nhập</th><th>Họ tên</th><th>Quyền</th><th>Trạng thái</th><th>Thao tác</th></tr>
          </thead>
          <tbody>
            {users.map((u) => (
              <tr key={u.id}>
                <td><b>{u.username}</b></td>
                <td>{u.fullName}</td>
                <td>{u.role === 'Admin' ? 'Quản trị' : 'Nhân viên'}</td>
                <td>
                  <span className={`badge ${u.isActive ? 'badge-empty' : 'badge-cancelled'}`}>
                    {u.isActive ? 'Hoạt động' : 'Đã khóa'}
                  </span>
                </td>
                <td>
                  <div className="row">
                    <button className="btn btn-sm" onClick={() => toggleActive(u)}>
                      {u.isActive ? 'Vô hiệu hóa' : 'Mở lại'}
                    </button>
                    <button className="btn btn-sm" onClick={() => resetPw(u)}>Đặt lại MK</button>
                  </div>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}
