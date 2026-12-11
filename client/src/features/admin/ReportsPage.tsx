import React, { useEffect, useState } from 'react';
import {
  billApi,
  type CancellationReportDto,
  type LowStockDto,
  type RevenueReportDto,
  type TopProductDto,
} from '../../api/billApi';
import { formatDateTime, formatVnd } from '../../api/http';

export function ReportsPage() {
  const today = new Date().toISOString().slice(0, 10);
  const [from, setFrom] = useState(today);
  const [to, setTo] = useState(today);
  const [rev, setRev] = useState<RevenueReportDto | null>(null);
  const [top, setTop] = useState<TopProductDto[]>([]);
  const [cancel, setCancel] = useState<CancellationReportDto | null>(null);
  const [lowStock, setLowStock] = useState<LowStockDto[]>([]);
  const [error, setError] = useState<string | null>(null);

  async function load() {
    setError(null);
    try {
      const [r, t, c, l] = await Promise.all([
        billApi.getRevenue(from, to),
        billApi.getTopProducts(from, to),
        billApi.getCancellations(from, to),
        billApi.getLowStock(),
      ]);
      setRev(r);
      setTop(t);
      setCancel(c);
      setLowStock(l);
    } catch (e: any) {
      setError(e.message);
    }
  }

  useEffect(() => {
    load();
  }, []);

  return (
    <div>
      <div className="page-header">
        <h1>Báo cáo doanh thu &amp; vận hành</h1>
        <div className="row">
          <input type="date" value={from} onChange={(e) => setFrom(e.target.value)} />
          <span>→</span>
          <input type="date" value={to} onChange={(e) => setTo(e.target.value)} />
          <button className="btn btn-primary btn-sm" onClick={load}>Xem báo cáo</button>
        </div>
      </div>

      {error && <div className="alert alert-error">{error}</div>}

      {rev && (
        <div className="grid grid-4" style={{ marginBottom: 16 }}>
          <div className="card">
            <div className="muted">Doanh thu thực thu</div>
            <div style={{ fontSize: 22, fontWeight: 700 }}>{formatVnd(rev.totalRevenue)}</div>
            <div className="muted">{rev.billCount} hóa đơn đã thu</div>
          </div>
          <div className="card">
            <div className="muted">Tiền mặt / Chuyển khoản</div>
            <div style={{ fontWeight: 600 }}>TM: {formatVnd(rev.byMethod.Cash ?? 0)}</div>
            <div style={{ fontWeight: 600 }}>CK: {formatVnd(rev.byMethod.BankTransfer ?? 0)}</div>
          </div>
          <div className="card">
            <div className="muted">Tổng giảm giá + giảm trừ</div>
            <div style={{ fontSize: 18, fontWeight: 700 }}>{formatVnd(rev.totalDiscount + rev.totalAdjustment)}</div>
            <div className="muted">Mã: {formatVnd(rev.totalDiscount)} · Giảm trừ: {formatVnd(rev.totalAdjustment)}</div>
          </div>
          <div className="card">
            <div className="muted">Tỷ lệ hủy đơn</div>
            <div style={{ fontSize: 22, fontWeight: 700 }}>{cancel?.cancellationRate ?? 0}%</div>
            <div className="muted">{cancel?.cancelledOrders ?? 0} / {cancel?.totalOrders ?? 0} đơn</div>
          </div>
        </div>
      )}

      <div className="grid grid-2">
        <div className="card">
          <h3 style={{ marginTop: 0 }}>Món bán chạy</h3>
          {top.length === 0 ? (
            <div className="muted">Chưa có dữ liệu đơn hoàn tất trong khoảng này.</div>
          ) : (
            <table>
              <thead>
                <tr><th>Món</th><th className="num">SL</th><th className="num">Doanh thu</th></tr>
              </thead>
              <tbody>
                {top.map((p) => (
                  <tr key={p.productId}>
                    <td>{p.productName}</td>
                    <td className="num">{p.quantity}</td>
                    <td className="num">{formatVnd(p.revenue)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </div>

        <div className="card">
          <h3 style={{ marginTop: 0 }}>Tồn kho thấp</h3>
          {lowStock.length === 0 ? (
            <div className="muted">Không có sản phẩm đóng gói dưới ngưỡng.</div>
          ) : (
            <table>
              <thead>
                <tr><th>Sản phẩm</th><th className="num">Hiện có</th><th className="num">Ngưỡng</th></tr>
              </thead>
              <tbody>
                {lowStock.map((s) => (
                  <tr key={s.productId}>
                    <td>{s.productName}</td>
                    <td className="num" style={{ color: 'var(--danger)', fontWeight: 700 }}>{s.stockQuantity}</td>
                    <td className="num">{s.threshold}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </div>
      </div>

      {cancel && cancel.reasons.length > 0 && (
        <div className="card">
          <h3 style={{ marginTop: 0 }}>Chi tiết đơn hủy</h3>
          <table>
            <thead>
              <tr><th>Thời gian</th><th>Bàn</th><th>Người hủy</th><th>Lý do</th></tr>
            </thead>
            <tbody>
              {cancel.reasons.map((r) => (
                <tr key={r.orderId}>
                  <td>{formatDateTime(r.cancelledAt)}</td>
                  <td>Bàn {r.tableNumber}</td>
                  <td>{r.cancelledBy ?? '—'}</td>
                  <td>{r.reason}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}
