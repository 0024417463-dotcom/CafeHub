# CafeHub — ERD (bản thu hẹp: chỉ tại bàn, không có khách trong hệ thống)

```mermaid
erDiagram
    USERS {
        uuid id PK
        string username UK
        string password_hash
        string role "Staff | Admin"
        bool is_locked
        datetime created_at
    }

    CATEGORIES {
        uuid id PK
        string name
        int sort_order
    }

    PRODUCTS {
        uuid id PK
        uuid category_id FK
        string name
        string status "Active | OutOfStock | Discontinued"
        bool track_stock
        int stock_quantity "null nếu không quản lý theo số lượng"
    }

    PRODUCT_SIZES {
        uuid id PK
        uuid product_id FK
        string name
        decimal price
    }

    TOPPINGS {
        uuid id PK
        string name
        decimal price
    }

    PRODUCT_TOPPINGS {
        uuid product_id FK
        uuid topping_id FK
    }

    CAFE_TABLES {
        uuid id PK
        string number UK
        string area
        string status "Empty | Serving | Locked"
    }

    TABLE_SESSIONS {
        uuid id PK
        uuid table_id FK
        string status "Open | Locked | Closed"
        datetime opened_at
        datetime closed_at
        uuid opened_by_user_id FK
        uuid merged_into_session_id FK "null nếu không bị gộp"
    }

    ORDERS {
        uuid id PK
        uuid table_session_id FK
        string state "Preparing | Ready | Completed | Cancelled"
        datetime created_at
        uuid created_by_user_id FK
        string cancel_reason
    }

    ORDER_ITEMS {
        uuid id PK
        uuid order_id FK
        uuid product_id FK
        string product_name_snapshot
        uuid product_size_id FK
        string size_name_snapshot
        decimal price_snapshot
        int quantity
        string sugar_level
        string ice_level
    }

    ORDER_ITEM_TOPPINGS {
        uuid order_item_id FK
        uuid topping_id FK
        string topping_name_snapshot
        decimal price_snapshot
    }

    COUPONS {
        uuid id PK
        string code UK
        string discount_type "Percentage | FixedAmount"
        decimal value
        decimal max_discount
        decimal min_order_amount
        int total_uses
        int remaining_uses
        bool is_active
    }

    BILLS {
        uuid id PK
        uuid table_session_id FK
        decimal subtotal
        decimal discount_amount
        decimal total
        uuid coupon_id FK
        datetime created_at
    }

    PAYMENTS {
        uuid id PK
        uuid bill_id FK
        string method "Cash | BankTransfer"
        decimal amount
        datetime paid_at
        uuid received_by_user_id FK
    }

    AUDIT_LOGS {
        uuid id PK
        uuid user_id FK
        string action
        string entity_name
        uuid entity_id
        string before_value
        string after_value
        string reason
        datetime created_at
    }

    CATEGORIES ||--o{ PRODUCTS : "phân loại"
    PRODUCTS ||--|{ PRODUCT_SIZES : "có"
    PRODUCTS }o--o{ PRODUCT_TOPPINGS : "cho phép qua"
    TOPPINGS }o--o{ PRODUCT_TOPPINGS : "được chọn qua"

    CAFE_TABLES ||--o{ TABLE_SESSIONS : "có các phiên"
    USERS ||--o{ TABLE_SESSIONS : "mở phiên"
    TABLE_SESSIONS ||--o{ ORDERS : "chứa"
    USERS ||--o{ ORDERS : "nhập/xử lý"

    ORDERS ||--|{ ORDER_ITEMS : "gồm"
    ORDER_ITEMS }o--|| PRODUCTS : "tham chiếu"
    ORDER_ITEMS }o--|| PRODUCT_SIZES : "tham chiếu"
    ORDER_ITEMS ||--o{ ORDER_ITEM_TOPPINGS : "có"
    TOPPINGS ||--o{ ORDER_ITEM_TOPPINGS : "tham chiếu"

    TABLE_SESSIONS ||--o| BILLS : "phát sinh"
    COUPONS |o--o{ BILLS : "áp dụng cho"
    BILLS ||--o| PAYMENTS : "được thu bằng"
    USERS ||--o{ PAYMENTS : "thu tiền"

    USERS ||--o{ AUDIT_LOGS : "thực hiện"
```

## Ghi chú

- Không có bảng `CUSTOMERS` — hệ thống không lưu bất kỳ thông tin nào về khách.
- Bỏ cột `qr_code` (CAFE_TABLES) và `session_code` (TABLE_SESSIONS) so với bản có QR, vì khách không tự thao tác nên không cần định danh phiên qua mã.
- `PRODUCT_TOPPINGS` là bảng trung gian n–n giữa `PRODUCTS` và `TOPPINGS`.
- `ORDER_ITEM_TOPPINGS` lưu **snapshot** tên/giá topping tại thời điểm đặt.
- `TABLE_SESSIONS.merged_into_session_id` dùng khi gộp hai phiên: phiên bị gộp trỏ sang phiên còn hiệu lực, giữ lại lịch sử thay vì xóa.
- `BILLS` quan hệ 1–0..1 với `TABLE_SESSIONS` (một phiên chỉ có tối đa một hóa đơn, tạo ra khi bắt đầu thu tiền).
- `COUPONS` và các cột liên quan là **tùy chọn** — bỏ nếu nhóm quyết định không làm mã giảm giá (xem mục 8, `nghiep-vu.md`).
- `AUDIT_LOGS` dùng chung để ghi nhật ký cho mọi thao tác nhạy cảm (giảm trừ hóa đơn, hủy đơn có lý do, đổi quyền tài khoản, chỉnh kho tay...).
