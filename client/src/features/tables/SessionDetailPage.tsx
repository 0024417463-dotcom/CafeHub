import React, { useEffect, useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { tableApi, type SessionDto, type TableDto } from '../../api/tableApi';
import { orderApi, type OrderDto } from '../../api/orderApi';
import { billApi } from '../../api/billApi';
import { formatTime, formatVnd } from '../../api/http';
import { useAuth } from '../auth/AuthContext';

export function SessionDetailPage() {
  const { id } = useParams<{ id: string }>();
  const { user } = useAuth();
  const navigate = useNavigate();

  const [session, setSession] = useState<SessionDto | null>(null);
  const [tables, setTables] = useState<TableDto[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [targetTableId, setTargetTableId] = useState('');
  const [targetSessionId, setTargetSessionId] = useState('');

  async function load() {
    if (!id) return;
    try {
      const [s, t] = await Promise.all([tableApi.getSession(id), tableApi.getTables()]);
      setSession(s);
      setTables(t);
    } catch (e: any) {
      setError(e.message);
    }
  }

  useEffect(() => {
    load();
  }, [id]);

  async function actOrder(order: OrderDto, action: 'ready' | 'complete' | 'cancel') {
    setError(null);
    try {
      if (action === 'ready') await orderApi.markReady(order.id, order.version);
      else if (action === 'complete') await orderApi.complete(order.id, order.version);
      else {
        const reason = window.prompt('Nhập lý do hủy đơn (3–200 ký tự):');
        if (!reason) return;
        await orderApi.cancel(order.id, reason, order.version);
      }
      load();
    } catch (e: any) {
      setError(e.message);
    }
  }

  async function handleCheckout() {
    if (!session) return;
    setError(null);
    try {
      if (session.pendingBillId) {
        navigate(`/bills/${session.pendingBillId}`);
        return;
      }
      const bill = await billApi.startCheckout(session.id);
      navigate(`/bills/${bill.id}`);
    } catch (e: any) {
      setError(e.message);
    }
  }

  async function handleCloseEmpty() {
    if (!session || !window.confirm('Đóng phiên này không cần thanh toán?')) return;
    setError(null);
    try {
      await tableApi.closeWithoutPayment(session.id);
      navigate('/tables');
    } catch (e: any) {
      setError(e.message);
    }
  }

  async function handleTransfer() {
    if (!session || !targetTableId) return;
    setError(null);
    try {
      await tableApi.transfer(session.id, targetTableId);
      setTargetTableId('');
      load();
    } catch (e: any) {
      setError(e.message);
    }
  }

  async function handleMerge() {
    if (!session || !targetSessionId || !window.confirm('Gộp toàn bộ đơn của bàn này sang bàn đã chọn?')) return;
    setError(null);
    try {
      await tableApi.merge(session.id, targetSessionId);
      navigate(`/sessions/${targetSessionId}`);
    } catch (e: any) {
      setError(e.message);
    }
  }

  if (!session) return <div>{error ? <div className="alert alert-error">{error}</div> : 'Đang tải...'}</div>;

  const emptyTables = tables.filter((t) => t.status === 'Empty');
  const otherOpenSessions = tables.filter((t) => t.session && t.session.id !== session.id && t.session.status === 'Open');

  return (
    <div>
      <div className="page-header">
        <div>
          <h1>Bàn {session.tableNumber} ({session.area})</h1>
          <div className="muted">
            Mở lúc {formatTime(session.openedAt)} bởi {session.openedBy} · Trạng thái: <b>{session.status}</b>
          </div>
        </div>
        <div className="row">
          <button className="btn" onClick={() => navigate('/tables')}>← Sơ đồ bàn</button>
          {session.status === 'Open' && (
            <button className="btn btn-primary" onClick={() => navigate(`/sessions/${session.id}/order`)}>
              + Gọi món
            </button>
          )}
          {session.status !== 'Closed' && (
            <button className="btn btn-ok" onClick={handleCheckout}>
              {session.pendingBillId ? 'Tiếp tục thu tiền' : `Thu tiền (${formatVnd(session.subtotal)})`}
            </button>
          )}
          {session.status === 'Open' && session.orders.every((o) => o.state === 'Cancelled') && (
            <button className="btn btn-danger" onClick={handleCloseEmpty}>Đóng phiên rỗng</button>
          )}
        </div>
      </div>

      {error && <div className="alert alert-error">{error}</div>}

      {session.status === 'Open' && (
        <div className="card row">
          <div className="row">
            <select value={targetTableId} onChange={(e) => setTargetTableId(e.target.value)}>
              <option value="">-- Chuyển sang bàn trống --</option>
              {emptyTables.map((t) => (
                <option key={t.id} value={t.id}>Bàn {t.number} ({t.area})</option>
              ))}
            </select>
            <button className="btn btn-sm" disabled={!targetTableId} onClick={handleTransfer}>Chuyển bàn</button>
          </div>
          <div className="row">
            <select value={targetSessionId} onChange={(e) => setTargetSessionId(e.target.value)}>
              <option value="">-- Gộp vào bàn đang mở --</option>
              {otherOpenSessions.map((t) => (
                <option key={t.session!.id} value={t.session!.id}>Bàn {t.number} ({t.area})</option>
              ))}
            </select>
            <button className="btn btn-sm" disabled={!targetSessionId} onClick={handleMerge}>Gộp bàn</button>
          </div>
        </div>
      )}

      {session.orders.length === 0 ? (
        <div className="card muted">Chưa có đơn nào. Bấm "+ Gọi món" để nhập đơn cho khách.</div>
      ) : (
        session.orders.map((o, idx) => (
          <div className="card" key={o.id}>
            <div className="space-between" style={{ marginBottom: 8 }}>
              <div>
                <strong>Đơn #{idx + 1}</strong> · {formatTime(o.createdAt)} · {o.createdBy}
                {o.note && <span className="muted"> · Ghi chú: {o.note}</span>}
              </div>
              <div className="row">
                <span className={`badge badge-${o.state.toLowerCase()}`}>{o.state}</span>
                <strong>{formatVnd(o.total)}</strong>
              </div>
            </div>

            <table>
              <thead>
                <tr>
                  <th>Món</th>
                  <th>Size / Đường / Đá</th>
                  <th>Topping</th>
                  <th className="num">SL</th>
                  <th className="num">Thành tiền</th>
                </tr>
              </thead>
              <tbody>
                {o.items.map((item) => (
                  <tr key={item.id}>
                    <td>{item.productName}</td>
                    <td>{item.sizeName} · Đường {item.sugarLevel}% · Đá {item.iceLevel}</td>
                    <td>{item.toppings.map((t) => t.name).join(', ') || '—'}</td>
                    <td className="num">{item.quantity}</td>
                    <td className="num">{formatVnd(item.lineTotal)}</td>
                  </tr>
                ))}
              </tbody>
            </table>

            {o.cancelReason && (
              <div className="muted" style={{ marginTop: 8, color: '#b71c1c' }}>
                Lý do hủy: {o.cancelReason}
              </div>
            )}

            <div className="row" style={{ marginTop: 10 }}>
              {o.state === 'Preparing' && (
                <>
                  <button className="btn btn-primary btn-sm" onClick={() => actOrder(o, 'ready')}>
                    Đánh dấu Sẵn sàng
                  </button>
                  <button className="btn btn-danger btn-sm" onClick={() => actOrder(o, 'cancel')}>
                    Hủy đơn
                  </button>
                </>
              )}
              {o.state === 'Ready' && (
                <>
                  <button className="btn btn-ok btn-sm" onClick={() => actOrder(o, 'complete')}>
                    Đã mang ra bàn (Hoàn tất)
                  </button>
                  {user?.role === 'Admin' && (
                    <button className="btn btn-danger btn-sm" onClick={() => actOrder(o, 'cancel')}>
                      Hủy (Admin)
                    </button>
                  )}
                </>
              )}
            </div>
          </div>
        ))
      )}
    </div>
  );
}
