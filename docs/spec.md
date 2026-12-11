# CafeHub — Software Requirements Specification (SPEC)

| Mục | Nội dung |
| --- | --- |
| Dự án | CafeHub — Hệ thống quản lý gọi món tại bàn cho quán cà phê |
| Phiên bản tài liệu | 1.0 (bản thu hẹp: chỉ tại bàn, không có khách trong hệ thống) |
| Ngày | 11/12/2026 |
| Nguồn tổng hợp | `nghiep-vu.md`, `use-case.md`, `class-diagram.md`, `erd.md`, `lo-trinh.md` |
| Công nghệ | ASP.NET Core (C#), EF Core, React (TypeScript), Docker, GitHub Actions |

> Tài liệu này là **nguồn chuẩn duy nhất** khi code. Nếu các tài liệu con mâu thuẫn với spec, làm theo spec. Nếu đề bài của giảng viên quy định khác, làm theo đề bài. Các điểm spec đã tự chốt để gỡ mâu thuẫn được liệt kê ở [Mục 13](#13-các-quyết-định-đã-chốt-để-gỡ-mâu-thuẫn).

---

## Mục lục

1. [Giới thiệu](#1-giới-thiệu)
2. [Thuật ngữ](#2-thuật-ngữ)
3. [Tác nhân và phân quyền](#3-tác-nhân-và-phân-quyền)
4. [Yêu cầu chức năng](#4-yêu-cầu-chức-năng)
5. [Máy trạng thái](#5-máy-trạng-thái)
6. [Quy tắc tính tiền](#6-quy-tắc-tính-tiền)
7. [Mô hình dữ liệu](#7-mô-hình-dữ-liệu)
8. [Đặc tả API](#8-đặc-tả-api)
9. [Giao diện người dùng](#9-giao-diện-người-dùng)
10. [Yêu cầu phi chức năng](#10-yêu-cầu-phi-chức-năng)
11. [Kiến trúc và mẫu thiết kế](#11-kiến-trúc-và-mẫu-thiết-kế)
12. [Tiêu chí nghiệm thu và kịch bản kiểm thử](#12-tiêu-chí-nghiệm-thu-và-kịch-bản-kiểm-thử)
13. [Các quyết định đã chốt để gỡ mâu thuẫn](#13-các-quyết-định-đã-chốt-để-gỡ-mâu-thuẫn)
14. [Kế hoạch triển khai và phân công](#14-kế-hoạch-triển-khai-và-phân-công)
15. [Câu hỏi còn mở](#15-câu-hỏi-còn-mở)

---

## 1. Giới thiệu

### 1.1 Mục đích

CafeHub giúp nhân viên một quán cà phê **mở bàn, nhập món thay khách, theo dõi pha chế, thu tiền** và giúp quản trị **quản lý thực đơn, tài khoản, mã giảm giá, xem báo cáo**.

### 1.2 Phạm vi

**Trong phạm vi**

- Một quán duy nhất, chỉ phục vụ **tại bàn**.
- Khách chọn món theo menu giấy/bảng tại quán, nói với Nhân viên. **Khách không thao tác lên hệ thống.**
- Hai vai trò đăng nhập: **Nhân viên (Staff)** và **Quản trị (Admin)**.
- Thanh toán tiền mặt hoặc chuyển khoản tại quầy, trả đủ một lần.

**Ngoài phạm vi**

Đặt hàng online, giao hàng, đến lấy, tài khoản/đăng nhập của khách, QR/menu điện tử, điểm thưởng, đánh giá món, nhiều chi nhánh, đặt bàn trước, tách hóa đơn, kho nguyên liệu chi tiết, ca làm và lương, cổng thanh toán online.

### 1.3 Mức ưu tiên

| Mức | Ý nghĩa | Phạm vi |
| --- | --- | --- |
| **P0 — Bắt buộc** | Phải chạy trọn vẹn trước khi làm phần khác | Đăng nhập, phân quyền, thực đơn, bàn/phiên, nhập đơn, trạng thái đơn, thu tiền |
| **P1 — Mở rộng** | Làm sau P0 | Chuyển/gộp bàn, giảm trừ hóa đơn, tồn kho, báo cáo, nhật ký |
| **P2 — Tùy chọn** | Làm nếu còn thời gian / nhóm chốt giữ | Mã giảm giá, thông báo thời gian thực (SignalR) |

### 1.4 Quy ước chung

- Tiền: **VND, số nguyên** (lưu `decimal(18,0)`), không có số lẻ.
- Thời gian: lưu **UTC** trong CSDL, hiển thị và tính báo cáo theo **giờ Việt Nam (UTC+7)**.
- Mọi giá trị số (hạn mức, thời gian khóa, ngưỡng…) là **giá trị mặc định**, Quản trị đổi được trong Cấu hình.

### 1.5 Bốn nguyên tắc áp dụng cho mọi chức năng

| Mã | Nguyên tắc |
| --- | --- |
| **GP-1** | Máy chủ tự tính giá, giảm giá, tổng tiền và tự kiểm tra quyền. Mọi trường giá gửi từ client đều bị bỏ qua. |
| **GP-2** | Không xóa cứng dữ liệu đã phát sinh giao dịch (đơn, hóa đơn, thanh toán, tài khoản đã thao tác). |
| **GP-3** | Mọi thay đổi về tiền, kho, trạng thái, quyền đều ghi nhật ký: ai, lúc nào, giá trị trước, sau, lý do. |
| **GP-4** | Việc gì không được cho phép trong spec thì mặc định bị cấm (deny by default). |

---

## 2. Thuật ngữ

| Thuật ngữ | Tên trong code | Định nghĩa |
| --- | --- | --- |
| Bàn | `CafeTable` | Bàn vật lý trong quán, có số và khu vực |
| Phiên bàn | `TableSession` | Khoảng thời gian một bàn có khách, từ lúc mở tới lúc thanh toán/đóng. Gom các đơn lại |
| Đơn | `Order` | Một lần Nhân viên gửi món cho một phiên. Một phiên có nhiều đơn |
| Dòng đơn | `OrderItem` | Một món trong đơn (sản phẩm + kích cỡ + topping + số lượng) |
| Snapshot | `*Snapshot` | Bản chụp tên/giá tại thời điểm đặt, không đổi khi sửa sản phẩm |
| Hóa đơn | `Bill` | Tổng tiền của một phiên, tạo khi bắt đầu thu tiền |
| Thanh toán | `Payment` | Ghi nhận đã thu tiền cho một hóa đơn |
| Giảm trừ | `Adjustment` | Khoản Quản trị trừ thẳng trên hóa đơn khi món lỗi, bắt buộc lý do |
| Mã giảm giá | `Coupon` | Mã nhập lúc thu tiền, giảm % hoặc số tiền cố định |
| Hàng đóng gói | `TrackStock = true` | Sản phẩm quản lý tồn theo số lượng (hạt, bột cà phê…) |

---

## 3. Tác nhân và phân quyền

### 3.1 Tác nhân

| Tác nhân | Mô tả |
| --- | --- |
| **Nhân viên (Staff)** | Mở/đóng phiên, nhập đơn thay khách, cập nhật trạng thái món, chuyển/gộp bàn, thu tiền, bật/tắt còn hàng, nhập kho |
| **Quản trị (Admin)** | Toàn bộ quyền Nhân viên + quản lý thực đơn, tài khoản, bàn, mã giảm giá, giảm trừ hóa đơn, hủy đơn Sẵn sàng, báo cáo, cấu hình, xem nhật ký |
| Khách | Người thật ngoài đời, **không phải tác nhân hệ thống**, không có bản ghi trong CSDL |

### 3.2 Sơ đồ use case

```mermaid
flowchart LR
    NV((Nhân viên))
    QT((Quản trị))

    NV --> UC1[Đăng nhập / đổi mật khẩu]
    NV --> UC2[Mở / đóng phiên bàn]
    NV --> UC3[Nhập đơn thay khách]
    NV --> UC4[Cập nhật trạng thái đơn]
    NV --> UC5[Hủy đơn Đang pha chế]
    NV --> UC6[Chuyển bàn / gộp bàn]
    NV --> UC7[Thu tiền hóa đơn]
    NV --> UC8[Bật tắt còn hàng, nhập kho]

    QT --> UC9[Quản lý danh mục, món, kích cỡ, topping]
    QT --> UC10[Quản lý tài khoản]
    QT --> UC11[Quản lý bàn]
    QT --> UC12[Giảm trừ trên hóa đơn]
    QT --> UC13[Hủy đơn Sẵn sàng]
    QT --> UC14[Quản lý mã giảm giá]
    QT --> UC15[Xem báo cáo]
    QT --> UC16[Cấu hình hệ thống, xem nhật ký]
    QT -.kế thừa.-> NV
```

### 3.3 Ma trận phân quyền

✅ = được phép, ❌ = cấm (trả `403 Forbidden`).

| Chức năng | Staff | Admin |
| --- | :---: | :---: |
| Đăng nhập, đổi mật khẩu của mình | ✅ | ✅ |
| Xem thực đơn, bàn, phiên, đơn | ✅ | ✅ |
| Mở / đóng phiên, chuyển / gộp bàn | ✅ | ✅ |
| Tạo đơn, chuyển Preparing → Ready → Completed | ✅ | ✅ |
| Hủy đơn ở **Preparing** | ✅ | ✅ |
| Hủy đơn ở **Ready** | ❌ | ✅ |
| Bắt đầu / hủy / xác nhận thu tiền, áp mã giảm giá | ✅ | ✅ |
| **Giảm trừ** trên hóa đơn | ❌ | ✅ |
| Bật/tắt trạng thái món (Active ↔ OutOfStock), nhập/chỉnh kho tay | ✅ | ✅ |
| Thêm/sửa/ngừng bán món, danh mục, kích cỡ, topping | ❌ | ✅ |
| Thêm/sửa/tạm khóa bàn | ❌ | ✅ |
| Quản lý tài khoản (tạo, khóa, đổi quyền, đặt lại mật khẩu) | ❌ | ✅ |
| Tạo/tắt mã giảm giá | ❌ | ✅ |
| Xem báo cáo | ❌ | ✅ |
| Cấu hình hệ thống, xem nhật ký | ❌ | ✅ |

---

## 4. Yêu cầu chức năng

Mỗi yêu cầu có mã `FR-<nhóm>-<số>`. Mỗi quy tắc nghiệp vụ có mã `BR-<số>` để tham chiếu từ code và test.

### 4.1 Tài khoản và xác thực (AUTH) — P0

| Mã | Yêu cầu |
| --- | --- |
| FR-AUTH-01 | Người dùng đăng nhập bằng `username` + `password`. Thành công → nhận JWT (access token) chứa `userId`, `role`, `tokenVersion`. |
| FR-AUTH-02 | Mật khẩu lưu dạng băm **BCrypt**, không bao giờ trả về qua API. |
| FR-AUTH-03 | Người dùng đổi mật khẩu của mình (phải nhập mật khẩu cũ). |
| FR-AUTH-04 | Admin tạo tài khoản Staff/Admin, đặt lại mật khẩu, đổi quyền, khóa/mở khóa, vô hiệu hóa. |
| FR-AUTH-05 | Có tài khoản Admin mặc định được seed khi khởi tạo CSDL (mật khẩu lấy từ biến môi trường). |

| Mã | Quy tắc |
| --- | --- |
| BR-01 | Không có chức năng tự đăng ký. Chỉ Admin tạo tài khoản. |
| BR-02 | Đăng nhập sai **5 lần liên tiếp** (`Auth.MaxFailedAttempts`) → khóa tạm **15 phút** (`Auth.LockoutMinutes`). Đăng nhập đúng thì đặt lại bộ đếm. Thông báo lỗi không tiết lộ username có tồn tại hay không. |
| BR-03 | Đổi quyền, khóa, vô hiệu hóa, đặt lại mật khẩu → tăng `token_version`. Mọi request mang token có `tokenVersion` cũ bị từ chối `401` → bị buộc đăng xuất **ngay**. |
| BR-04 | Admin không tự khóa / tự hạ quyền / tự vô hiệu hóa chính mình. |
| BR-05 | Hệ thống luôn còn **ít nhất một Admin đang hoạt động**. Thao tác làm vi phạm điều này bị từ chối. |
| BR-06 | Tài khoản đã từng thao tác trên đơn/hóa đơn/thanh toán chỉ được **vô hiệu hóa**, không xóa cứng. Tài khoản chưa thao tác gì được phép xóa. |

### 4.2 Thực đơn (MENU) — P0

| Mã | Yêu cầu |
| --- | --- |
| FR-MENU-01 | Admin CRUD danh mục (`Category`): tên, thứ tự hiển thị. |
| FR-MENU-02 | Admin CRUD sản phẩm (`Product`): danh mục, tên, mô tả ngắn, trạng thái, có quản lý tồn theo số lượng hay không. |
| FR-MENU-03 | Admin quản lý kích cỡ (`ProductSize`) của sản phẩm: tên (S/M/L…), giá. |
| FR-MENU-04 | Admin CRUD topping (`Topping`): tên, giá, trạng thái bán; gán topping nào được chọn cho sản phẩm nào. |
| FR-MENU-05 | Staff/Admin xem thực đơn đang bán, lọc theo danh mục, tìm theo tên. |
| FR-MENU-06 | Staff/Admin chuyển trạng thái món giữa **Đang bán** ↔ **Tạm hết**. Chỉ Admin đặt **Ngừng bán**. |

| Mã | Quy tắc |
| --- | --- |
| BR-10 | Mỗi sản phẩm thuộc đúng một danh mục và có **ít nhất một kích cỡ**, giá kích cỡ **> 0**. Giá topping **≥ 0**. |
| BR-11 | Trạng thái sản phẩm: `Active` (Đang bán), `OutOfStock` (Tạm hết), `Discontinued` (Ngừng bán). **Chỉ `Active` mới được thêm vào đơn.** |
| BR-12 | Mức đường, mức đá là tùy chọn miễn phí, không ảnh hưởng giá. Giá trị cho phép: đường `0, 30, 50, 70, 100` (%), đá `None, Less, Normal, Extra`. Mặc định `100` / `Normal`. |
| BR-13 | Chỉ được chọn topping đã gán cho sản phẩm đó và topping đang bán. |
| BR-14 | Sản phẩm/danh mục/kích cỡ/topping đã xuất hiện trong đơn không bị xóa cứng, chỉ chuyển `Discontinued` / ẩn. Danh mục còn sản phẩm không được xóa. |
| BR-15 | Sửa giá sản phẩm/topping **không** ảnh hưởng các đơn đã tạo (nhờ snapshot, xem BR-24). |

### 4.3 Tồn kho (STOCK) — P1

| Mã | Yêu cầu |
| --- | --- |
| FR-STOCK-01 | Sản phẩm có `TrackStock = true` (hàng đóng gói) quản lý theo `StockQuantity`. |
| FR-STOCK-02 | Sản phẩm pha chế (`TrackStock = false`) chỉ bật/tắt còn hàng qua trạng thái `Active` / `OutOfStock`. |
| FR-STOCK-03 | Staff/Admin nhập kho / chỉnh kho tay: số lượng thay đổi (+/−) và **lý do bắt buộc**. |

| Mã | Quy tắc |
| --- | --- |
| BR-16 | `StockQuantity` **không bao giờ âm**. Tạo đơn mà không đủ tồn → từ chối toàn bộ đơn. |
| BR-17 | Trừ kho **ngay khi tạo đơn**, trong cùng transaction với việc tạo đơn. |
| BR-18 | Đơn bị hủy → **tự cộng lại** kho các món đã trừ. |
| BR-19 | Mọi thay đổi tồn (đơn, hủy, chỉnh tay) ghi nhật ký với giá trị trước/sau. |

### 4.4 Bàn và phiên bàn (TABLE) — P0 (chuyển/gộp: P1)

| Mã | Yêu cầu |
| --- | --- |
| FR-TABLE-01 | Admin CRUD bàn: số bàn (duy nhất), khu vực. Admin tạm khóa / mở khóa bàn. |
| FR-TABLE-02 | Staff xem sơ đồ bàn theo khu vực kèm trạng thái và thời gian phiên đang mở. |
| FR-TABLE-03 | Staff **mở phiên** cho một bàn Trống khi khách ngồi xuống. |
| FR-TABLE-04 | Staff **chuyển phiên** sang một bàn Trống khác. |
| FR-TABLE-05 | Staff **gộp** hai phiên đang mở thành một. |
| FR-TABLE-06 | Staff **đóng phiên** không có đơn hợp lệ mà không cần thanh toán. |
| FR-TABLE-07 | Hệ thống liệt kê các phiên còn mở để Staff xử lý trước khi kết thúc ngày. |

| Mã | Quy tắc |
| --- | --- |
| BR-20 | Trạng thái bàn: `Empty` (Trống), `Serving` (Đang phục vụ), `Locked` (Tạm khóa). Mỗi bàn **tối đa một phiên chưa đóng** (`Open` hoặc `Locked`) — đảm bảo bằng unique filtered index. |
| BR-21 | Chỉ mở phiên cho bàn `Empty`. Mở phiên → bàn thành `Serving`. Đóng phiên → bàn về `Empty`. |
| BR-22 | Admin chỉ tạm khóa bàn đang `Empty`. |
| BR-23 | **Chuyển bàn:** phiên nguồn phải `Open`, bàn đích phải `Empty`. Sau khi chuyển: phiên trỏ sang bàn đích, bàn đích `Serving`, bàn cũ `Empty`. Các đơn giữ nguyên (vì đơn gắn với phiên). |
| BR-23a | **Gộp bàn:** cả hai phiên phải `Open`. Toàn bộ đơn của phiên nguồn chuyển sang phiên đích; phiên nguồn chuyển `Closed`, `merged_into_session_id` = phiên đích; bàn của phiên nguồn về `Empty`. Không gộp phiên với chính nó. |
| BR-23b | **Đóng phiên không thanh toán:** chỉ khi phiên không có đơn nào, hoặc mọi đơn đều `Cancelled`. Ngược lại phải đi qua thu tiền. |
| BR-23c | Cuối ngày không được để phiên nào còn mở: hệ thống hiển thị cảnh báo trên màn hình quầy khi có phiên mở quá `Session.WarnOpenHours` giờ (mặc định 12) hoặc phiên mở từ ngày hôm trước. Hệ thống **không tự đóng** phiên. |

### 4.5 Nhập đơn (ORDER) — P0

**Use case: Nhập đơn thay khách**

- **Tác nhân:** Staff (hoặc Admin).
- **Tiền điều kiện:** Phiên bàn ở trạng thái `Open`; hệ thống đang nhận đơn.
- **Luồng chính:**
  1. Khách chọn món từ menu tại quán, nói với Staff.
  2. Staff chọn món, kích cỡ, topping, mức đường/đá, số lượng, ghi chú (tùy chọn) trên màn hình quầy.
  3. Staff bấm **Gửi**. Client gửi kèm header `Idempotency-Key` (UUID sinh một lần cho mỗi lần soạn đơn).
  4. Máy chủ kiểm tra (theo thứ tự): quyền → phiên `Open` → hệ thống đang nhận đơn → giới hạn đơn đang chạy → từng dòng hợp lệ → món `Active` → topping hợp lệ → đủ tồn.
  5. Máy chủ tự tính giá, lưu snapshot, trừ kho, tạo đơn ở trạng thái **`Preparing`**, ghi nhật ký, phát sự kiện `OrderCreated`.
- **Ngoại lệ:**
  - E1: Món không `Active` hoặc không đủ tồn → `409`, chỉ rõ món nào; không tạo đơn, không trừ kho.
  - E2: Phiên đang `Locked` (đang thu tiền) hoặc `Closed` → `409`.
  - E3: Phiên đã có đủ `Order.MaxPreparingPerSession` (mặc định **3**) đơn ở `Preparing` → `409`, Staff phải đánh dấu Sẵn sàng/hủy bớt trước.
  - E4: Gửi lại cùng `Idempotency-Key` → trả về **đúng đơn đã tạo** (`200`), không tạo đơn mới.
  - E5: Dữ liệu sai (số lượng ≤ 0, quá giới hạn, size không thuộc món…) → `400`.
- **Hậu điều kiện:** Đơn thuộc đúng phiên, được tính vào hóa đơn của phiên.

| Mã | Quy tắc |
| --- | --- |
| BR-24 | Mỗi `OrderItem` lưu snapshot: tên sản phẩm, tên kích cỡ, đơn giá kích cỡ; mỗi topping lưu tên + giá. Client **không gửi giá**; nếu gửi thì bị bỏ qua (GP-1). |
| BR-25 | Một đơn có **ít nhất 1 dòng**, tối đa 50 dòng. Số lượng mỗi dòng là số nguyên **1–99**. Mỗi dòng tối đa 5 topping, không trùng. Ghi chú ≤ 200 ký tự. |
| BR-26 | Chặn trùng: `(table_session_id, idempotency_key)` là duy nhất. Nút Gửi trên client bị vô hiệu hóa trong lúc chờ phản hồi. |
| BR-27 | Đơn **không sửa được** sau khi tạo. Muốn đổi → hủy đơn (nếu còn `Preparing`) và tạo đơn mới. |
| BR-28 | Admin có thể **tạm ngưng nhận đơn** toàn hệ thống (`Order.AcceptingOrders = false`), ví dụ khi sắp đóng cửa. Khi đó tạo đơn bị từ chối `409`; các thao tác khác vẫn chạy. |

### 4.6 Trạng thái đơn (ORDER STATE) — P0

| Mã | Yêu cầu |
| --- | --- |
| FR-OST-01 | Staff đánh dấu đơn **Sẵn sàng** khi pha chế xong. |
| FR-OST-02 | Staff đánh dấu đơn **Hoàn tất** khi đã mang món ra bàn. |
| FR-OST-03 | Staff hủy đơn `Preparing`; Admin hủy đơn `Ready`. Bắt buộc lý do. |
| FR-OST-04 | Màn hình pha chế hiển thị hàng đợi đơn `Preparing` / `Ready` theo thời gian tạo. |

Chi tiết chuyển trạng thái: xem [Mục 5.1](#51-đơn-order). Quy tắc:

| Mã | Quy tắc |
| --- | --- |
| BR-30 | Đơn chỉ chuyển trạng thái theo đúng bảng 5.1. Chuyển sai → `409`. |
| BR-31 | `Completed` và `Cancelled` là trạng thái cuối, không mở lại, không hủy ngược. |
| BR-32 | Hủy đơn luôn **bắt buộc lý do** (3–200 ký tự) và tự cộng lại kho (BR-18). |
| BR-33 | Hai người thao tác cùng lúc trên một đơn → **người đến trước thắng**, người sau nhận `409` (optimistic concurrency bằng `row_version`). |
| BR-34 | Không thao tác trạng thái đơn khi phiên đã `Closed`. |

### 4.7 Hóa đơn và thanh toán (BILL) — P0 (giảm trừ: P1, mã giảm giá: P2)

**Use case: Thu tiền hóa đơn**

- **Tác nhân:** Staff (hoặc Admin).
- **Tiền điều kiện:** Phiên `Open`; mọi đơn trong phiên ở `Completed` hoặc `Cancelled`; có ít nhất một đơn `Completed`.
- **Luồng chính:**
  1. Staff bấm **Thu tiền** cho bàn → hệ thống tạo `Bill` trạng thái `Pending`, tính `Subtotal`, chuyển phiên sang `Locked`.
  2. (Tùy chọn) Staff nhập mã giảm giá → hệ thống kiểm tra, tính giảm, trừ lượt.
  3. (Tùy chọn) Admin giảm trừ món lỗi, nhập số tiền + lý do.
  4. Staff chọn hình thức: **Tiền mặt** hoặc **Chuyển khoản tại quầy**. Với tiền mặt, Staff nhập số tiền khách đưa để hệ thống tính tiền thối (chỉ hiển thị, không lưu như doanh thu).
  5. Staff bấm **Xác nhận đã thu** → tạo `Payment` với `Amount = Bill.Total`, `Bill` → `Paid`, phiên → `Closed`, bàn → `Empty`.
- **Luồng thay thế — Hủy thu tiền:** Staff bấm **Hủy** ở bước 2–4 → `Bill` → `Cancelled`, trả lại lượt mã giảm giá, phiên về `Open` (nhận đơn tiếp).
- **Ngoại lệ:**
  - Còn đơn `Preparing`/`Ready` → `409`, không tạo hóa đơn.
  - Phiên đã `Locked` bởi người khác → `409`.
  - Hai người cùng bấm xác nhận thu → chỉ một `Payment` được tạo, người sau nhận `409`.
- **Hậu điều kiện:** Doanh thu được ghi nhận; bàn sẵn sàng cho khách mới.

| Mã | Quy tắc |
| --- | --- |
| BR-40 | Hóa đơn = tổng `LineTotal` của các đơn **không bị hủy** trong phiên (công thức ở Mục 6). |
| BR-41 | Chỉ tạo hóa đơn khi không còn đơn `Preparing`/`Ready`. |
| BR-42 | Bắt đầu thu tiền → phiên `Locked`, **từ chối mọi đơn mới**. Hủy thu tiền → phiên `Open` lại. |
| BR-43 | Mỗi phiên tối đa **một** hóa đơn `Pending` hoặc `Paid` (unique filtered index). Hóa đơn `Cancelled` được giữ lại làm lịch sử. |
| BR-44 | Thanh toán **đủ một lần**, một hình thức, `Payment.Amount = Bill.Total`. Không trả từng phần, không tách hóa đơn. |
| BR-45 | Hóa đơn `Paid` không sửa, không hủy. |
| BR-46 | **Doanh thu chỉ ghi nhận khi hóa đơn `Paid`**, theo thời điểm `Payment.PaidAt`. |
| BR-47 | **Giảm trừ** (chỉ Admin, chỉ khi `Bill.Pending`): số tiền > 0, tổng giảm trừ + giảm giá không vượt `Subtotal`, **lý do bắt buộc**, ghi nhật ký. Dùng cho món đã mang ra mà sai/lỗi — thay vì hủy đơn `Completed`. |
| BR-48 | Hóa đơn tổng = 0 (ví dụ giảm trừ toàn bộ) vẫn phải xác nhận thu để đóng phiên; `Payment.Amount = 0`. |

### 4.8 Mã giảm giá (COUPON) — P2, tùy chọn

| Mã | Yêu cầu |
| --- | --- |
| FR-CPN-01 | Admin tạo mã: mã chữ (duy nhất, không phân biệt hoa thường), loại, giá trị, giảm tối đa, đơn tối thiểu, hiệu lực từ–đến, tổng lượt dùng. |
| FR-CPN-02 | Admin bật/tắt mã. |
| FR-CPN-03 | Staff/Admin áp / gỡ mã trên hóa đơn `Pending`. |

| Mã | Quy tắc |
| --- | --- |
| BR-50 | Loại `Percentage`: giá trị **1–100**. Loại `FixedAmount`: giá trị > 0. |
| BR-51 | Mã hợp lệ khi: đang bật, trong thời gian hiệu lực, còn lượt, `Subtotal ≥ MinOrderAmount`. |
| BR-52 | Mỗi hóa đơn chỉ áp **một** mã. Áp mã mới thay mã cũ (trả lượt mã cũ). |
| BR-53 | **Trừ lượt ngay khi áp** vào hóa đơn `Pending`; gỡ mã hoặc hủy thu tiền → **trả lại lượt**. Trừ lượt dùng cập nhật có điều kiện `remaining_uses > 0` để không vượt lượt khi nhiều người áp cùng lúc. |
| BR-54 | Mã đã có người dùng (`remaining_uses < total_uses` hoặc đã xuất hiện trong hóa đơn `Paid`) → **không sửa giá trị**, chỉ được tắt và tạo mã mới. |

### 4.9 Báo cáo (REPORT) — P1

| Mã | Yêu cầu |
| --- | --- |
| FR-RPT-01 | **Doanh thu** theo ngày / khoảng ngày: tổng `Bill.Total` của hóa đơn `Paid` có `PaidAt` trong khoảng (giờ VN); kèm số hóa đơn, tổng giảm giá, tổng giảm trừ, tách theo hình thức thanh toán. |
| FR-RPT-02 | **Món bán chạy**: tổng số lượng và tiền theo từng sản phẩm, chỉ tính dòng thuộc đơn `Completed`, sắp giảm dần, top N. |
| FR-RPT-03 | **Tỷ lệ hủy đơn** = số đơn `Cancelled` / tổng số đơn tạo trong khoảng; kèm danh sách lý do hủy. |
| FR-RPT-04 | **Tồn kho thấp**: sản phẩm `TrackStock` có `StockQuantity < Stock.LowThreshold` (mặc định 10). |

### 4.10 Cấu hình và nhật ký (CONFIG / AUDIT) — P1

| Mã | Yêu cầu |
| --- | --- |
| FR-CFG-01 | Admin xem/sửa cấu hình hệ thống (bảng dưới). |
| FR-AUD-01 | Admin xem nhật ký, lọc theo người dùng, loại thực thể, hành động, khoảng thời gian. |

| Khóa cấu hình | Mặc định | Ý nghĩa |
| --- | --- | --- |
| `Auth.MaxFailedAttempts` | 5 | Số lần đăng nhập sai trước khi khóa tạm |
| `Auth.LockoutMinutes` | 15 | Thời gian khóa tạm |
| `Order.MaxPreparingPerSession` | 3 | Số đơn `Preparing` tối đa cùng lúc trong một phiên |
| `Order.AcceptingOrders` | true | Bật/tắt nhận đơn mới |
| `Stock.LowThreshold` | 10 | Ngưỡng tồn kho thấp |
| `Session.WarnOpenHours` | 12 | Cảnh báo phiên mở quá lâu |

| Mã | Quy tắc |
| --- | --- |
| BR-60 | Đổi cấu hình chỉ áp dụng cho thao tác **sau** thời điểm đổi, không ảnh hưởng đơn/hóa đơn đã tạo. |
| BR-61 | Nhật ký chỉ được **thêm**, không API nào sửa/xóa. |
| BR-62 | Các hành động bắt buộc ghi nhật ký: đăng nhập thất bại/khóa tạm, tạo/sửa/khóa/đổi quyền tài khoản, sửa giá & trạng thái món, chỉnh kho, mở/đóng/chuyển/gộp phiên, tạo/chuyển trạng thái/hủy đơn, tạo/hủy/thanh toán hóa đơn, áp/gỡ mã, giảm trừ, đổi cấu hình. |

---

## 5. Máy trạng thái

### 5.1 Đơn (`Order`)

```mermaid
stateDiagram-v2
    [*] --> Preparing : Tạo đơn (Staff/Admin)
    Preparing --> Ready : Pha chế xong (Staff/Admin)
    Preparing --> Cancelled : Hủy + lý do (Staff/Admin)
    Ready --> Completed : Đã mang ra bàn (Staff/Admin)
    Ready --> Cancelled : Lỗi phía quán + lý do (chỉ Admin)
    Completed --> [*]
    Cancelled --> [*]
```

| Từ | Đến | Ai | Điều kiện / Tác dụng phụ |
| --- | --- | --- | --- |
| (tạo) | `Preparing` | Staff, Admin | Phiên `Open`, món `Active`, đủ tồn; tự tính giá, trừ kho |
| `Preparing` | `Ready` | Staff, Admin | — |
| `Preparing` | `Cancelled` | Staff, Admin | Lý do bắt buộc; cộng lại kho |
| `Ready` | `Completed` | Staff, Admin | — |
| `Ready` | `Cancelled` | **Admin** | Lý do bắt buộc; cộng lại kho |
| `Completed` / `Cancelled` | (bất kỳ) | — | **Cấm** |

Mọi chuyển trạng thái lưu `updated_at`, người thực hiện, và phát sự kiện `OrderStateChanged`.

### 5.2 Phiên bàn (`TableSession`)

```mermaid
stateDiagram-v2
    [*] --> Open : Mở phiên
    Open --> Locked : Bắt đầu thu tiền
    Locked --> Open : Hủy thu tiền
    Locked --> Closed : Thanh toán xong
    Open --> Closed : Đóng phiên rỗng / bị gộp vào phiên khác
    Closed --> [*]
```

| Trạng thái | Nhận đơn mới | Chuyển/gộp | Đổi trạng thái đơn |
| --- | :---: | :---: | :---: |
| `Open` | ✅ | ✅ | ✅ |
| `Locked` | ❌ | ❌ | ❌ (không còn đơn đang chạy) |
| `Closed` | ❌ | ❌ | ❌ |

### 5.3 Bàn (`CafeTable`)

```mermaid
stateDiagram-v2
    [*] --> Empty
    Empty --> Serving : Mở phiên / nhận phiên chuyển đến
    Serving --> Empty : Đóng phiên / chuyển đi / bị gộp
    Empty --> Locked : Admin tạm khóa
    Locked --> Empty : Admin mở khóa
```

### 5.4 Hóa đơn (`Bill`)

```mermaid
stateDiagram-v2
    [*] --> Pending : Bắt đầu thu tiền
    Pending --> Paid : Xác nhận đã thu
    Pending --> Cancelled : Hủy thu tiền
    Paid --> [*]
    Cancelled --> [*]
```

---

## 6. Quy tắc tính tiền

Toàn bộ do **máy chủ** tính (lớp domain service `BillCalculator` và phương thức `OrderItem.LineTotal()`).

$$
\text{UnitPrice} = \text{SizePrice} + \sum \text{ToppingPrice}
$$

$$
\text{LineTotal} = \text{UnitPrice} \times \text{Quantity}
$$

$$
\text{Subtotal} = \sum_{\text{đơn} \neq \text{Cancelled}} \ \sum_{\text{dòng}} \text{LineTotal}
$$

**Giảm giá (mã):**

- `Percentage`: `Discount = floor(Subtotal × Value / 100)`, sau đó `min(Discount, MaxDiscount)` nếu có `MaxDiscount`.
- `FixedAmount`: `Discount = min(Value, Subtotal)`.

**Tổng:**

$$
\text{Total} = \max(0,\ \text{Subtotal} - \text{Discount} - \text{Adjustment})
$$

Ràng buộc: `Discount + Adjustment ≤ Subtotal`. Mọi phép tính làm tròn **xuống** đến đồng.

**Ví dụ:** Bàn 05 có 2 đơn hợp lệ.

| Món | Size | Topping | SL | Thành tiền |
| --- | --- | --- | --- | --- |
| Trà sữa | M 35.000 | Trân châu 5.000 | 2 | 80.000 |
| Cà phê sữa | L 30.000 | — | 1 | 30.000 |
| **Subtotal** | | | | **110.000** |
| Mã `GIAM10` (10%, tối đa 20.000) | | | | −11.000 |
| Giảm trừ (Admin: ly cà phê bị đổ) | | | | −30.000 |
| **Total** | | | | **69.000** |

---

## 7. Mô hình dữ liệu

### 7.1 ERD

So với `erd.md`, spec **bổ sung** các cột cần thiết để thực hiện được các quy tắc ở Mục 4 (đánh dấu ★).

```mermaid
erDiagram
    USERS {
        uuid id PK
        string username UK
        string full_name "★"
        string password_hash
        string role "Staff | Admin"
        bool is_active "★ false = vô hiệu hóa / khóa"
        int failed_login_count "★"
        datetime lockout_until "★ khóa tạm"
        int token_version "★ buộc đăng xuất"
        datetime created_at
    }
    CATEGORIES {
        uuid id PK
        string name
        int sort_order
        bool is_active "★"
    }
    PRODUCTS {
        uuid id PK
        uuid category_id FK
        string name
        string description "★"
        string status "Active | OutOfStock | Discontinued"
        bool track_stock
        int stock_quantity "null nếu không quản lý số lượng"
        bytes row_version "★"
    }
    PRODUCT_SIZES {
        uuid id PK
        uuid product_id FK
        string name
        decimal price
        bool is_active "★"
    }
    TOPPINGS {
        uuid id PK
        string name
        decimal price
        bool is_active "★"
    }
    PRODUCT_TOPPINGS {
        uuid product_id PK, FK
        uuid topping_id PK, FK
    }
    CAFE_TABLES {
        uuid id PK
        string number UK
        string area
        string status "Empty | Serving | Locked"
        bytes row_version "★"
    }
    TABLE_SESSIONS {
        uuid id PK
        uuid table_id FK
        string status "Open | Locked | Closed"
        datetime opened_at
        datetime closed_at
        uuid opened_by_user_id FK
        uuid closed_by_user_id FK "★"
        uuid merged_into_session_id FK
        bytes row_version "★"
    }
    ORDERS {
        uuid id PK
        uuid table_session_id FK
        string state "Preparing | Ready | Completed | Cancelled"
        string idempotency_key "★"
        string note "★"
        datetime created_at
        uuid created_by_user_id FK
        datetime updated_at "★"
        uuid updated_by_user_id FK "★"
        string cancel_reason
        bytes row_version "★"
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
        uuid order_item_id PK, FK
        uuid topping_id PK, FK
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
        datetime valid_from "★"
        datetime valid_to "★"
        int total_uses
        int remaining_uses
        bool is_active
        bytes row_version "★"
    }
    BILLS {
        uuid id PK
        uuid table_session_id FK
        string status "★ Pending | Paid | Cancelled"
        decimal subtotal
        decimal discount_amount
        decimal adjustment_amount "★"
        string adjustment_reason "★"
        uuid adjusted_by_user_id FK "★"
        decimal total
        uuid coupon_id FK
        datetime created_at
        uuid created_by_user_id FK "★"
        bytes row_version "★"
    }
    PAYMENTS {
        uuid id PK
        uuid bill_id FK, UK
        string method "Cash | BankTransfer"
        decimal amount
        datetime paid_at
        uuid received_by_user_id FK
    }
    SYSTEM_SETTINGS {
        string key PK "★ bảng mới"
        string value
        datetime updated_at
        uuid updated_by_user_id FK
    }
    AUDIT_LOGS {
        uuid id PK
        uuid user_id FK
        string action
        string entity_name
        uuid entity_id
        string before_value "JSON"
        string after_value "JSON"
        string reason
        datetime created_at
    }

    CATEGORIES ||--o{ PRODUCTS : "phân loại"
    PRODUCTS ||--|{ PRODUCT_SIZES : "có"
    PRODUCTS ||--o{ PRODUCT_TOPPINGS : "cho phép"
    TOPPINGS ||--o{ PRODUCT_TOPPINGS : "được chọn"
    CAFE_TABLES ||--o{ TABLE_SESSIONS : "có các phiên"
    USERS ||--o{ TABLE_SESSIONS : "mở phiên"
    TABLE_SESSIONS ||--o{ ORDERS : "chứa"
    USERS ||--o{ ORDERS : "nhập"
    ORDERS ||--|{ ORDER_ITEMS : "gồm"
    ORDER_ITEMS }o--|| PRODUCTS : "tham chiếu"
    ORDER_ITEMS }o--|| PRODUCT_SIZES : "tham chiếu"
    ORDER_ITEMS ||--o{ ORDER_ITEM_TOPPINGS : "có"
    TOPPINGS ||--o{ ORDER_ITEM_TOPPINGS : "tham chiếu"
    TABLE_SESSIONS ||--o{ BILLS : "phát sinh"
    COUPONS |o--o{ BILLS : "áp dụng"
    BILLS ||--o| PAYMENTS : "được thu"
    USERS ||--o{ PAYMENTS : "thu tiền"
    USERS ||--o{ AUDIT_LOGS : "thực hiện"
```

### 7.2 Ràng buộc và chỉ mục bắt buộc

| Bảng | Ràng buộc | Quy tắc |
| --- | --- | --- |
| `USERS` | `UNIQUE(username)` | — |
| `CAFE_TABLES` | `UNIQUE(number)` | — |
| `TABLE_SESSIONS` | `UNIQUE(table_id) WHERE status IN ('Open','Locked')` | BR-20 |
| `ORDERS` | `UNIQUE(table_session_id, idempotency_key)` | BR-26 |
| `ORDERS` | `INDEX(table_session_id, state)` | Đếm đơn đang chạy |
| `ORDER_ITEMS` | `CHECK(quantity BETWEEN 1 AND 99)`, `CHECK(price_snapshot > 0)` | BR-25 |
| `PRODUCT_SIZES` | `CHECK(price > 0)` | BR-10 |
| `PRODUCTS` | `CHECK(stock_quantity IS NULL OR stock_quantity >= 0)` | BR-16 |
| `BILLS` | `UNIQUE(table_session_id) WHERE status IN ('Pending','Paid')` | BR-43 |
| `BILLS` | `CHECK(discount_amount + adjustment_amount <= subtotal)`, `CHECK(total >= 0)` | BR-47 |
| `PAYMENTS` | `UNIQUE(bill_id)` | BR-44 |
| `COUPONS` | `UNIQUE(UPPER(code))`, `CHECK(remaining_uses BETWEEN 0 AND total_uses)` | BR-53 |
| Tất cả FK | `ON DELETE RESTRICT` | GP-2 |

### 7.3 Enum (C#)

```csharp
public enum UserRole       { Staff, Admin }
public enum TableStatus    { Empty, Serving, Locked }
public enum SessionStatus  { Open, Locked, Closed }
public enum ProductStatus  { Active, OutOfStock, Discontinued }
public enum OrderState     { Preparing, Ready, Completed, Cancelled }
public enum BillStatus     { Pending, Paid, Cancelled }
public enum PaymentMethod  { Cash, BankTransfer }
public enum DiscountType   { Percentage, FixedAmount }
public enum IceLevel       { None, Less, Normal, Extra }
```

Enum lưu dạng **chuỗi** trong CSDL (`HasConversion<string>()`).

---

## 8. Đặc tả API

### 8.1 Quy ước

- Base URL: `/api`. Định dạng JSON, tên trường `camelCase`.
- Xác thực: header `Authorization: Bearer <jwt>`. Mọi endpoint trừ `POST /api/auth/login` đều yêu cầu đăng nhập.
- Cột **Quyền**: `S` = Staff + Admin, `A` = chỉ Admin.
- Thời gian trả về dạng ISO 8601 có offset (`2026-12-11T13:00:00+07:00`).
- Danh sách có phân trang: `?page=1&pageSize=20`, trả `{ items, page, pageSize, totalCount }`.
- Các thao tác cập nhật dễ xung đột gửi kèm `rowVersion` (base64) nhận được từ lần đọc trước.

### 8.2 Định dạng lỗi (RFC 7807 Problem Details)

```json
{
  "type": "https://cafehub/errors/business-rule",
  "title": "Không thể tạo đơn",
  "status": 409,
  "code": "PRODUCT_NOT_AVAILABLE",
  "detail": "Món 'Trà đào' đang Tạm hết.",
  "traceId": "00-abc..."
}
```

| HTTP | Khi nào | Exception (Domain/Application) |
| --- | --- | --- |
| 400 | Dữ liệu sai định dạng / vi phạm validation | `ValidationException` |
| 401 | Chưa đăng nhập, token hết hạn, `tokenVersion` cũ | — |
| 403 | Đăng nhập rồi nhưng không đủ quyền | — |
| 404 | Không tìm thấy | `NotFoundException` |
| 409 | Vi phạm quy tắc nghiệp vụ / xung đột đồng thời | `BusinessRuleException`, `DbUpdateConcurrencyException` |
| 423 | Tài khoản đang bị khóa tạm | `AccountLockedException` |

**Mã lỗi nghiệp vụ (`code`)**: `INVALID_CREDENTIALS`, `ACCOUNT_LOCKED`, `ACCOUNT_DISABLED`, `CANNOT_MODIFY_SELF`, `LAST_ADMIN`, `TABLE_NOT_EMPTY`, `TABLE_LOCKED`, `SESSION_NOT_OPEN`, `SESSION_LOCKED`, `SESSION_HAS_ORDERS`, `ORDERS_STILL_RUNNING`, `TOO_MANY_PREPARING_ORDERS`, `NOT_ACCEPTING_ORDERS`, `PRODUCT_NOT_AVAILABLE`, `TOPPING_NOT_ALLOWED`, `INSUFFICIENT_STOCK`, `INVALID_STATE_TRANSITION`, `REASON_REQUIRED`, `BILL_NOT_PENDING`, `COUPON_INVALID`, `COUPON_EXHAUSTED`, `COUPON_IN_USE`, `ADJUSTMENT_EXCEEDS_SUBTOTAL`, `CONCURRENCY_CONFLICT`.

### 8.3 Danh sách endpoint

#### Auth — `AuthController`

| Method | Path | Quyền | Mô tả |
| --- | --- | --- | --- |
| POST | `/api/auth/login` | Public | Đăng nhập → `{ accessToken, expiresAt, user }` |
| GET | `/api/auth/me` | S | Thông tin người dùng hiện tại |
| POST | `/api/auth/change-password` | S | `{ currentPassword, newPassword }` |

#### Users — `UsersController`

| Method | Path | Quyền | Mô tả |
| --- | --- | --- | --- |
| GET | `/api/users` | A | Danh sách tài khoản |
| POST | `/api/users` | A | `{ username, fullName, password, role }` |
| PUT | `/api/users/{id}` | A | Sửa tên, quyền |
| POST | `/api/users/{id}/disable` | A | Vô hiệu hóa (buộc đăng xuất) |
| POST | `/api/users/{id}/enable` | A | Mở lại |
| POST | `/api/users/{id}/reset-password` | A | `{ newPassword }` |
| DELETE | `/api/users/{id}` | A | Chỉ khi chưa từng thao tác (BR-06) |

#### Menu — `MenuController`

| Method | Path | Quyền | Mô tả |
| --- | --- | --- | --- |
| GET | `/api/menu` | S | Thực đơn đang bán (gồm size, topping) — dùng cho màn hình quầy |
| GET/POST | `/api/categories` | S / A | Xem / tạo danh mục |
| PUT/DELETE | `/api/categories/{id}` | A | Sửa / xóa danh mục |
| GET | `/api/products` | S | Tất cả sản phẩm, lọc `?categoryId&status&search` |
| GET | `/api/products/{id}` | S | Chi tiết |
| POST | `/api/products` | A | Tạo kèm danh sách size, toppingIds |
| PUT | `/api/products/{id}` | A | Sửa |
| PATCH | `/api/products/{id}/status` | S* | `{ status }` — Staff chỉ `Active`↔`OutOfStock`, Admin thêm `Discontinued` |
| POST | `/api/products/{id}/stock-adjustments` | S | `{ delta, reason }` (BR-16, BR-19) |
| GET/POST | `/api/toppings` | S / A | Xem / tạo topping |
| PUT | `/api/toppings/{id}` | A | Sửa |

#### Tables & Sessions — `TablesController`

| Method | Path | Quyền | Mô tả |
| --- | --- | --- | --- |
| GET | `/api/tables` | S | Sơ đồ bàn + phiên đang mở (id, giờ mở, số đơn, tạm tính) |
| POST | `/api/tables` | A | `{ number, area }` |
| PUT | `/api/tables/{id}` | A | Sửa |
| POST | `/api/tables/{id}/lock` · `/unlock` | A | Tạm khóa / mở khóa |
| POST | `/api/tables/{id}/sessions` | S | Mở phiên → `201 { sessionId }` |
| GET | `/api/sessions/open` | S | Danh sách phiên đang mở (cảnh báo cuối ngày) |
| GET | `/api/sessions/{id}` | S | Chi tiết phiên + đơn + tạm tính |
| POST | `/api/sessions/{id}/transfer` | S | `{ targetTableId }` |
| POST | `/api/sessions/{id}/merge` | S | `{ targetSessionId }` — gộp phiên `{id}` vào phiên đích |
| POST | `/api/sessions/{id}/close` | S | Đóng phiên rỗng (BR-23b) |

#### Orders — `OrdersController`

| Method | Path | Quyền | Mô tả |
| --- | --- | --- | --- |
| POST | `/api/sessions/{sessionId}/orders` | S | Tạo đơn. Header `Idempotency-Key` bắt buộc |
| GET | `/api/orders?state=Preparing,Ready` | S | Hàng đợi pha chế |
| GET | `/api/orders/{id}` | S | Chi tiết |
| POST | `/api/orders/{id}/ready` | S | `{ rowVersion }` |
| POST | `/api/orders/{id}/complete` | S | `{ rowVersion }` |
| POST | `/api/orders/{id}/cancel` | S* | `{ reason, rowVersion }` — Staff chỉ khi `Preparing` |

**Ví dụ tạo đơn**

```http
POST /api/sessions/5f0c.../orders
Idempotency-Key: 7b8e2f3a-1c4d-4e5f-9a0b-123456789abc
Content-Type: application/json

{
  "note": "Ít ngọt giúp",
  "items": [
    { "productId": "a1...", "productSizeId": "b2...", "quantity": 2,
      "toppingIds": ["c3..."], "sugarLevel": 50, "iceLevel": "Less" },
    { "productId": "d4...", "productSizeId": "e5...", "quantity": 1,
      "toppingIds": [], "sugarLevel": 100, "iceLevel": "Normal" }
  ]
}
```

```json
201 Created
{
  "id": "f6...",
  "sessionId": "5f0c...",
  "state": "Preparing",
  "createdAt": "2026-12-11T13:05:00+07:00",
  "createdBy": "nv01",
  "items": [
    { "productName": "Trà sữa", "sizeName": "M", "unitPrice": 40000,
      "quantity": 2, "toppings": [{ "name": "Trân châu", "price": 5000 }],
      "lineTotal": 80000 }
  ],
  "total": 110000,
  "rowVersion": "AAAAAAAAB9E="
}
```

#### Bills — `BillsController`

| Method | Path | Quyền | Mô tả |
| --- | --- | --- | --- |
| POST | `/api/sessions/{sessionId}/bill` | S | Bắt đầu thu tiền → tạo `Bill Pending`, khóa phiên |
| GET | `/api/bills/{id}` | S | Chi tiết hóa đơn (dòng món gộp từ các đơn) |
| POST | `/api/bills/{id}/coupon` | S | `{ code }` — áp mã |
| DELETE | `/api/bills/{id}/coupon` | S | Gỡ mã, trả lượt |
| POST | `/api/bills/{id}/adjustment` | A | `{ amount, reason }` |
| POST | `/api/bills/{id}/pay` | S | `{ method, cashReceived?, rowVersion }` → `Paid`, đóng phiên |
| POST | `/api/bills/{id}/cancel` | S | Hủy thu tiền, mở khóa phiên |
| GET | `/api/bills?from&to&status` | A | Lịch sử hóa đơn |

#### Coupons — `CouponsController` (P2)

| Method | Path | Quyền | Mô tả |
| --- | --- | --- | --- |
| GET | `/api/coupons` | A | Danh sách |
| POST | `/api/coupons` | A | Tạo |
| PUT | `/api/coupons/{id}` | A | Sửa (chỉ khi chưa dùng — BR-54) |
| POST | `/api/coupons/{id}/activate` · `/deactivate` | A | Bật / tắt |

#### Reports — `ReportsController`

| Method | Path | Quyền | Mô tả |
| --- | --- | --- | --- |
| GET | `/api/reports/revenue?from&to&groupBy=day` | A | FR-RPT-01 |
| GET | `/api/reports/top-products?from&to&top=10` | A | FR-RPT-02 |
| GET | `/api/reports/cancellations?from&to` | A | FR-RPT-03 |
| GET | `/api/reports/low-stock` | A | FR-RPT-04 |

#### Settings & Audit

| Method | Path | Quyền | Mô tả |
| --- | --- | --- | --- |
| GET | `/api/settings` | A | Toàn bộ cấu hình |
| PUT | `/api/settings/{key}` | A | `{ value }` |
| GET | `/api/audit-logs?userId&entity&action&from&to` | A | Chỉ đọc |

#### Thời gian thực (P2)

SignalR hub `/hubs/orders` (yêu cầu đăng nhập), phát: `OrderCreated`, `OrderStateChanged`, `TableStatusChanged`, `BillPaid`. Nếu chưa làm, client tự làm mới (polling) mỗi 10 giây ở màn hình quầy và pha chế.

---

## 9. Giao diện người dùng

Client React chỉ dùng nội bộ. **Không có màn hình nào cho khách.**

| Màn hình | Route | Quyền | Nội dung chính |
| --- | --- | --- | --- |
| Đăng nhập | `/login` | Public | Username, mật khẩu, thông báo khóa tạm |
| Sơ đồ bàn | `/tables` | S | Lưới bàn theo khu vực, màu theo trạng thái, giờ mở, tạm tính; cảnh báo phiên mở quá lâu |
| Chi tiết phiên | `/sessions/:id` | S | Danh sách đơn + trạng thái, nút Gọi thêm, Chuyển bàn, Gộp bàn, Thu tiền, Đóng phiên |
| Nhập đơn (quầy) | `/sessions/:id/order` | S | Danh mục, lưới món (món không `Active` hiện mờ, không bấm được), hộp chọn size/topping/đường/đá/SL, giỏ tạm, nút Gửi (khóa khi đang gửi) |
| Hàng đợi pha chế | `/kitchen` | S | Cột `Preparing` / `Ready`, nút Sẵn sàng / Hoàn tất / Hủy |
| Thu tiền | `/bills/:id` | S | Bảng món, mã giảm giá, giảm trừ (chỉ Admin thấy), chọn hình thức, tiền khách đưa → tiền thối, Xác nhận / Hủy |
| Quản lý thực đơn | `/admin/menu` | A (Staff chỉ bật/tắt còn hàng, nhập kho) | CRUD danh mục, món, size, topping, tồn kho |
| Quản lý bàn | `/admin/tables` | A | CRUD bàn, khóa bàn |
| Tài khoản | `/admin/users` | A | CRUD tài khoản, khóa, đổi quyền |
| Mã giảm giá | `/admin/coupons` | A | CRUD mã |
| Báo cáo | `/admin/reports` | A | Doanh thu, món bán chạy, tỷ lệ hủy, tồn thấp |
| Cấu hình & Nhật ký | `/admin/settings`, `/admin/audit` | A | Bảng cấu hình, bảng nhật ký có lọc |

Yêu cầu UI: hiển thị tiền dạng `110.000 ₫`; mọi hành động hủy/giảm trừ có hộp thoại xác nhận và ô lý do; ẩn chức năng không có quyền (nhưng **máy chủ vẫn kiểm tra** — ẩn nút không thay cho phân quyền).

---

## 10. Yêu cầu phi chức năng

| Mã | Loại | Yêu cầu |
| --- | --- | --- |
| NFR-01 | Bảo mật | JWT ký HMAC-SHA256, hết hạn 8 giờ (một ca). Secret đọc từ biến môi trường, không commit. |
| NFR-02 | Bảo mật | Mật khẩu BCrypt (work factor ≥ 11), độ dài tối thiểu 8. |
| NFR-03 | Bảo mật | Mọi endpoint mặc định `[Authorize]`; phân quyền bằng policy theo role. CORS chỉ cho origin của client. |
| NFR-04 | Toàn vẹn | Các thao tác nhiều bước (tạo đơn + trừ kho, hủy + cộng kho, thanh toán + đóng phiên + trả bàn, gộp bàn) chạy trong **một transaction**. |
| NFR-05 | Đồng thời | Optimistic concurrency (`row_version`) cho `Order`, `TableSession`, `CafeTable`, `Bill`, `Coupon`, `Product`. Xung đột → `409 CONCURRENCY_CONFLICT`. |
| NFR-06 | Hiệu năng | API phản hồi < 500 ms (p95) với 30 bàn, 20 người dùng đồng thời. |
| NFR-07 | Khả dụng | Chạy bằng `docker compose up` (API + CSDL + client). |
| NFR-08 | Kiểm thử | Domain layer có unit test cho toàn bộ bảng chuyển trạng thái và công thức tính tiền; độ phủ Domain ≥ 80%. |
| NFR-09 | CI | GitHub Actions chạy `dotnet build`, `dotnet test`, `npm run build` trên mỗi pull request. |
| NFR-10 | Nhật ký lỗi | Middleware bắt exception, trả Problem Details, ghi log có `traceId`; không lộ stack trace ra client ở môi trường Production. |
| NFR-11 | Đa ngôn ngữ | Giao diện và thông báo lỗi bằng tiếng Việt; tên lớp, API, cột CSDL bằng tiếng Anh. |

---

## 11. Kiến trúc và mẫu thiết kế

### 11.1 Kiến trúc phân lớp (Clean Architecture)

```mermaid
flowchart LR
    Client["React client"] -->|HTTP/JSON| Api["CafeHub.Api"]
    Api --> App["CafeHub.Application"]
    App --> Domain["CafeHub.Domain"]
    Infra["CafeHub.Infrastructure"] -.cài đặt interface.-> App
    Infra --> DB[("CSDL")]
```

- **Domain**: thực thể, enum, quy tắc (State), `BillCalculator`, exception nghiệp vụ. Không tham chiếu project nào.
- **Application**: service theo use case, DTO, interface (`IAppDbContext`, `IClock`, `ITokenService`, `IPasswordHasher`, `IOrderNotifier`, `IAuditLogger`, `ISettingsProvider`).
- **Infrastructure**: EF Core `AppDbContext`, cấu hình bảng, seed, JWT, BCrypt, SignalR notifier.
- **Api**: controller mỏng, middleware lỗi, cấu hình DI, Swagger.

### 11.2 Mẫu thiết kế

| Mẫu | Áp dụng | Ghi chú cài đặt |
| --- | --- | --- |
| **State** | `Order` | Các phương thức `MarkReady()`, `Complete()`, `Cancel(reason, actorRole)` tự kiểm tra trạng thái hiện tại; chuyển sai ném `BusinessRuleException(INVALID_STATE_TRANSITION)`. Có thể dùng bảng chuyển trạng thái hoặc lớp `IOrderState` riêng. |
| **Strategy** | Tính giảm giá | `IDiscountStrategy` với `PercentageDiscount`, `FixedAmountDiscount`; chọn theo `Coupon.Type`. |
| **Observer** | Thông báo đổi trạng thái | `Order` phát domain event; `IOrderNotifier` (SignalR / no-op) nhận và đẩy cho quầy/pha chế. |
| **Repository / Unit of Work** | Truy xuất dữ liệu | `IAppDbContext` đóng vai trò UoW; nghiệp vụ không phụ thuộc EF cụ thể. |

Topping chỉ cộng giá → dùng danh sách trong `OrderItem`, **không cần Decorator**.

---

## 12. Tiêu chí nghiệm thu và kịch bản kiểm thử

### 12.1 Luồng nghiệm thu chính (P0)

Chạy được trọn trên Swagger **và** trên giao diện React:

1. Admin đăng nhập → tạo tài khoản `nv01` (Staff), tạo danh mục, 3 món (có size, topping), 5 bàn.
2. `nv01` đăng nhập → mở phiên Bàn 01 → bàn chuyển `Serving`.
3. Nhập đơn 1 (2 món) → đơn `Preparing`, giá do máy chủ tính đúng.
4. Gọi thêm đơn 2 → phiên có 2 đơn.
5. Đơn 1: Sẵn sàng → Hoàn tất. Đơn 2: hủy với lý do "khách đổi ý".
6. Thu tiền → hóa đơn chỉ gồm đơn 1 → thanh toán tiền mặt → phiên `Closed`, bàn `Empty`.
7. Admin xem báo cáo ngày → doanh thu đúng bằng hóa đơn vừa thu; tỷ lệ hủy 50%.

### 12.2 Kiểm thử lạm dụng (bắt buộc pass trước khi nộp)

| # | Cách lợi dụng | Kết quả bắt buộc | Quy tắc |
| --- | --- | --- | --- |
| T01 | Thêm trường `price` / `unitPrice` vào request tạo đơn | Bị bỏ qua, giá tính lại từ dữ liệu sản phẩm | GP-1, BR-24 |
| T02 | Gửi `quantity = 0`, âm, 100, số thập phân | `400` | BR-25 |
| T03 | Gửi tạo đơn 2 lần cùng `Idempotency-Key` (kể cả gửi song song) | Chỉ 1 đơn, lần 2 trả lại đơn cũ | BR-26 |
| T04 | Chọn món `OutOfStock` / `Discontinued` / topping không thuộc món | `409`, không tạo đơn | BR-11, BR-13 |
| T05 | Tạo đơn khi phiên đang thu tiền (`Locked`) | `409 SESSION_LOCKED` | BR-42 |
| T06 | Staff hủy đơn `Completed` hoặc `Ready` | `409` / `403`; chỉ Admin giảm trừ trên hóa đơn có lý do | BR-31, BR-47 |
| T07 | Hai Staff cùng bấm xác nhận thu tiền một hóa đơn | Đúng 1 `Payment`; người sau `409` | BR-44, NFR-05 |
| T08 | Hai Staff cùng chuyển trạng thái / hủy một đơn | Người đầu thắng; người sau `409` | BR-33 |
| T09 | Hai Staff cùng mở phiên cho một bàn | Đúng 1 phiên; người sau `409` | BR-20 |
| T10 | Đặt món vượt tồn kho / hai đơn đồng thời cùng lấy phần tồn cuối | Không bao giờ âm kho; đơn thiếu bị từ chối | BR-16 |
| T11 | Staff gọi API chỉ dành cho Admin (giảm trừ, tạo user, báo cáo) | `403` | Ma trận 3.3 |
| T12 | Dùng token cũ sau khi bị Admin khóa / đổi quyền | `401` ngay request kế tiếp | BR-03 |
| T13 | Đăng nhập sai 5 lần | Lần 6 bị `423`, mở lại sau 15 phút | BR-02 |
| T14 | Admin tự khóa mình / hạ quyền Admin cuối cùng | `409` | BR-04, BR-05 |
| T15 | Thu tiền khi còn đơn `Preparing` | `409 ORDERS_STILL_RUNNING` | BR-41 |
| T16 | Áp mã đã hết lượt / hết hạn / đơn chưa đủ tối thiểu; nhiều người áp mã còn 1 lượt cùng lúc | `409`; không vượt tổng lượt | BR-51, BR-53 |
| T17 | Hủy thu tiền sau khi áp mã | Lượt được trả lại, phiên `Open` | BR-53, BR-42 |
| T18 | Giảm trừ lớn hơn phần còn lại của hóa đơn | `409 ADJUSTMENT_EXCEEDS_SUBTOTAL` | BR-47 |
| T19 | Gọi API sửa/xóa nhật ký | Không tồn tại endpoint (`404`/`405`) | BR-61 |
| T20 | Sửa giá món sau khi đã có đơn | Đơn và hóa đơn cũ giữ nguyên giá cũ | BR-15 |

### 12.3 Unit test tối thiểu (Domain)

- `Order`: mọi cặp chuyển trạng thái trong bảng 5.1 (hợp lệ và không hợp lệ), hủy thiếu lý do, Staff hủy `Ready`.
- `OrderItem.LineTotal()`: có/không topping, số lượng biên 1 và 99.
- `BillCalculator`: bỏ đơn hủy, mã %, mã cố định, `MaxDiscount`, làm tròn xuống, giảm trừ, tổng không âm.
- `TableSession`: mở khi bàn không trống, chuyển sang bàn không trống, gộp với chính mình, đóng phiên có đơn.
- `Coupon`: hết hạn, hết lượt, chưa đủ tối thiểu, giá trị % ngoài 1–100.

---

## 13. Các quyết định đã chốt để gỡ mâu thuẫn

Các tài liệu gốc có một số điểm chưa khớp nhau. Spec chốt như sau (nhóm có thể đổi lại, nhưng phải cập nhật spec):

| # | Mâu thuẫn trong tài liệu gốc | Spec chốt |
| --- | --- | --- |
| D1 | `nghiep-vu.md` §4: "tối đa 3 đơn **Chờ xác nhận**", nhưng đơn không còn trạng thái Chờ xác nhận | Đổi thành tối đa **3 đơn `Preparing`** cùng lúc mỗi phiên; vượt thì **từ chối** (`409`), cấu hình được |
| D2 | §4 "có lý do khi đơn đã qua bước pha chế" vs bảng §6 "bắt buộc lý do" khi hủy `Preparing` | Hủy **luôn bắt buộc lý do** |
| D3 | `use-case.md` nhắc "cấu hình phí" nhưng hệ thống không có loại phí nào | Bỏ "phí"; cấu hình gồm các khóa ở Mục 4.10 |
| D4 | `use-case.md` có "tạm ngưng nhận đơn" nhưng nghiệp vụ không mô tả | Thêm cấu hình `Order.AcceptingOrders` (BR-28) |
| D5 | Giảm trừ của Admin không có cột trong `BILLS` | Thêm `adjustment_amount`, `adjustment_reason`, `adjusted_by_user_id` |
| D6 | "Hủy thu tiền" và "khóa phiên khi bắt đầu thu" cần trạng thái hóa đơn, ERD không có | Thêm `BILLS.status` (`Pending/Paid/Cancelled`); quan hệ phiên–hóa đơn thành 1–n với tối đa một hóa đơn chưa hủy |
| D7 | Chặn bấm trùng, khóa tạm khi sai mật khẩu, buộc đăng xuất ngay, xung đột đồng thời — ERD thiếu cột | Thêm `idempotency_key`, `failed_login_count`, `lockout_until`, `token_version`, `row_version` |
| D8 | Coupon có "thời gian hiệu lực" nhưng ERD thiếu cột | Thêm `valid_from`, `valid_to` |
| D9 | "Đóng phiên không có đơn nào" — chưa rõ nếu mọi đơn đều bị hủy | Cho phép đóng không thanh toán khi không có đơn hoặc **mọi đơn đều `Cancelled`** |
| D10 | `USERS.is_locked` dùng chung cho khóa tạm và khóa bởi Admin | Tách: `is_active` (Admin khóa/vô hiệu hóa) và `lockout_until` (khóa tạm tự động) |
| D11 | Class diagram thiếu `merged_into_session_id`, `BillStatus` | Bổ sung theo ERD ở Mục 7 |
| D12 | Cấu hình không có bảng lưu | Thêm bảng `SYSTEM_SETTINGS` |
| D13 | "Cuối ngày không được để phiên nào còn mở" — chưa rõ cơ chế | Hệ thống **cảnh báo**, không tự đóng (BR-23c) |

---

## 14. Kế hoạch triển khai và phân công

### 14.1 Phân công (nhóm 3 người)

| Người | Mảng | Yêu cầu phụ trách | Màn hình |
| --- | --- | --- | --- |
| 1 (trưởng nhóm) | Khung dự án, đăng nhập, phân quyền, thực đơn, tồn kho, cấu hình | FR-AUTH, FR-MENU, FR-STOCK, FR-CFG, FR-AUD | Đăng nhập, Quản lý thực đơn, Tài khoản, Cấu hình |
| 2 | Bàn, phiên, nhập đơn, trạng thái đơn | FR-TABLE, FR-ORDER, FR-OST | Sơ đồ bàn, Chi tiết phiên, Nhập đơn, Hàng đợi pha chế |
| 3 | Hóa đơn, thanh toán, mã giảm giá, báo cáo | FR-BILL, FR-CPN, FR-RPT | Thu tiền, Mã giảm giá, Báo cáo |

Docker, CI, seed dữ liệu mẫu: cả nhóm cùng làm ở bước Dựng khung. Người 1 hỗ trợ màn hình quầy khi xong thực đơn; người 3 hỗ trợ test cho `Order`.

### 14.2 Lộ trình

```mermaid
flowchart LR
    A["1. Chốt đề + spec"] --> B["2. Dựng khung"]
    B --> C["3. Domain + unit test"]
    C --> D["4. API + Swagger"]
    D --> E["5. React"]
    E --> F["6. Hoàn thiện"]
```

| Bước | Việc | Tiêu chí xong |
| --- | --- | --- |
| 1 | Chốt spec, trả lời Mục 15 | Cả nhóm đồng ý tên lớp, API, phạm vi P2 |
| 2 | Solution 4 project + tests, CSDL, Docker, CI | `dotnet build` và CI xanh trên máy mọi người |
| 3 | Thực thể, enum, State, `BillCalculator` | Unit test 12.3 xanh |
| 4 | Service, controller, phân quyền, middleware lỗi | Chạy được luồng 12.1 trên Swagger |
| 5 | Màn hình Mục 9 | Chạy được luồng 12.1 trên giao diện |
| 6 | Chạy bảng 12.2, README, Docker, video | 20/20 kịch bản T01–T20 pass |

### 14.3 Quy ước Git

- `main` để nộp, `develop` để ghép, mỗi việc một nhánh `feature/<mssv>-<viec>`.
- Gộp bằng pull request, một người khác review; CI phải xanh.
- Commit nhỏ, thường xuyên, tự commit phần của mình. Không commit `.env`.
- Commit/PR nên ghi mã yêu cầu liên quan, ví dụ `feat(order): chặn tạo đơn khi phiên Locked [BR-42]`.

---

## 15. Câu hỏi còn mở

- [ ] Đề bài có tài liệu đặc tả riêng không? Nếu có, ưu tiên theo đề và cập nhật spec.
- [ ] Có giữ mã giảm giá (P2, Mục 4.8) không? Nếu bỏ: xóa bảng `COUPONS`, cột `coupon_id`, `discount_amount`, Strategy pattern vẫn có thể minh họa bằng cách khác.
- [ ] Một quán hay tính tới nhiều chi nhánh sau này? (Nếu có: thêm `branch_id` vào `CAFE_TABLES`, `USERS`, `PRODUCTS`.)
- [ ] Chọn CSDL: SQL Server hay PostgreSQL? (Ảnh hưởng cú pháp filtered index và kiểu `row_version`.)
- [ ] Có làm thông báo thời gian thực (SignalR) hay dùng polling?
- [ ] Giới hạn D1 (3 đơn `Preparing`): **từ chối** hay chỉ **cảnh báo** như `use-case.md` mô tả?
