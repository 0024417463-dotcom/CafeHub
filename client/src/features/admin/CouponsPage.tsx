import React, { useEffect, useState } from 'react';
import { billApi, type CouponDto, type DiscountType } from '../../api/billApi';
import { formatVnd } from '../../api/http';

export function CouponsPage() {
  const [coupons, setCoupons] = useState<CouponDto[]>([]);
  const [code, setCode] = useState('');
  const [type, setType] = useState<DiscountType>('Percentage');
  const [value, setValue] = useState('10');
  const [maxDiscount, setMaxDiscount] = useState('20000');
  const [minOrder, setMinOrder] = useState('50000');
  const [totalUses, setTotalUses] = useState('50');
  const [error, setError] = useState<string | null>(null);

  async function load() {
    try {
      setCoupons(await billApi.getCoupons());
    } catch (e: any) {
      setError(e.message);
    }
  }

  useEffect(() => {
    load();
  }, []);

  async function create(e: React.FormEvent) {
    e.preventDefault();
    setError(null);
    try {
      await billApi.createCoupon({
        code,
        type,
        value: Number(value),
        maxDiscount: maxDiscount ? Number(maxDiscount) : null,
        minOrderAmount: Number(minOrder) || 0,
        validFrom: null,
        validTo: null,
        totalUses: Number(totalUses),
      });
      setCode('');
      load();
    } catch (e: any) {
      setError(e.message);
    }
  }

  async function toggle(c: CouponDto) {
    setError(null);
    try {
      await billApi.setCouponActive(c.id, !c.isActive);
      load();
    } catch (e: any) {
      setError(e.message);
    }
  }

  return (
    <div>
      <div className="page-header"><h1>Mã giảm giá</h1></div>
      {error && <div className="alert alert-error">{error}</div>}

      <form className="card row" onSubmit={create}>
        <input value={code} onChange={(e) => setCode(e.target.value)} placeholder="Mã (vd: CAFE20)" required />
        <select value={type} onChange={(e) => setType(e.target.value as DiscountType)}>
          <option value="Percentage">Phần trăm (%)</option>
          <option value="FixedAmount">Số tiền (VND)</option>
        </select>
        <input type="number" value={value} onChange={(e) => setValue(e.target.value)} style={{ width: 90 }} placeholder="Giá trị" required />
        <input type="number" value={maxDiscount} onChange={(e) => setMaxDiscount(e.target.value)} style={{ width: 110 }} placeholder="Giảm tối đa" />
        <input type="number" value={minOrder} onChange={(e) => setMinOrder(e.target.value)} style={{ width: 110 }} placeholder="Đơn tối thiểu" />
        <input type="number" value={totalUses} onChange={(e) => setTotalUses(e.target.value)} style={{ width: 80 }} placeholder="Lượt" required />
        <button className="btn btn-primary btn-sm">Tạo mã</button>
      </form>

      <div className="card">
        <table>
          <thead>
            <tr><th>Mã</th><th>Giá trị</th><th>Đơn tối thiểu</th><th>Lượt còn</th><th>Trạng thái</th><th>Thao tác</th></tr>
          </thead>
          <tbody>
            {coupons.map((c) => (
              <tr key={c.id}>
                <td><b>{c.code}</b></td>
                <td>
                  {c.type === 'Percentage' ? `${c.value}%` : formatVnd(c.value)}
                  {c.maxDiscount ? ` (tối đa ${formatVnd(c.maxDiscount)})` : ''}
                </td>
                <td>{formatVnd(c.minOrderAmount)}</td>
                <td>{c.remainingUses} / {c.totalUses}</td>
                <td>
                  <span className={`badge ${c.isActive ? 'badge-empty' : 'badge-cancelled'}`}>
                    {c.isActive ? 'Đang bật' : 'Đã tắt'}
                  </span>
                </td>
                <td>
                  <button className="btn btn-sm" onClick={() => toggle(c)}>
                    {c.isActive ? 'Tắt' : 'Bật'}
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}
