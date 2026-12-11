import React, { useEffect, useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { billApi, type BillDto, type PaymentMethod } from '../../api/billApi';
import { formatVnd } from '../../api/http';
import { useAuth } from '../auth/AuthContext';

export function BillCheckoutPage() {
  const { id } = useParams<{ id: string }>();
  const { user } = useAuth();
  const navigate = useNavigate();

  const [bill, setBill] = useState<BillDto | null>(null);
  const [couponCode, setCouponCode] = useState('');
  const [adjAmount, setAdjAmount] = useState('');
  const [adjReason, setAdjReason] = useState('');
  const [method, setMethod] = useState<PaymentMethod>('Cash');
  const [cashReceived, setCashReceived] = useState('');
  const [change, setChange] = useState<number | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  async function load() {
    if (!id) return;
    try {
      setBill(await billApi.getBill(id));
    } catch (e: any) {
      setError(e.message);
    }
  }

  useEffect(() => {
    load();
  }, [id]);

  async function applyCoupon(e: React.FormEvent) {
    e.preventDefault();
    if (!bill) return;
    setError(null);
    try {
      setBill(await billApi.applyCoupon(bill.id, couponCode));
      setCouponCode('');
    } catch (e: any) {
      setError(e.message);
    }
  }

  async function removeCoupon() {
    if (!bill) return;
    setError(null);
    try {
      setBill(await billApi.removeCoupon(bill.id));
    } catch (e: any) {
      setError(e.message);
    }
  }

  async function applyAdjustment(e: React.FormEvent) {
    e.preventDefault();
    if (!bill) return;
    setError(null);
    try {
      setBill(await billApi.applyAdjustment(bill.id, Number(adjAmount), adjReason));
      setAdjAmount('');
      setAdjReason('');
    } catch (e: any) {
      setError(e.message);
    }
  }

  async function handlePay() {
    if (!bill || busy) return;
    setError(null);
    setBusy(true);
    try {
      const cash = method === 'Cash' && cashReceived.trim() !== '' ? Number(cashReceived) : null;
      const res = await billApi.pay(bill.id, method, cash, bill.version);
      setBill(res.bill);
      setChange(res.change);
    } catch (e: any) {
      setError(e.message);
    } finally {
      setBusy(false);
    }
  }

  async function handleCancel() {
    if (!bill || !window.confirm('Hủy thu tiền và mở khóa lại bàn?')) return;
    setError(null);
    try {
      await billApi.cancelCheckout(bill.id);
      navigate(`/sessions/${bill.sessionId}`);
    } catch (e: any) {
      setError(e.message);
    }
  }

  if (!bill) return <div>{error ? <div className="alert alert-error">{error}</div> : 'Đang tải...'}</div>;

  const cashNum = Number(cashReceived) || 0;
  const previewChange = method === 'Cash' && cashNum >= bill.total ? cashNum - bill.total : null;

  return (
    <div>
      <div className="page-header">
        <h1>Thu tiền — Bàn {bill.tableNumber}</h1>
        <button className="btn" onClick={() => navigate('/tables')}>← Sơ đồ bàn</button>
      </div>

      {error && <div className="alert alert-error">{error}</div>}
      {bill.status === 'Paid' && (
        <div className="alert alert-ok">
          Đã thu đủ {formatVnd(bill.total)} ({bill.payment?.method === 'Cash' ? 'Tiền mặt' : 'Chuyển khoản'}).
          {change !== null && ` Tiền thối lại khách: ${formatVnd(change)}.`}
        </div>
      )}

      <div className="grid grid-2">
        <div className="card">
          <h3 style={{ marginTop: 0 }}>Chi tiết hóa đơn</h3>
          <table>
            <thead>
              <tr>
                <th>Món</th>
                <th className="num">Đơn giá</th>
                <th className="num">SL</th>
                <th className="num">Thành tiền</th>
              </tr>
            </thead>
            <tbody>
              {bill.lines.map((l, idx) => (
                <tr key={idx}>
                  <td>
                    {l.productName} ({l.sizeName})
                    {l.toppings && <div className="muted">+ {l.toppings}</div>}
                  </td>
                  <td className="num">{formatVnd(l.unitPrice)}</td>
                  <td className="num">{l.quantity}</td>
                  <td className="num">{formatVnd(l.lineTotal)}</td>
                </tr>
              ))}
            </tbody>
          </table>

          <div style={{ marginTop: 14, display: 'flex', flexDirection: 'column', gap: 6 }}>
            <div className="space-between"><span>Tiền hàng:</span><strong>{formatVnd(bill.subtotal)}</strong></div>
            {bill.discountAmount > 0 && (
              <div className="space-between" style={{ color: 'var(--ok)' }}>
                <span>Mã giảm giá ({bill.couponCode}):</span>
                <span>−{formatVnd(bill.discountAmount)}</span>
              </div>
            )}
            {bill.adjustmentAmount > 0 && (
              <div className="space-between" style={{ color: 'var(--warn)' }}>
                <span>Giảm trừ ({bill.adjustmentReason}):</span>
                <span>−{formatVnd(bill.adjustmentAmount)}</span>
              </div>
            )}
            <div className="space-between" style={{ fontSize: 20, fontWeight: 700, borderTop: '1px solid var(--border)', paddingTop: 10 }}>
              <span>Tổng thanh toán:</span>
              <span>{formatVnd(bill.total)}</span>
            </div>
          </div>
        </div>

        {bill.status === 'Pending' && (
          <div>
            <div className="card">
              <h3 style={{ marginTop: 0 }}>Mã giảm giá</h3>
              {bill.couponCode ? (
                <div className="space-between">
                  <span>Đang áp mã: <b>{bill.couponCode}</b></span>
                  <button className="btn btn-sm" onClick={removeCoupon}>Gỡ mã</button>
                </div>
              ) : (
                <form className="row" onSubmit={applyCoupon}>
                  <input value={couponCode} onChange={(e) => setCouponCode(e.target.value)} placeholder="Vd: GIAM10" required />
                  <button className="btn btn-sm">Áp mã</button>
                </form>
              )}
            </div>

            {user?.role === 'Admin' && (
              <div className="card">
                <h3 style={{ marginTop: 0 }}>Giảm trừ hóa đơn (Quản trị)</h3>
                <form onSubmit={applyAdjustment}>
                  <div className="field">
                    <label>Số tiền giảm (VND)</label>
                    <input type="number" min={0} value={adjAmount} onChange={(e) => setAdjAmount(e.target.value)} required />
                  </div>
                  <div className="field">
                    <label>Lý do (bắt buộc)</label>
                    <input value={adjReason} onChange={(e) => setAdjReason(e.target.value)} placeholder="Vd: Ly cà phê bị đổ" required />
                  </div>
                  <button className="btn btn-warn btn-sm">Áp giảm trừ</button>
                </form>
              </div>
            )}

            <div className="card">
              <h3 style={{ marginTop: 0 }}>Thanh toán</h3>
              <div className="row" style={{ marginBottom: 12 }}>
                <button
                  type="button"
                  className={`btn ${method === 'Cash' ? 'btn-primary' : ''}`}
                  onClick={() => setMethod('Cash')}
                >
                  Tiền mặt
                </button>
                <button
                  type="button"
                  className={`btn ${method === 'BankTransfer' ? 'btn-primary' : ''}`}
                  onClick={() => setMethod('BankTransfer')}
                >
                  Chuyển khoản tại quầy
                </button>
              </div>

              {method === 'Cash' && (
                <div className="field">
                  <label>Tiền khách đưa (tùy chọn, để tính tiền thối)</label>
                  <input
                    type="number"
                    min={0}
                    value={cashReceived}
                    onChange={(e) => setCashReceived(e.target.value)}
                    placeholder={String(bill.total)}
                  />
                  {previewChange !== null && (
                    <div className="muted" style={{ color: 'var(--ok)', fontWeight: 600 }}>
                      Tiền thối lại: {formatVnd(previewChange)}
                    </div>
                  )}
                </div>
              )}

              <div className="row" style={{ marginTop: 14 }}>
                <button className="btn btn-ok" disabled={busy} onClick={handlePay}>
                  {busy ? 'Đang xử lý...' : `Xác nhận đã thu ${formatVnd(bill.total)}`}
                </button>
                <button className="btn btn-danger" onClick={handleCancel}>Hủy thu tiền</button>
              </div>
            </div>
          </div>
        )}
      </div>
    </div>
  );
}
