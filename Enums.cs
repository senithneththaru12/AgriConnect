namespace AgriConnect.Shared;

/// <summary>Role names used in JWT tokens and [Authorize(Roles = ...)] attributes.</summary>
public static class Roles
{
    public const string Admin = "Admin";
    public const string Farmer = "Farmer";
    public const string Supplier = "Supplier";
    public const string Officer = "Officer";

    public static readonly string[] All = [Admin, Farmer, Supplier, Officer];
}

/// <summary>Lifecycle of a farmer's supply request across Farmer, Supplier and Officer services.</summary>
public enum SupplyRequestStatus
{
    Submitted,   // waiting for supplier quotations and officer verification
    Approved,    // approved by agriculture officer - farmer can now choose a quotation
    Rejected,    // rejected by agriculture officer
    Ordered,     // farmer confirmed an order with a supplier
    Completed,   // supplies delivered
    Cancelled    // cancelled by farmer
}

public enum QuotationStatus
{
    Pending,
    Accepted,
    Rejected,
    Withdrawn
}

public enum DeliveryStatus
{
    Scheduled,
    Dispatched,
    InTransit,
    Delivered,
    Cancelled
}

/// <summary>
/// Allowed delivery status transitions (state machine). Enforced by the Supplier service and
/// used by the client UI to show only valid next steps.
/// </summary>
public static class DeliveryRules
{
    private static readonly Dictionary<DeliveryStatus, DeliveryStatus[]> Allowed = new()
    {
        [DeliveryStatus.Scheduled] = [DeliveryStatus.Dispatched, DeliveryStatus.Cancelled],
        [DeliveryStatus.Dispatched] = [DeliveryStatus.InTransit, DeliveryStatus.Delivered, DeliveryStatus.Cancelled],
        [DeliveryStatus.InTransit] = [DeliveryStatus.Delivered, DeliveryStatus.Cancelled],
        [DeliveryStatus.Delivered] = [],
        [DeliveryStatus.Cancelled] = []
    };

    public static bool CanMove(DeliveryStatus from, DeliveryStatus to) => Allowed[from].Contains(to);
    public static DeliveryStatus[] NextSteps(DeliveryStatus from) => Allowed[from];
}

public enum VerificationStatus
{
    Pending,
    Approved,
    Rejected
}
