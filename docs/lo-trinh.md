# CafeHub — Cấu trúc dự án và lộ trình nhóm (cập nhật: không có khách trong hệ thống)

Làm phần nhập đơn tại bàn (do Nhân viên thao tác) chạy trọn vẹn trước, mã giảm giá và báo cáo làm sau nếu còn thời gian. Nhóm 3 người.

## Cấu trúc thư mục

```
CafeHub/
├── CafeHub.sln
├── README.md
├── .gitignore
├── .env.example
├── Dockerfile
├── docker-compose.yml
├── link-github.txt
├── .github/workflows/ci.yml
├── docs/
│   ├── nghiep-vu.md
│   ├── use-case.md
│   ├── class-diagram.md
│   ├── erd.md
│   └── lo-trinh.md
├── MinhChung/link-video.txt
├── src/
│   ├── CafeHub.Domain/
│   │   ├── Common/          BusinessRuleException.cs, NotFoundException.cs
│   │   ├── Enums/           OrderState.cs, SessionStatus.cs, ProductStatus.cs,
│   │   │                    TableStatus.cs, UserRole.cs, PaymentMethod.cs
│   │   ├── Entities/        User.cs, CafeTable.cs, TableSession.cs, Category.cs,
│   │   │                    Product.cs, ProductSize.cs, Topping.cs, Order.cs,
│   │   │                    OrderItem.cs, Bill.cs, Payment.cs, Coupon.cs
│   │   └── Services/        BillCalculator.cs
│   ├── CafeHub.Application/
│   │   ├── Abstractions/    IAppDbContext.cs, IClock.cs, ITokenService.cs,
│   │   │                    IPasswordHasher.cs, IOrderNotifier.cs
│   │   ├── Dtos/            AuthDtos.cs, MenuDtos.cs, TableDtos.cs, OrderDtos.cs, BillDtos.cs
│   │   └── Services/        AuthService.cs, MenuService.cs, TableSessionService.cs,
│   │                        OrderService.cs, BillService.cs, ReportService.cs
│   ├── CafeHub.Infrastructure/
│   │   ├── Persistence/     AppDbContext.cs, DbSeeder.cs, Configurations/
│   │   ├── Security/        JwtTokenService.cs, BcryptPasswordHasher.cs
│   │   └── DependencyInjection.cs
│   └── CafeHub.Api/
│       ├── Controllers/     AuthController.cs, MenuController.cs, TablesController.cs,
│       │                    OrdersController.cs, BillsController.cs, ReportsController.cs
│       ├── Middleware/      ExceptionHandlingMiddleware.cs
│       ├── Program.cs
│       └── appsettings.json
├── tests/CafeHub.Tests/     DomainTests.cs, OrderServiceTests.cs, BillServiceTests.cs
└── client/                  React — chỉ dùng nội bộ bởi Nhân viên/Quản trị, không có màn hình khách
    └── src/
        ├── api/             http.ts, authApi.ts, menuApi.ts, tableApi.ts, orderApi.ts, billApi.ts
        ├── features/        auth/, menu/, tables/, order/, bill/, admin/
        ├── components/
        ├── routes/
        ├── App.tsx
        └── main.tsx
```

Phụ thuộc một chiều: Api → Application → Domain. Infrastructure cài đặt các interface của Application. Domain không tham chiếu project nào.

**Khác biệt so với bản có khách tự gọi món:** không có `ITokenService`/OTP cho khách, không có mã QR hay session code trong `TableSession`, không có `OrderState.PendingConfirmation` (đơn khởi tạo thẳng ở `Preparing` vì Nhân viên là người nhập). Client chỉ còn giao diện nội bộ (đăng nhập, quầy, quản trị), không có giao diện khách.

## Phân công

Mỗi người làm trọn một mảng từ Domain đến màn hình React và tự viết test. Gộp "Khung dự án" chung với mảng Thực đơn vì đây là mảng nhẹ nhất (chỉ CRUD), còn Docker/CI là việc chung cả nhóm cùng làm ở bước Dựng khung (mục Lộ trình bước 2), không phải việc riêng của một người.

| Người | Mảng | Lớp chính | Màn hình |
| --- | --- | --- | --- |
| 1 (trưởng nhóm) | Khung dự án, đăng nhập, phân quyền, thực đơn | User, AuthService, Category, Product, ProductSize, Topping | Đăng nhập, Thực đơn/quản lý món |
| 2 | Bàn và nhập đơn | CafeTable, TableSession, Order | Mở bàn, màn hình quầy nhập đơn |
| 3 | Hóa đơn và báo cáo | Bill, Payment, BillCalculator | Thu tiền, báo cáo |

Mảng "Bàn và nhập đơn" (người 2) là nặng nhất vì ôm trọn luồng trạng thái đơn (mục 6 `nghiep-vu.md`) — nếu thấy quá tải, người 1 có thể phụ phần màn hình quầy sau khi xong thực đơn, hoặc người 3 phụ phần test cho Order.

## Lộ trình

1. **Chốt đề:** đọc đề bài, chọn quy tắc nghiệp vụ, vẽ use case, sơ đồ lớp, ERD (đã có trong `docs/`). Xong khi cả nhóm thống nhất tên lớp và API, và chốt có giữ mã giảm giá (mục 8 `nghiep-vu.md`) hay không.

2. **Dựng khung:** tạo solution, 4 project, database, CI. Xong khi `dotnet build` chạy được trên máy mọi người.

3. **Domain:** viết thực thể, quy tắc (đặc biệt bảng chuyển trạng thái `Order` ở `nghiep-vu.md` mục 6) và test. Xong khi test xanh.

4. **API:** viết service, controller, phân quyền (chỉ Staff/Admin). Xong khi chạy trọn luồng trên Swagger: mở bàn, nhập đơn, pha chế, thu tiền.

5. **React:** nối màn hình quầy và quản trị với API. Xong khi chạy được luồng trên bằng giao diện, không cần dựng giao diện khách.

6. **Hoàn thiện:** thử các cách lợi dụng trong `nghiep-vu.md` mục 12, đóng Docker, viết README, quay video.

## Quy ước Git

- Nhánh `main` để nộp, `develop` để ghép, mỗi việc một nhánh `feature/<mssv>-<viec>`.
- Gộp bằng pull request, một người khác xem trước khi gộp.
- Mỗi người tự commit phần của mình, commit nhỏ và thường xuyên.
- Không commit file `.env`.

## Quy tắc nghiệp vụ cốt lõi (tham chiếu `docs/nghiep-vu.md`)

| Loại | Nội dung |
| --- | --- |
| Chính 1 | Mỗi bàn tối đa một phiên đang mở |
| Chính 2 | Chỉ Nhân viên/Quản trị mới nhập được đơn, đơn gắn với phiên bàn đang mở |
| Chính 3 | Đơn chỉ chuyển trạng thái theo đúng luồng (`Preparing → Ready → Completed`, hoặc `Cancelled`) |
| Mở rộng 1 | Chuyển và gộp bàn |
| Mở rộng 2 | Mã giảm giá |
| Mở rộng 3 | Báo cáo doanh thu, món bán chạy |

Nếu đề bài đã quy định quy tắc, công nghệ hoặc mẫu nộp thì làm theo đề.
