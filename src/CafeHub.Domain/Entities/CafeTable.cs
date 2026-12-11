using CafeHub.Domain.Common;
using CafeHub.Domain.Enums;

namespace CafeHub.Domain.Entities;

public class CafeTable : Entity
{
    public string Number { get; private set; } = string.Empty;
    public string Area { get; private set; } = string.Empty;
    public TableStatus Status { get; private set; } = TableStatus.Empty;

    private CafeTable() { }

    public CafeTable(string number, string area)
    {
        Update(number, area);
    }

    public void Update(string number, string area)
    {
        Number = Guard.Required(number, "Số bàn", 20);
        Area = Guard.Required(area, "Khu vực", 50);
    }

    /// <summary>Mở phiên khi khách ngồi xuống (BR-21). Chỉ bàn Trống mới mở được.</summary>
    public TableSession OpenSession(Guid userId, DateTime now)
    {
        Occupy();
        return new TableSession(Id, userId, now);
    }

    internal void Occupy()
    {
        if (Status == TableStatus.Locked)
            throw new BusinessRuleException(ErrorCodes.TableLocked, $"Bàn {Number} đang tạm khóa.");
        if (Status != TableStatus.Empty)
            throw new BusinessRuleException(ErrorCodes.TableNotEmpty, $"Bàn {Number} đang có khách.");
        Status = TableStatus.Serving;
    }

    internal void Release()
    {
        Status = TableStatus.Empty;
    }

    /// <summary>Admin chỉ tạm khóa bàn đang Trống (BR-22).</summary>
    public void Lock()
    {
        if (Status != TableStatus.Empty)
            throw new BusinessRuleException(ErrorCodes.TableNotEmpty, "Chỉ tạm khóa được bàn đang Trống.");
        Status = TableStatus.Locked;
    }

    public void Unlock()
    {
        if (Status == TableStatus.Locked) Status = TableStatus.Empty;
    }
}
