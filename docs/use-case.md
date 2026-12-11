# CafeHub — Use case (bản thu hẹp: chỉ tại bàn, không có khách trong hệ thống)

## 1. Tác nhân

Khách là người thật ngoài đời (chọn món từ menu giấy, nói với Nhân viên) nhưng **không phải tác nhân hệ thống** — khách không đăng nhập, không có màn hình nào của riêng khách.

| Tác nhân | Mô tả |
| --- | --- |
| **Nhân viên** | Người duy nhất thao tác lên hệ thống cho việc phục vụ: mở/đóng phiên bàn, nhập đơn thay khách, cập nhật trạng thái món, thu tiền |
| **Quản trị** | Toàn quyền Nhân viên + quản lý thực đơn, tài khoản, mã giảm giá, giảm trừ hóa đơn, báo cáo, cấu hình |

## 2. Sơ đồ use case (tổng quan)

```mermaid
flowchart LR
    NV((Nhân viên))
    QT((Quản trị))

    NV --> UC1[Mở phiên bàn]
    NV --> UC2[Nhập đơn thay khách]
    NV --> UC3[Cập nhật trạng thái pha chế / sẵn sàng / hoàn tất]
    NV --> UC4[Hủy đơn có lý do]
    NV --> UC5[Chuyển bàn / gộp bàn]
    NV --> UC6[Thu tiền hóa đơn]
    NV --> UC7[Bật tắt còn hàng, nhập kho]

    QT --> UC8[Quản lý thực đơn & danh mục]
    QT --> UC9[Quản lý tài khoản Nhân viên]
    QT --> UC10[Giảm trừ trên hóa đơn]
    QT --> UC11[Quản lý mã giảm giá]
    QT --> UC12[Xem báo cáo doanh thu]
    QT --> UC13[Cấu hình hệ thống]
    QT -.kế thừa.-> NV
```

## 3. Danh sách use case theo tác nhân

**Nhân viên**
- Mở phiên bàn khi khách ngồi
- Nhập đơn thay khách (chọn món, kích cỡ, topping, số lượng theo yêu cầu khách)
- Chuyển trạng thái đơn: Đang pha chế → Sẵn sàng → Hoàn tất
- Hủy đơn (có lý do khi đã qua bước pha chế)
- Chuyển bàn, gộp bàn
- Thu tiền, đóng phiên
- Bật/tắt trạng thái còn hàng, nhập kho tay

**Quản trị** (có toàn bộ quyền của Nhân viên, cộng thêm)
- Quản lý danh mục, sản phẩm, kích cỡ, topping
- Tạo/khóa/đổi quyền tài khoản Nhân viên
- Giảm trừ trực tiếp trên hóa đơn (kèm lý do)
- Tạo/tắt mã giảm giá
- Xem báo cáo doanh thu, món bán chạy, tỷ lệ hủy
- Cấu hình phí, tạm ngưng nhận đơn
- Hủy đơn ở trạng thái Sẵn sàng khi lỗi phía quán

## 4. Đặc tả chi tiết: Nhập đơn thay khách

- **Tác nhân chính:** Nhân viên
- **Tiền điều kiện:** Phiên bàn đang mở, chưa bị khóa (không trong lúc thu tiền).
- **Luồng chính:**
  1. Khách chọn món từ menu tại quán, nói với Nhân viên.
  2. Nhân viên chọn món, kích cỡ, topping, số lượng trên màn hình quầy.
  3. Nhân viên gửi đơn.
  4. Hệ thống kiểm tra món còn bán, đủ kho, tự tính giá, trừ kho và tạo đơn ở trạng thái **Đang pha chế**.
- **Ngoại lệ:**
  - Món vừa hết hàng hoặc đã tắt bán → hệ thống chặn, Nhân viên báo khách chọn món khác.
  - Phiên đang trong lúc thu tiền (bị khóa) → không nhận đơn mới.
  - Đã đủ 3 đơn đang Chờ xử lý cho phiên này → cảnh báo trước khi gửi thêm (tránh gửi dồn nhầm).
- **Hậu điều kiện:** Đơn thuộc đúng phiên bàn và được tính vào hóa đơn của phiên đó.

## 5. Đặc tả chi tiết: Thu tiền hóa đơn

- **Tác nhân chính:** Nhân viên (hoặc Quản trị)
- **Tiền điều kiện:** Mọi đơn trong phiên đã ở trạng thái Hoàn tất hoặc Đã hủy.
- **Luồng chính:**
  1. Nhân viên mở màn hình thu tiền cho bàn, hệ thống tính hóa đơn = tổng các đơn không bị hủy.
  2. (Tùy chọn) Nhân viên áp mã giảm giá.
  3. Nhân viên chọn hình thức trả: tiền mặt hoặc chuyển khoản tại quầy.
  4. Hệ thống khóa phiên trong lúc xử lý, ghi nhận đã thu đủ, đóng phiên, bàn trở về Trống.
- **Ngoại lệ:**
  - Còn đơn chưa Hoàn tất/Đã hủy → từ chối thu tiền.
  - Hai Nhân viên cùng bấm thu tiền một bàn → chỉ người đến trước thành công.
- **Hậu điều kiện:** Doanh thu được ghi nhận, bàn sẵn sàng phục vụ khách mới.
