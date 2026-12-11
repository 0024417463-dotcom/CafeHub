import React, { useEffect, useState } from 'react';
import { billApi, type AuditLogDto, type SettingDto } from '../../api/billApi';
import { formatDateTime } from '../../api/http';

export function SettingsAuditPage() {
  const [settings, setSettings] = useState<SettingDto[]>([]);
  const [logs, setLogs] = useState<AuditLogDto[]>([]);
  const [error, setError] = useState<string | null>(null);

  async function load() {
    try {
      const [s, l] = await Promise.all([billApi.getSettings(), billApi.getAuditLogs(1)]);
      setSettings(s);
      setLogs(l.items);
    } catch (e: any) {
      setError(e.message);
    }
  }

  useEffect(() => {
    load();
  }, []);

  async function editSetting(s: SettingDto) {
    const next = window.prompt(`Nhập giá trị mới cho ${s.key} (${s.description}):`, s.value);
    if (next === null) return;
    setError(null);
    try {
      await billApi.updateSetting(s.key, next);
      load();
    } catch (e: any) {
      setError(e.message);
    }
  }

  return (
    <div>
      <div className="page-header"><h1>Cấu hình hệ thống &amp; Nhật ký</h1></div>
      {error && <div className="alert alert-error">{error}</div>}

      <div className="card">
        <h3 style={{ marginTop: 0 }}>Cấu hình hệ thống</h3>
        <table>
          <thead>
            <tr><th>Khóa</th><th>Mô tả</th><th>Giá trị</th><th></th></tr>
          </thead>
          <tbody>
            {settings.map((s) => (
              <tr key={s.key}>
                <td><code>{s.key}</code></td>
                <td>{s.description}</td>
                <td><b>{s.value}</b></td>
                <td><button className="btn btn-sm" onClick={() => editSetting(s)}>Sửa</button></td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      <div className="card">
        <h3 style={{ marginTop: 0 }}>Nhật ký hệ thống (30 thao tác gần nhất — chỉ đọc)</h3>
        <table>
          <thead>
            <tr><th>Thời gian</th><th>Người dùng</th><th>Hành động</th><th>Đối tượng</th><th>Lý do / Chi tiết</th></tr>
          </thead>
          <tbody>
            {logs.map((l) => (
              <tr key={l.id}>
                <td>{formatDateTime(l.createdAt)}</td>
                <td>{l.username ?? '—'}</td>
                <td><code>{l.action}</code></td>
                <td>{l.entityName}</td>
                <td className="muted">{l.reason ?? l.afterValue ?? '—'}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}
