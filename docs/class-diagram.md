# CafeHub — Sơ đồ lớp mức phân tích (bản thu hẹp: chỉ tại bàn, không có khách trong hệ thống)

Tên lớp đặt bằng tiếng Anh để dùng thẳng khi viết C# (khớp với cấu trúc thư mục trong lộ trình).
Không có QR, không có lớp Customer — mọi thao tác do Nhân viên/Quản trị thực hiện.

```mermaid
classDiagram
    class User {
        +Guid Id
        +string Username
        +string PasswordHash
        +UserRole Role
        +bool IsLocked
        +Login()
        +ChangePassword()
    }

    class UserRole {
        <<enumeration>>
        Staff
        Admin
    }

    class CafeTable {
        +Guid Id
        +string Number
        +string Area
        +TableStatus Status
        +OpenSession(User)
    }

    class TableStatus {
        <<enumeration>>
        Empty
        Serving
        Locked
    }

    class TableSession {
        +Guid Id
        +Guid TableId
        +SessionStatus Status
        +DateTime OpenedAt
        +DateTime? ClosedAt
        +Guid OpenedByUserId
        +AddOrder()
        +TransferTo(CafeTable)
        +MergeWith(TableSession)
        +Lock()
    }

    class SessionStatus {
        <<enumeration>>
        Open
        Locked
        Closed
    }

    class Category {
        +Guid Id
        +string Name
    }

    class Product {
        +Guid Id
        +Guid CategoryId
        +string Name
        +ProductStatus Status
        +List~ProductSize~ Sizes
        +List~Topping~ AvailableToppings
    }

    class ProductStatus {
        <<enumeration>>
        Active
        OutOfStock
        Discontinued
    }

    class ProductSize {
        +Guid Id
        +string Name
        +decimal Price
    }

    class Topping {
        +Guid Id
        +string Name
        +decimal Price
    }

    class Order {
        +Guid Id
        +Guid TableSessionId
        +OrderState State
        +DateTime CreatedAt
        +Guid CreatedByUserId
        +List~OrderItem~ Items
        +Cancel(string reason)
        +MarkReady()
        +Complete()
    }

    class OrderState {
        <<enumeration>>
        Preparing
        Ready
        Completed
        Cancelled
    }

    class OrderItem {
        +Guid Id
        +Guid ProductId
        +string ProductNameSnapshot
        +string SizeNameSnapshot
        +decimal PriceSnapshot
        +int Quantity
        +List~Topping~ ToppingsSnapshot
        +string SugarLevel
        +string IceLevel
        +decimal LineTotal()
    }

    class Bill {
        +Guid Id
        +Guid TableSessionId
        +decimal Subtotal
        +decimal DiscountAmount
        +decimal Total
        +Guid? AppliedCouponId
        +Calculate()
        +ApplyCoupon(Coupon)
    }

    class Payment {
        +Guid Id
        +Guid BillId
        +PaymentMethod Method
        +decimal Amount
        +DateTime PaidAt
        +Guid ReceivedByUserId
    }

    class PaymentMethod {
        <<enumeration>>
        Cash
        BankTransfer
    }

    class Coupon {
        +Guid Id
        +string Code
        +DiscountType Type
        +decimal Value
        +decimal MaxDiscount
        +decimal MinOrderAmount
        +int TotalUses
        +int RemainingUses
        +bool IsActive
    }

    class DiscountType {
        <<enumeration>>
        Percentage
        FixedAmount
    }

    class BillCalculator {
        <<domain service>>
        +Calculate(TableSession) Bill
    }

    User "1" --> "0..*" Order : tạo/xử lý
    CafeTable "1" --> "0..1" TableSession : phiên đang mở
    TableSession "1" --> "0..*" Order : chứa
    TableSession "1" --> "0..1" Bill : phát sinh
    Order "1" --> "1..*" OrderItem : gồm
    OrderItem "0..*" --> "1" Product : tham chiếu (lúc đặt)
    OrderItem "0..*" --> "0..*" Topping : chọn
    Product "1" --> "1..*" ProductSize : có
    Product "0..*" --> "1" Category : thuộc
    Bill "1" --> "0..1" Payment : được thu
    Bill "0..*" --> "0..1" Coupon : áp dụng
    BillCalculator ..> Bill : tạo ra
    BillCalculator ..> TableSession : đọc
```

## Ghi chú thiết kế

- Không có lớp `Customer`: khách chỉ là người ngoài hệ thống, hoàn toàn không có bản ghi nào đại diện trong CSDL.
- `Order` không còn trạng thái "Chờ xác nhận" vì chính Nhân viên là người nhập — đơn khởi tạo thẳng ở `Preparing`. Đây là khác biệt so với mô hình "khách tự gọi món qua QR" ban đầu.
- `BillCalculator` là domain service thuần (không phụ thuộc hạ tầng), nhận `TableSession` và trả về `Bill` đã tính.
- `OrderItem` lưu **snapshot** giá/tên tại thời điểm đặt, không tham chiếu trực tiếp giá hiện tại của `Product`.
- `Order` áp dụng mẫu **State**: các hàm `Cancel()/MarkReady()/Complete()` tự kiểm tra `OrderState` hiện tại trước khi chuyển.
- `Coupon` là phần mở rộng tùy chọn (mục 8 trong `nghiep-vu.md`) — có thể bỏ nếu nhóm quyết định không làm mã giảm giá.
