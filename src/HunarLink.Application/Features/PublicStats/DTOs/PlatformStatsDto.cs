namespace HunarLink.Application.Features.PublicStats.DTOs;

/// <summary>Public, aggregate-only numbers for the landing page. Contains nothing about any individual.</summary>
public class PlatformStatsDto
{
    public int ActiveMembers { get; set; }
    public int OpenRequests { get; set; }
    public int BidsPlaced { get; set; }
}
