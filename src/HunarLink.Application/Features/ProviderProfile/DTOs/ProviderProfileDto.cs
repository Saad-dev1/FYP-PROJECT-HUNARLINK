namespace HunarLink.Application.Features.ProviderProfile.DTOs;

/// <summary>A skill chip on the Provider Profile screen (FR-2, mirrors SkillProfile).</summary>
public class ProviderSkillDto
{
    public Guid Id { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
}

/// <summary>A single review row in the Provider Profile "Reviews" list (FR-9).</summary>
public class ProviderReviewDto
{
    public Guid Id { get; set; }
    public string RaterName { get; set; } = string.Empty;
    public int Score { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

/// <summary>Full detail for the Provider Profile screen (wireframe w-provider).</summary>
public class ProviderProfileDto
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? Area { get; set; }
    public int MemberSinceYear { get; set; }
    public double? Rating { get; set; }
    public int RatingCount { get; set; }
    public int CompletedJobs { get; set; }
    public List<ProviderSkillDto> Skills { get; set; } = new();
    public List<ProviderReviewDto> Reviews { get; set; } = new();
}
