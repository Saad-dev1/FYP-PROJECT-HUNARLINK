namespace HunarLink.Domain.Enums;

/// <summary>
/// How a request is delivered: on site at the requester's area (plumbing,
/// electrical, cleaning) or remotely (design, tutoring online, IT help).
/// Only physical jobs carry a visit charge and an arrival code.
/// </summary>
public enum ServiceMode
{
    Physical = 0,
    Digital = 1
}
