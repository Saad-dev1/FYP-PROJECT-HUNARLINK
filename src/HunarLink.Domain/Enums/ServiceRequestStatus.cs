namespace HunarLink.Domain.Enums;

/// <summary>
/// Job lifecycle for a ServiceRequest. Must progress strictly in this order
/// (SRS UC-7 business rule: Assigned → InProgress → Completed).
/// </summary>
public enum ServiceRequestStatus
{
    Open = 0,
    Assigned = 1,
    InProgress = 2,
    Completed = 3,
    Cancelled = 4
}
