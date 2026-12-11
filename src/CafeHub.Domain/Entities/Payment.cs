using CafeHub.Domain.Common;
using CafeHub.Domain.Enums;

namespace CafeHub.Domain.Entities;

public class Payment : Entity
{
    public Guid BillId { get; private set; }
    public PaymentMethod Method { get; private set; }
    public long Amount { get; private set; }
    public DateTime PaidAt { get; private set; }
    public Guid ReceivedByUserId { get; private set; }

    private Payment() { }

    internal Payment(Guid billId, PaymentMethod method, long amount, Guid receivedByUserId, DateTime paidAt)
    {
        BillId = billId;
        Method = method;
        Amount = amount;
        ReceivedByUserId = receivedByUserId;
        PaidAt = paidAt;
    }
}
