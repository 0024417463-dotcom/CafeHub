import React, { useEffect, useState } from 'react';
import { menuApi, type CategoryDto, type ProductDto, type ProductStatus, type ToppingDto } from '../../api/menuApi';
import { formatVnd } from '../../api/http';
import { useAuth } from '../auth/AuthContext';

export function MenuManagePage() {
  const { user } = useAuth();
  const isAdmin = user?.role === 'Admin';

  const [products, setProducts] = useState<ProductDto[]>([]);
  const [categories, setCategories] = useState<CategoryDto[]>([]);
  const [toppings, setToppings] = useState<ToppingDto[]>([]);
  const [error, setError] = useState<string | null>(null);

  const [name, setName] = useState('');
  const [catId, setCatId] = useState('');
  const [price, setPrice] = useState('35000');
  const [sizeName, setSizeName] = useState('M');
  const [trackStock, setTrackStock] = useState(false);
  const [initialStock, setInitialStock] = useState('10');

  async function load() {
    try {
      const [p, c, t] = await Promise.all([
        menuApi.getProducts(),
        menuApi.getCategories(),
        menuApi.getToppings(),
      ]);
      setProducts(p);
      setCategories(c);
      setToppings(t);
      if (!catId && c[0]) setCatId(c[0].id);
    } catch (e: any) {
      setError(e.message);
    }
  }

  useEffect(() => {
    load();
  }, []);

  async function changeStatus(p: ProductDto, status: ProductStatus) {
    setError(null);
    try {
      await menuApi.changeStatus(p.id, status);
      load();
    } catch (e: any) {
      setError(e.message);
    }
  }

  async function adjustStock(p: ProductDto) {
    const deltaStr = window.prompt(`Nhập số lượng thay đổi cho "${p.name}" (hiện có ${p.stockQuantity ?? 0}, dùng số âm để trừ):`);
    if (!deltaStr) return;
    const reason = window.prompt('Nhập lý do chỉnh kho (3–200 ký tự):');
    if (!reason) return;
    setError(null);
    try {
      await menuApi.adjustStock(p.id, Number(deltaStr), reason);
      load();
    } catch (e: any) {
      setError(e.message);
    }
  }

  async function addProduct(e: React.FormEvent) {
    e.preventDefault();
    setError(null);
    try {
      await menuApi.createProduct({
        categoryId: catId,
        name,
        description: null,
        trackStock,
        initialStock: trackStock ? Number(initialStock) : null,
        sizes: [{ name: sizeName, price: Number(price), isActive: true }],
        toppingIds: toppings.filter((t) => t.isActive).map((t) => t.id),
      });
      setName('');
      load();
    } catch (e: any) {
      setError(e.message);
    }
  }

  return (
    <div>
      <div className="page-header">
        <h1>Thực đơn &amp; Tồn kho</h1>
        <button className="btn" onClick={load}>Làm mới</button>
      </div>

      {error && <div className="alert alert-error">{error}</div>}

      {isAdmin && (
        <form className="card row" onSubmit={addProduct}>
          <strong>Thêm món:</strong>
          <select value={catId} onChange={(e) => setCatId(e.target.value)} required>
            {categories.map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}
          </select>
          <input value={name} onChange={(e) => setName(e.target.value)} placeholder="Tên món" required />
          <input value={sizeName} onChange={(e) => setSizeName(e.target.value)} style={{ width: 65 }} placeholder="Size" required />
          <input type="number" min={1000} value={price} onChange={(e) => setPrice(e.target.value)} style={{ width: 110 }} placeholder="Giá" required />
          <label className="row" style={{ gap: 4 }}>
            <input type="checkbox" checked={trackStock} onChange={(e) => setTrackStock(e.target.checked)} />
            Quản lý kho
          </label>
          {trackStock && (
            <input type="number" min={0} value={initialStock} onChange={(e) => setInitialStock(e.target.value)} style={{ width: 75 }} />
          )}
          <button className="btn btn-primary btn-sm">Thêm món</button>
        </form>
      )}

      <div className="card">
        <table>
          <thead>
            <tr>
              <th>Món</th>
              <th>Danh mục</th>
              <th>Kích cỡ &amp; Giá</th>
              <th>Trạng thái</th>
              <th>Tồn kho</th>
              <th>Thao tác</th>
            </tr>
          </thead>
          <tbody>
            {products.map((p) => (
              <tr key={p.id}>
                <td><strong>{p.name}</strong></td>
                <td>{p.categoryName}</td>
                <td>{p.sizes.map((s) => `${s.name}: ${formatVnd(s.price)}`).join(' · ')}</td>
                <td>
                  <span className={`badge ${p.status === 'Active' ? 'badge-empty' : p.status === 'OutOfStock' ? 'badge-preparing' : 'badge-cancelled'}`}>
                    {p.status === 'Active' ? 'Đang bán' : p.status === 'OutOfStock' ? 'Tạm hết' : 'Ngừng bán'}
                  </span>
                </td>
                <td>{p.trackStock ? p.stockQuantity : '—'}</td>
                <td>
                  <div className="row">
                    {p.status === 'Active' && (
                      <button className="btn btn-sm" onClick={() => changeStatus(p, 'OutOfStock')}>Báo hết</button>
                    )}
                    {p.status === 'OutOfStock' && (
                      <button className="btn btn-ok btn-sm" onClick={() => changeStatus(p, 'Active')}>Mở bán</button>
                    )}
                    {isAdmin && p.status !== 'Discontinued' && (
                      <button className="btn btn-danger btn-sm" onClick={() => changeStatus(p, 'Discontinued')}>Ngừng bán</button>
                    )}
                    {isAdmin && p.status === 'Discontinued' && (
                      <button className="btn btn-sm" onClick={() => changeStatus(p, 'Active')}>Bán lại</button>
                    )}
                    {p.trackStock && (
                      <button className="btn btn-sm" onClick={() => adjustStock(p)}>Nhập/chỉnh kho</button>
                    )}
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
