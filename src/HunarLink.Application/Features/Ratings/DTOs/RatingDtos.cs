using FluentValidation;

namespace HunarLink.Application.Features.Ratings.DTOs;

/// <summary>What the Rate &amp; Review screen needs (wireframe w-rate): who is being rated, for which job, and whether it's still possible.</summary>
public class RatingContextDto
{
    public Guid RequestId { get; set; }
    public string Title { get; set; } = string.Empty;

    /// <summary>The other party, who the caller is rating.</summary>
    public string Counterparty { get; set; } = string.Empty;

    /// <summary>"Requester" or "Provider": the counterparty's role on this job.</summary>
    public string CounterpartyRole { get; set; } = string.Empty;

    /// <summary>True when the job is completed, the caller took part in it, and they haven't rated yet.</summary>
    public bool CanRate { get; set; }

    public bool AlreadyRated { get; set; }

    /// <summary>The caller's existing rating, when AlreadyRated.</summary>
    public int? ExistingScore { get; set; }

    public string? ExistingComment { get; set; }
}

public class SubmitRatingDto
{
    public int Score { get; set; }
    public string? Comment { get; set; }
}

public class SubmitRatingValidator : AbstractValidator<SubmitRatingDto>
{
    /// <summary>Under the column limit (1000), short enough to read as a review.</summary>
    public const int MaxCommentLength = 500;

    public SubmitRatingValidator()
    {
        RuleFor(x => x.Score)
            .InclusiveBetween(1, 5).WithMessage("Choose a rating from 1 to 5 stars.");

        RuleFor(x => x.Comment)
            .MaximumLength(MaxCommentLength).WithMessage($"Keep your review under {MaxCommentLength} characters.");
    }
}
