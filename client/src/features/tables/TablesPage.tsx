import React, { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { tableApi, type TableDto } from '../../api/tableApi';
import { formatTime, formatVnd } from '../../api/http';
import { useAuth } from '../auth/AuthContext';

export function TablesPage() {
  const { user } = useAuth();
  const navigate = useNavigate();
  const [tables, setTables] = useState<TableDto[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [newNum, setNewNum] = useState('');
  const [newArea, setNewArea] = useState('Tầng 1');

  async function load() {
    try {
      setTables(await tableApi.getTables());
    } catch (e: any) {
      setError(e.message);
    }
  }

  useEffect(() => {
    load();
    const timer = setInterval(load, 10000);
    return () => clearInterval(timer);
  }, []);

  async function handleOpen(tableId: string) {
    setError(null);
    try {
      const { sessionId } = await tableApi.openSession(tableId);
      navigate(`/sessions/${sessionId}`);
    } catch (e: any) {
      setError(e.message);
    }
  }

  async function handleAddTable(e: React.FormEvent) {
    e.preventDefault();
    setError(null);
    try {
      await tableApi.createTable(newNum, newArea);
      setNewNum('');
      load();
    } catch (e: any) {
      setError(e.message);
    }
  }

  async function toggleLock(t: TableDto) {
    setError(null);
    try {
      if (t.status === 'Locked') await tableApi.unlockTable(t.id);
      else await tableApi.lockTable(t.id);
      load();
    } catch (e: any) {
      setError(e.message);
    }
  }

  const overdue = tables.filter((t) => t.session?.isOverdue);
  const areas = Array.from(new Set(tables.map((t) => t.area)));

  return (
    <div>
      <div className="page-header">
        <h1>Sơ đồ bàn</h1>
        <button className="btn" onClick={load}>Làm mới</button>
      </div>

      {error && <div className="alert alert-error">{error}</div>}
      {overdue.length > 0 && (
        <div className="alert alert-warn">
          Cảnh báo cuối ngày: {overdue.length} bàn có phiên mở quá lâu ({overdue.map((t) => t.number).join(', ')}).
        </div>
      )}

      {user?.role === 'Admin' && (
        <form className="card row" onSubmit={handleAddTable}>
          <strong>Thêm bàn mới:</strong>
          <input value={newNum} onChange={(e) => setNewNum(e.target.value)} placeholder="Số bàn (vd: B07)" required />
          <input value={newArea} onChange={(e) => setNewArea(e.target.value)} placeholder="Khu vực" required />
          <button className="btn btn-primary btn-sm">Thêm bàn</button>
        </form>
      )}

      {areas.map((area) => (
        <div key={area} style={{ marginBottom: 22 }}>
          <h3 style={{ marginBottom: 10 }}>{area}</h3>
          <div className="grid grid-tables">
            {tables
              .filter((t) => t.area === area)
              .map((t) => (
                <div
                  key={t.id}
                  className={`table-card ${t.status === 'Serving' ? 'serving' : ''} ${t.status === 'Locked' ? 'locked' : ''}`}
                >
                  <div className="space-between">
                    <strong style={{ fontSize: 18 }}>Bàn {t.number}</strong>
                    <span className={`badge badge-${t.status.toLowerCase()}`}>
                      {t.status === 'Empty' ? 'Trống' : t.status === 'Serving' ? 'Đang phục vụ' : 'Tạm khóa'}
                    </span>
                  </div>

                  {t.session ? (
                    <>
                      <div className="muted">
                        Mở lúc {formatTime(t.session.openedAt)} · {t.session.orderCount} đơn
                        {t.session.status === 'Locked' && ' · Đang thu tiền'}
                      </div>
                      <div style={{ fontWeight: 700, fontSize: 16 }}>
                        Tạm tính: {formatVnd(t.session.subtotal)}
                      </div>
                      {t.session.runningOrderCount > 0 && (
                        <div className="muted" style={{ color: '#b45309' }}>
                          {t.session.runningOrderCount} đơn chưa hoàn tất
                        </div>
                      )}
                      <button
                        className="btn btn-primary btn-sm"
                        onClick={() => navigate(`/sessions/${t.session!.id}`)}
                      >
                        Mở chi tiết phiên
                      </button>
                    </>
                  ) : (
                    <>
                      <div className="muted">Sẵn sàng đón khách</div>
                      <div className="row">
                        {t.status === 'Empty' && (
                          <button className="btn btn-ok btn-sm" onClick={() => handleOpen(t.id)}>
                            Mở bàn
                          </button>
                        )}
                        {user?.role === 'Admin' && t.status !== 'Serving' && (
                          <button className="btn btn-sm" onClick={() => toggleLock(t)}>
                            {t.status === 'Locked' ? 'Mở khóa' : 'Tạm khóa'}
                          </button>
                        )}
                      </div>
                    </>
                  )}
                </div>
              ))}
          </div>
        </div>
      ))}
    </div>
  );
}
