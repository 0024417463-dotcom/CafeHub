namespace CafeHub.Domain.Common;

/// <summary>Mã lỗi nghiệp vụ trả về trong trường "code" của Problem Details (spec mục 8.2).</summary>
public static class ErrorCodes
{
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string Forbidden = "FORBIDDEN";
    public const string InvalidCredentials = "INVALID_CREDENTIALS";
    public const string AccountLocked = "ACCOUNT_LOCKED";
    public const string AccountDisabled = "ACCOUNT_DISABLED";
    public const string CannotModifySelf = "CANNOT_MODIFY_SELF";
    public const string LastAdmin = "LAST_ADMIN";
    public const string UserHasActivity = "USER_HAS_ACTIVITY";
    public const string DuplicateUsername = "DUPLICATE_USERNAME";
    public const string DuplicateTableNumber = "DUPLICATE_TABLE_NUMBER";
    public const string DuplicateCouponCode = "DUPLICATE_COUPON_CODE";
    public const string TableNotEmpty = "TABLE_NOT_EMPTY";
    public const string TableLocked = "TABLE_LOCKED";
    public const string SessionNotOpen = "SESSION_NOT_OPEN";
    public const string SessionLocked = "SESSION_LOCKED";
    public const string SessionHasOrders = "SESSION_HAS_ORDERS";
    public const string OrdersStillRunning = "ORDERS_STILL_RUNNING";
    public const string NoCompletedOrders = "NO_COMPLETED_ORDERS";
    public const string TooManyPreparingOrders = "TOO_MANY_PREPARING_ORDERS";
    public const string NotAcceptingOrders = "NOT_ACCEPTING_ORDERS";
    public const string ProductNotAvailable = "PRODUCT_NOT_AVAILABLE";
    public const string ToppingNotAllowed = "TOPPING_NOT_ALLOWED";
    public const string InsufficientStock = "INSUFFICIENT_STOCK";
    public const string InvalidStateTransition = "INVALID_STATE_TRANSITION";
    public const string ReasonRequired = "REASON_REQUIRED";
    public const string BillNotPending = "BILL_NOT_PENDING";
    public const string CouponInvalid = "COUPON_INVALID";
    public const string CouponExhausted = "COUPON_EXHAUSTED";
    public const string CouponInUse = "COUPON_IN_USE";
    public const string AdjustmentExceedsSubtotal = "ADJUSTMENT_EXCEEDS_SUBTOTAL";
    public const string ConcurrencyConflict = "CONCURRENCY_CONFLICT";
    public const string InUse = "IN_USE";
}
