import React, { useEffect, useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { menuApi, type MenuCategoryDto, type ProductDto } from '../../api/menuApi';
import { orderApi, type IceLevel } from '../../api/orderApi';
import { formatVnd } from '../../api/http';

interface CartItem {
  key: string;
  product: ProductDto;
  sizeId: string;
  sizeName: string;
  basePrice: number;
  toppingIds: string[];
  toppingNames: string[];
  toppingTotal: number;
  quantity: number;
  sugarLevel: number;
  iceLevel: IceLevel;
}

export function OrderCounterPage() {
  const { id: sessionId } = useParams<{ id: string }>();
  const navigate = useNavigate();

  const [menu, setMenu] = useState<MenuCategoryDto[]>([]);
  const [selected, setSelected] = useState<ProductDto | null>(null);
  const [sizeId, setSizeId] = useState('');
  const [toppingIds, setToppingIds] = useState<string[]>([]);
  const [sugar, setSugar] = useState(100);
  const [ice, setIce] = useState<IceLevel>('Normal');
  const [qty, setQty] = useState(1);

  const [cart, setCart] = useState<CartItem[]>([]);
  const [note, setNote] = useState('');
  const [idempotencyKey, setIdempotencyKey] = useState(() => crypto.randomUUID());
  const [sending, setSending] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    menuApi.getCounterMenu().then(setMenu).catch((e) => setError(e.message));
  }, []);

  function openPicker(p: ProductDto) {
    if (p.status !== 'Active') return;
    setSelected(p);
    setSizeId(p.sizes[0]?.id ?? '');
    setToppingIds([]);
    setSugar(100);
    setIce('Normal');
    setQty(1);
  }

  function addToCart() {
    if (!selected) return;
    const size = selected.sizes.find((s) => s.id === sizeId);
    if (!size) return;
    const chosenToppings = selected.toppings.filter((t) => toppingIds.includes(t.id));
    setCart((prev) => [
      ...prev,
      {
        key: crypto.randomUUID(),
        product: selected,
        sizeId: size.id,
        sizeName: size.name,
        basePrice: size.price,
        toppingIds: chosenToppings.map((t) => t.id),
        toppingNames: chosenToppings.map((t) => t.name),
        toppingTotal: chosenToppings.reduce((sum, t) => sum + t.price, 0),
        quantity: qty,
        sugarLevel: sugar,
        iceLevel: ice,
      },
    ]);
    setSelected(null);
  }

  async function submitOrder() {
    if (!sessionId || cart.length === 0 || sending) return;
    setError(null);
    setSending(true);
    try {
      await orderApi.createOrder(
        sessionId,
        idempotencyKey,
        note.trim() || null,
        cart.map((c) => ({
          productId: c.product.id,
          productSizeId: c.sizeId,
          quantity: c.quantity,
          toppingIds: c.toppingIds,
          sugarLevel: c.sugarLevel,
          iceLevel: c.iceLevel,
        }))
      );
      setIdempotencyKey(crypto.randomUUID());
      navigate(`/sessions/${sessionId}`);
    } catch (e: any) {
      setError(e.message);
      setSending(false);
    }
  }

  const cartTotal = cart.reduce((sum, c) => sum + (c.basePrice + c.toppingTotal) * c.quantity, 0);

  return (
    <div>
      <div className="page-header">
        <h1>Nhập đơn tại quầy</h1>
        <button className="btn" onClick={() => navigate(`/sessions/${sessionId}`)}>← Quay lại phiên bàn</button>
      </div>

      {error && <div className="alert alert-error">{error}</div>}

      <div className="counter-layout">
        <div>
          {menu.map((cat) => (
            <div key={cat.id} style={{ marginBottom: 18 }}>
              <h3 style={{ marginTop: 0, marginBottom: 10 }}>{cat.name}</h3>
              <div className="grid grid-menu">
                {cat.products.map((p) => {
                  const disabled = p.status !== 'Active' || (p.trackStock && (p.stockQuantity ?? 0) <= 0);
                  const minPrice = p.sizes[0]?.price ?? 0;
                  return (
                    <button
                      key={p.id}
                      type="button"
                      className="card"
                      disabled={disabled}
                      onClick={() => openPicker(p)}
                      style={{
                        textAlign: 'left',
                        cursor: disabled ? 'not-allowed' : 'pointer',
                        opacity: disabled ? 0.5 : 1,
                        marginBottom: 0,
                      }}
                    >
                      <div className="space-between">
                        <strong>{p.name}</strong>
                        {p.status === 'OutOfStock' && <span className="badge badge-cancelled">Tạm hết</span>}
                      </div>
                      <div className="muted" style={{ marginTop: 4 }}>
                        Từ {formatVnd(minPrice)}
                        {p.trackStock && ` · Kho: ${p.stockQuantity ?? 0}`}
                      </div>
                    </button>
                  );
                })}
              </div>
            </div>
          ))}
        </div>

        <div className="card" style={{ position: 'sticky', top: 16 }}>
          <h3 style={{ marginTop: 0 }}>Giỏ đơn ({cart.length} dòng)</h3>
          {cart.length === 0 ? (
            <div className="muted">Chọn món ở danh sách bên trái.</div>
          ) : (
            <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
              {cart.map((c) => (
                <div key={c.key} style={{ borderBottom: '1px solid var(--border)', paddingBottom: 8 }}>
                  <div className="space-between">
                    <strong>{c.product.name} ({c.sizeName}) × {c.quantity}</strong>
                    <button
                      className="btn btn-sm"
                      onClick={() => setCart((prev) => prev.filter((x) => x.key !== c.key))}
                    >
                      ✕
                    </button>
                  </div>
                  <div className="muted">
                    Đường {c.sugarLevel}% · Đá {c.iceLevel}
                    {c.toppingNames.length > 0 && ` · + ${c.toppingNames.join(', ')}`}
                  </div>
                  <div style={{ fontWeight: 600, marginTop: 2 }}>
                    {formatVnd((c.basePrice + c.toppingTotal) * c.quantity)}
                  </div>
                </div>
              ))}
            </div>
          )}

          <div className="field" style={{ marginTop: 14 }}>
            <label>Ghi chú đơn</label>
            <input value={note} onChange={(e) => setNote(e.target.value)} placeholder="Vd: Mang ra cùng lúc" maxLength={200} />
          </div>

          <div className="space-between" style={{ fontSize: 17, fontWeight: 700, marginBottom: 12 }}>
            <span>Tạm tính:</span>
            <span>{formatVnd(cartTotal)}</span>
          </div>

          <button
            className="btn btn-primary"
            style={{ width: '100%' }}
            disabled={cart.length === 0 || sending}
            onClick={submitOrder}
          >
            {sending ? 'Đang gửi đơn...' : 'Gửi đơn pha chế'}
          </button>
        </div>
      </div>

      {selected && (
        <div
          style={{
            position: 'fixed', inset: 0, background: 'rgba(0,0,0,0.45)',
            display: 'flex', alignItems: 'center', justifyContent: 'center', padding: 16, zIndex: 50,
          }}
        >
          <div className="card" style={{ width: '100%', maxWidth: 440, margin: 0 }}>
            <h3 style={{ marginTop: 0 }}>{selected.name}</h3>
            <div className="field">
              <label>Kích cỡ</label>
              <div className="row">
                {selected.sizes.map((s) => (
                  <button
                    key={s.id}
                    type="button"
                    className={`btn btn-sm ${sizeId === s.id ? 'btn-primary' : ''}`}
                    onClick={() => setSizeId(s.id)}
                  >
                    {s.name} ({formatVnd(s.price)})
                  </button>
                ))}
              </div>
            </div>

            {selected.toppings.length > 0 && (
              <div className="field">
                <label>Topping (tối đa 5)</label>
                <div className="row">
                  {selected.toppings.map((t) => {
                    const checked = toppingIds.includes(t.id);
                    return (
                      <button
                        key={t.id}
                        type="button"
                        className={`btn btn-sm ${checked ? 'btn-primary' : ''}`}
                        onClick={() =>
                          setToppingIds((prev) =>
                            checked ? prev.filter((x) => x !== t.id) : prev.length < 5 ? [...prev, t.id] : prev
                          )
                        }
                      >
                        {t.name} (+{formatVnd(t.price)})
                      </button>
                    );
                  })}
                </div>
              </div>
            )}

            <div className="row">
              <div className="field" style={{ flex: 1 }}>
                <label>Đường (%)</label>
                <select value={sugar} onChange={(e) => setSugar(Number(e.target.value))}>
                  {[0, 30, 50, 70, 100].map((v) => <option key={v} value={v}>{v}%</option>)}
                </select>
              </div>
              <div className="field" style={{ flex: 1 }}>
                <label>Đá</label>
                <select value={ice} onChange={(e) => setIce(e.target.value as IceLevel)}>
                  <option value="None">Không đá</option>
                  <option value="Less">Ít đá</option>
                  <option value="Normal">Bình thường</option>
                  <option value="Extra">Nhiều đá</option>
                </select>
              </div>
              <div className="field" style={{ width: 80 }}>
                <label>Số lượng</label>
                <input
                  type="number"
                  min={1}
                  max={99}
                  value={qty}
                  onChange={(e) => setQty(Math.max(1, Math.min(99, Number(e.target.value) || 1)))}
                />
              </div>
            </div>

            <div className="row" style={{ justifyContent: 'flex-end', marginTop: 12 }}>
              <button className="btn" onClick={() => setSelected(null)}>Hủy</button>
              <button className="btn btn-primary" onClick={addToCart}>Thêm vào đơn</button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
