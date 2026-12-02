using FluentValidation;
using HunarLink.Application.Features.ProviderProfile.DTOs;

namespace HunarLink.Application.Features.Profile.DTOs;

/// <summary>
/// The caller's own My Profile &amp; Skills screen (wireframe w-profile):
/// account details plus the skill profile (FR-2). Having at least one skill is
/// what makes a member a provider, so they can bid on other people's requests.
/// </summary>
public class MyProfileDto
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }

    /// <summary>The member's short "about me". Null when they haven't written one.</summary>
    public string? Bio { get; set; }

    /// <summary>When the account was created, for "Member since".</summary>
    public DateTime MemberSinceUtc { get; set; }

    /// <summary>Average rating received (1-5, one decimal), or null while unrated.</summary>
    public double? Rating { get; set; }

    public int RatingCount { get; set; }

    /// <summary>Jobs this member has completed as the provider.</summary>
    public int CompletedJobs { get; set; }

    /// <summary>Requests this member has posted, any status.</summary>
    public int PostedRequests { get; set; }

    /// <summary>The most recent reviews this member has received.</summary>
    public List<ProviderReviewDto> Reviews { get; set; } = new();

    public Guid? DefaultLocationId { get; set; }
    public string? DefaultArea { get; set; }

    /// <summary>True when the member has at least one skill, i.e. can offer services and place bids.</summary>
    public bool IsProvider { get; set; }

    public List<MySkillDto> Skills { get; set; } = new();

    /// <summary>Predefined categories a skill can be listed under (SRS 10.2).</summary>
    public List<ProfileOptionDto> Categories { get; set; } = new();

    /// <summary>Predefined areas for the default-area dropdown.</summary>
    public List<ProfileOptionDto> Locations { get; set; } = new();
}

public class MySkillDto
{
    public Guid Id { get; set; }
    public Guid CategoryId { get; set; }
    public string Category { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

/// <summary>An id + display name pair for a dropdown on the profile screen.</summary>
public class ProfileOptionDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

/// <summary>Account details the member can edit. Email and phone are identity and stay read-only.</summary>
public class UpdateProfileDto
{
    public string FullName { get; set; } = string.Empty;
    public Guid? DefaultLocationId { get; set; }
    public string? Bio { get; set; }
}

/// <summary>Body for adding or editing one skill entry.</summary>
public class SaveSkillDto
{
    public Guid CategoryId { get; set; }
    public string Description { get; set; } = string.Empty;
}

public class UpdateProfileValidator : AbstractValidator<UpdateProfileDto>
{
    public const int MaxBioLength = 500;

    public UpdateProfileValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Enter your full name.")
            .MaximumLength(150).WithMessage("Keep your name under 150 characters.");

        RuleFor(x => x.Bio)
            // Matches UserConfiguration's column length.
            .MaximumLength(MaxBioLength).WithMessage($"Keep your description under {MaxBioLength} characters.");
    }
}

public class SaveSkillValidator : AbstractValidator<SaveSkillDto>
{
    public SaveSkillValidator()
    {
        RuleFor(x => x.CategoryId)
            .NotEmpty().WithMessage("Choose a category.");

        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("Describe what you offer, e.g. \"Plumbing\".")
            // Matches SkillProfileConfiguration's column length.
            .MaximumLength(500).WithMessage("Keep the description under 500 characters.");
    }
}
