namespace CafeHub.Domain.Common;

/// <summary>Không tìm thấy bản ghi → HTTP 404.</summary>
public class NotFoundException : Exception
{
    public NotFoundException(string entityName, object key)
        : base($"Không tìm thấy {entityName} ({key}).") { }

    public NotFoundException(string message) : base(message) { }
}
