namespace CafeHub.Domain.Enums;

/// <summary>Trạng thái đơn. Đơn do Nhân viên nhập nên khởi tạo thẳng ở Preparing (không có "Chờ xác nhận").</summary>
public enum OrderState
{
    Preparing,
    Ready,
    Completed,
    Cancelled
}
