# CafeHub — Đặc tả nghiệp vụ (bản thu hẹp: chỉ tại bàn, không có khách trong hệ thống)

## 1. Phạm vi và vai trò

CafeHub phục vụ **một quán cà phê duy nhất**, chỉ phục vụ **tại bàn**. Khách chọn món theo **menu giấy/bảng tại quán** (ngoài hệ thống), nói trực tiếp với Nhân viên; khách **không thao tác lên hệ thống dưới bất kỳ hình thức nào** — không QR, không app, không tài khoản. Hệ thống chỉ có hai vai trò đăng nhập: **Nhân viên** và **Quản trị**.

Các con số (phí, hạn mức, thời gian) là giá trị đề xuất, Quản trị đổi được trong cấu hình hệ thống.

**Ngoài phạm vi (không làm trong bản này):** đặt hàng online, giao hàng, đến lấy, tài khoản/đăng nhập của khách, QR/menu điện tử cho khách tự xem, điểm thưởng, đánh giá món, nhiều chi nhánh, đặt bàn trước, tách hóa đơn, kho nguyên liệu chi tiết, ca làm và lương.

Tiền tính bằng VND, số nguyên. Giờ tính theo giờ Việt Nam.

### Bốn nguyên tắc áp dụng cho mọi chức năng

1. Máy chủ tự tính giá, phí, giảm giá và tự kiểm tra quyền. Nhân viên không tự gõ giá tay.
2. Không xóa cứng dữ liệu đã phát sinh giao dịch (đơn, hóa đơn).
3. Mọi thay đổi về tiền, kho, trạng thái, quyền đều ghi nhật ký (ai, lúc nào, trước, sau, lý do).
4. Việc gì không được cho phép trong tài liệu thì mặc định bị cấm.

## 2. Tài khoản (Nhân viên, Quản trị)

- Chỉ có hai vai trò: **Nhân viên** và **Quản trị**. Không có vai trò Khách.
- Tài khoản Nhân viên chỉ do Quản trị tạo (đăng nhập bằng tên đăng nhập + mật khẩu nội bộ).
- Đăng nhập sai 5 lần thì khóa tạm 15 phút.
- Đổi quyền hoặc khóa tài khoản có hiệu lực ngay (phiên đăng nhập hiện tại bị buộc đăng xuất).
- Quản trị không tự khóa mình. Hệ thống luôn còn ít nhất một Quản trị.
- Chỉ vô hiệu hóa (không xóa cứng) tài khoản đã từng thao tác trên đơn/hóa đơn.

## 3. Bàn và phiên bàn

- Bàn có số, khu vực, trạng thái: **Trống**, **Đang phục vụ**, **Tạm khóa** (bảo trì, Quản trị đặt).
- Nhân viên **mở phiên** cho một bàn khi khách ngồi xuống. **Mỗi bàn tối đa một phiên đang mở** cùng lúc. Không có QR, không có mã phiên — phiên chỉ là một mốc "bàn này đang có khách, từ lúc nào" để gom các đơn gọi món lại với nhau cho tới khi thanh toán.
- Trong suốt phiên, Nhân viên có thể gọi món thêm nhiều lần (khách gọi thêm món sau).

## 4. Nhập đơn (toàn bộ do Nhân viên thao tác)

- Khách chọn món từ menu tại quán và nói với Nhân viên; Nhân viên chọn món/kích cỡ/topping/số lượng trên màn hình quầy rồi gửi.
- Mỗi lần gửi tạo một đơn (Order) gắn với phiên bàn. Bấm gửi hai lần liên tiếp chỉ tạo một đơn (chặn trùng).
- Mỗi phiên tối đa 3 đơn đang **Chờ xác nhận** cùng lúc, tránh Nhân viên gửi dồn nhầm.
- Vì chính Nhân viên là người nhập, đơn **tự động coi như đã xác nhận ngay khi tạo** — không cần bước "Chờ xác nhận" riêng của một người khác duyệt lại (xem bảng trạng thái mục 6, trạng thái khởi tạo là **Đang pha chế**).
- Huỷ đơn: chỉ Nhân viên/Quản trị huỷ, theo đúng bảng chuyển trạng thái (mục 6), có lý do khi đơn đã qua bước pha chế.
- Món đã mang ra mà sai/lỗi: chỉ **Quản trị** giảm trừ trực tiếp trên hóa đơn trước khi thu tiền, bắt buộc ghi lý do. Không hủy ngược đơn đã **Hoàn tất**.

## 5. Sản phẩm và tồn kho

- Mỗi sản phẩm thuộc một danh mục (Category), có ít nhất một kích cỡ (ProductSize) với giá lớn hơn 0.
- Đồ uống có thể chọn topping (Topping, có giá riêng), mức đường, mức đá (miễn phí, không ảnh hưởng giá).
- Trạng thái sản phẩm: **Đang bán**, **Tạm hết**, **Ngừng bán**. Chỉ món Đang bán mới nhập được vào đơn — hệ thống chặn Nhân viên chọn nhầm món đã tắt bán.
- Mỗi dòng đơn (OrderItem) lưu lại bản chụp tên, kích cỡ, topping, giá tại thời điểm đặt — sửa sản phẩm sau đó không làm đổi các đơn cũ.
- Tồn kho bản đơn giản: với hàng đóng gói (hạt, bột cà phê) quản lý theo số lượng, không bao giờ âm; với đồ pha chế chỉ bật/tắt "còn hàng". Trừ kho ngay khi đơn được tạo. Đơn bị hủy thì tự cộng lại kho. Nhập/chỉnh kho bằng tay phải ghi lý do.

## 6. Trạng thái đơn (Order)

Đơn do Nhân viên tạo nên không cần bước chờ người khác xác nhận; đơn khởi tạo thẳng ở **Đang pha chế**. Đơn chỉ chuyển trạng thái theo đúng bảng dưới đây. Hai người thao tác cùng lúc trên một đơn thì người đến trước thắng, người sau nhận lỗi.

| Từ | Đến | Ai thực hiện | Điều kiện |
| --- | --- | --- | --- |
| (tạo đơn) | Đang pha chế | Nhân viên, Quản trị | Món còn bán, đủ kho, tự tính giá và trừ kho |
| Đang pha chế | Sẵn sàng | Nhân viên, Quản trị | Đã pha/chế biến xong |
| Đang pha chế | Đã hủy | Nhân viên, Quản trị | Bắt buộc lý do (ví dụ nhập nhầm, khách đổi ý), cộng lại kho |
| Sẵn sàng | Hoàn tất | Nhân viên, Quản trị | Đã mang món ra bàn |
| Sẵn sàng | Đã hủy | Quản trị | Lỗi phía quán, bắt buộc lý do |

**Hoàn tất** và **Đã hủy** là trạng thái cuối, không mở lại.

## 7. Chuyển bàn, gộp bàn, thanh toán (hóa đơn)

- Nhân viên chuyển một phiên sang bàn **Trống**, hoặc gộp hai phiên chưa thanh toán làm một. Các đơn đi theo phiên mới.
- **Hóa đơn (Bill) = tổng các đơn không bị hủy** trong phiên. Mã giảm giá (nếu dùng mục 8) áp dụng một lần cho cả hóa đơn.
- Chỉ được thanh toán khi mọi đơn trong phiên đã **Hoàn tất** hoặc **Đã hủy** (không còn đơn đang chạy).
- Khi bắt đầu thu tiền, phiên bị khóa (không nhận thêm đơn mới); hủy thao tác thu tiền thì mở khóa lại.
- Thanh toán **tiền mặt** hoặc **chuyển khoản tại quầy** (không qua cổng thanh toán online), đủ một lần. Trả xong thì đóng phiên, bàn về **Trống**.
- Doanh thu chỉ ghi nhận khi hóa đơn đã thu đủ tiền.
- Phiên không có đơn nào thì Nhân viên đóng ngay, không cần thanh toán. Cuối ngày không được để phiên nào còn mở.

## 8. Mã giảm giá (mở rộng, tùy chọn)

- Mỗi mã có: loại (% hoặc số tiền cố định), mức giảm tối đa, đơn tối thiểu, thời gian hiệu lực, tổng lượt dùng, bật/tắt. Do Nhân viên/Quản trị nhập tại quầy lúc thanh toán.
- Mã % từ 1 đến 100, làm tròn xuống đến đồng. Mỗi hóa đơn chỉ áp một mã.
- Trừ lượt ngay khi áp dụng vào hóa đơn đang thu tiền; hủy thu tiền thì trả lại lượt.
- Mã đã có người dùng thì không sửa giá trị, chỉ tắt và tạo mã mới.

## 9. Báo cáo

- Doanh thu = tiền hàng sau giảm giá của các hóa đơn đã thu đủ trong ngày/khoảng thời gian.
- Món bán chạy: tổng số lượng từng sản phẩm theo đơn Hoàn tất.
- Tỷ lệ hủy đơn, tồn kho thấp (hàng đóng gói dưới ngưỡng cấu hình).

## 10. Cấu hình

- Đổi phí, cấu hình chỉ áp dụng cho đơn mới, không ảnh hưởng đơn đang chạy.
- Nhật ký hệ thống (ai, lúc nào, hành động gì) không ai sửa hay xóa được.

## 11. Mẫu thiết kế đề xuất

| Mẫu | Dùng cho | Lợi ích |
| --- | --- | --- |
| State | Trạng thái đơn hàng | Chặn chuyển trạng thái sai ngay trong đối tượng |
| Strategy | Cách tính giảm giá (nếu làm mục 8) | Thêm loại giảm giá mới không sửa lớp cũ |
| Observer | Báo cho quầy/bếp khi đơn đổi trạng thái | Đơn hàng không phụ thuộc kênh thông báo |
| Repository | Truy xuất dữ liệu | Nghiệp vụ không phụ thuộc cơ sở dữ liệu |

Topping chỉ cộng giá nên dùng danh sách trong dòng đơn là đủ, **chưa cần Decorator**.

## 12. Kiểm tra lỗ hổng (test thủ công khi code xong)

| Cách lợi dụng | Kết quả bắt buộc |
| --- | --- |
| Nhân viên sửa giá trực tiếp trong request | Máy chủ bỏ qua, tự tính lại từ dữ liệu sản phẩm |
| Gửi số lượng âm, bằng 0 | Từ chối |
| Bấm gửi đơn hai lần liên tiếp | Chỉ tạo một đơn |
| Chọn món đã Tạm hết/Ngừng bán | Hệ thống chặn, không cho thêm vào đơn |
| Gọi thêm đúng lúc đang thu tiền | Phiên bị khóa, từ chối đơn mới |
| Nhân viên tự hủy món đã mang ra để gian lận | Không hủy được đơn Hoàn tất, chỉ Quản trị giảm trừ có lý do |
| Hai Nhân viên cùng thu tiền một bàn | Chỉ một lần thu thành công, người sau nhận lỗi |
| Hai Nhân viên cùng hủy/xác nhận một đơn | Người đến trước thắng, người sau nhận lỗi |

## 13. Cần nhóm/giảng viên chốt thêm

- [ ] Đề bài có tài liệu đặc tả riêng không? Nếu có, ưu tiên theo đề.
- [ ] Có cần giữ mã giảm giá (mục 8) không, hay bỏ luôn cho gọn?
- [ ] Một quán hay có tính tới nhiều chi nhánh sau này (ảnh hưởng thiết kế bảng Bàn)?
