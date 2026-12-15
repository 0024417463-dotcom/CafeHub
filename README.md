# CafeHub

Hệ thống quản lý gọi món tại bàn cho quán cà phê (bản thu hẹp: chỉ tại bàn, nội bộ Nhân viên & Quản trị, không có khách trong hệ thống).

## Công nghệ

- **Backend:** ASP.NET Core (.NET 10), Entity Framework Core + **PostgreSQL** (Npgsql), JWT + BCrypt, Clean Architecture (`Domain → Application → Infrastructure → Api`).
- **Frontend:** React 19 + TypeScript + Vite (`client/`).
- **Test:** xUnit (`tests/CafeHub.Tests`).

## Cách chạy nhanh trên máy (Local + PostgreSQL)

1. Khởi động **PostgreSQL** (bằng Docker `docker compose up -d db`, hoặc PostgreSQL cài sẵn trên máy và sửa `ConnectionStrings:Default` trong `src/CafeHub.Api/appsettings.json`).
2. Mở **2 cửa sổ terminal** trong thư mục `CafeHub/`:

### 1. Chạy Backend API (cổng `5000`)

```powershell
dotnet run --project src/CafeHub.Api --urls http://localhost:5000
```

- Swagger: `http://localhost:5000/swagger`
- Health check: `http://localhost:5000/health`
- Các bảng PostgreSQL và dữ liệu mẫu được tự tạo ở lần chạy đầu tiên.

### 2. Chạy Frontend React (cổng `5173`)

```powershell
cd client
npm install
npm run dev
```

Mở trình duyệt tại: `http://localhost:5173`

### Tài khoản mẫu

| Vai trò | Tên đăng nhập | Mật khẩu |
| --- | --- | --- |
| Quản trị (Admin) | `admin` | `Admin@123` |
| Nhân viên (Staff) | `nv01` | `Staff@123` |

Mã giảm giá mẫu: `GIAM10` (10%, tối đa 20.000 ₫, đơn từ 50.000 ₫) và `GIAM15K` (15.000 ₫, đơn từ 80.000 ₫).

## Chạy bằng Docker

```bash
docker compose up --build
```

- Web: `http://localhost:3000`
- API: `http://localhost:5000/swagger`

## Chạy kiểm thử tự động

```powershell
dotnet test
```

## Tài liệu

Xem trong thư mục `docs/`: `spec.md`, `nghiep-vu.md`, `use-case.md`, `class-diagram.md`, `erd.md`, `lo-trinh.md`.
