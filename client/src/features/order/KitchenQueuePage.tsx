import React, { useEffect, useState } from 'react';
import { orderApi, type OrderDto } from '../../api/orderApi';
import { formatTime } from '../../api/http';
import { useAuth } from '../auth/AuthContext';

export function KitchenQueuePage() {
  const { user } = useAuth();
  const [orders, setOrders] = useState<OrderDto[]>([]);
  const [error, setError] = useState<string | null>(null);

  async function load() {
    try {
      setOrders(await orderApi.getQueue('Preparing,Ready'));
    } catch (e: any) {
      setError(e.message);
    }
  }

  useEffect(() => {
    load();
    const timer = setInterval(load, 10000);
    return () => clearInterval(timer);
  }, []);

  async function act(o: OrderDto, type: 'ready' | 'complete' | 'cancel') {
    setError(null);
    try {
      if (type === 'ready') await orderApi.markReady(o.id, o.version);
      else if (type === 'complete') await orderApi.complete(o.id, o.version);
      else {
        const reason = window.prompt('Nhập lý do hủy đơn (3–200 ký tự):');
        if (!reason) return;
        await orderApi.cancel(o.id, reason, o.version);
      }
      load();
    } catch (e: any) {
      setError(e.message);
    }
  }

  const preparing = orders.filter((o) => o.state === 'Preparing');
  const ready = orders.filter((o) => o.state === 'Ready');

  return (
    <div>
      <div className="page-header">
        <h1>Hàng đợi pha chế</h1>
        <button className="btn" onClick={load}>Làm mới</button>
      </div>

      {error && <div className="alert alert-error">{error}</div>}

      <div className="grid grid-2">
        <div>
          <h3>Đang pha chế ({preparing.length})</h3>
          {preparing.length === 0 && <div className="card muted">Không có đơn đang chờ pha chế.</div>}
          {preparing.map((o) => (
            <div className="card" key={o.id}>
              <div className="space-between" style={{ marginBottom: 8 }}>
                <strong>Bàn {o.tableNumber}</strong>
                <span className="muted">{formatTime(o.createdAt)} · {o.createdBy}</span>
              </div>
              {o.note && <div className="alert alert-warn" style={{ padding: '6px 10px' }}>Ghi chú: {o.note}</div>}
              <ul style={{ margin: '6px 0 12px', paddingLeft: 18 }}>
                {o.items.map((i) => (
                  <li key={i.id}>
                    <b>{i.quantity}× {i.productName}</b> ({i.sizeName}, {i.sugarLevel}% đường, đá {i.iceLevel})
                    {i.toppings.length > 0 && ` + ${i.toppings.map((t) => t.name).join(', ')}`}
                  </li>
                ))}
              </ul>
              <div className="row">
                <button className="btn btn-primary btn-sm" onClick={() => act(o, 'ready')}>Pha xong (Sẵn sàng)</button>
                <button className="btn btn-danger btn-sm" onClick={() => act(o, 'cancel')}>Hủy</button>
              </div>
            </div>
          ))}
        </div>

        <div>
          <h3>Sẵn sàng mang ra bàn ({ready.length})</h3>
          {ready.length === 0 && <div className="card muted">Không có đơn chờ mang ra.</div>}
          {ready.map((o) => (
            <div className="card" key={o.id}>
              <div className="space-between" style={{ marginBottom: 8 }}>
                <strong>Bàn {o.tableNumber}</strong>
                <span className="muted">{formatTime(o.createdAt)}</span>
              </div>
              <ul style={{ margin: '6px 0 12px', paddingLeft: 18 }}>
                {o.items.map((i) => (
                  <li key={i.id}><b>{i.quantity}× {i.productName}</b> ({i.sizeName})</li>
                ))}
              </ul>
              <div className="row">
                <button className="btn btn-ok btn-sm" onClick={() => act(o, 'complete')}>Đã mang ra bàn</button>
                {user?.role === 'Admin' && (
                  <button className="btn btn-danger btn-sm" onClick={() => act(o, 'cancel')}>Hủy (Admin)</button>
                )}
              </div>
            </div>
          ))}
        </div>
      </div>
    </div>
  );
}
