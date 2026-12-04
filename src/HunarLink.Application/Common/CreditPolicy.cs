namespace HunarLink.Application.Common;

/// <summary>
/// The platform's credit-issuing rules in one place. HunarLink is a closed
/// credit economy with no real money, so these are the only ways credits are
/// created besides what members earn from each other.
/// </summary>
public static class CreditPolicy
{
    /// <summary>
    /// Granted once, when an account is first verified. Cold start: a brand-new
    /// member has no history to earn from, so this lets them post a request
    /// straight away.
    /// </summary>
    public const decimal WelcomeCredits = 100m;

    /// <summary>
    /// Extra credits a provider earns on their first completed job, to reward
    /// getting started.
    /// </summary>
    public const decimal FirstJobBonus = 20m;

    /// <summary>
    /// The first job only earns the bonus if it was worth at least this much.
    /// Stops two accounts farming the bonus with token one-credit jobs.
    /// </summary>
    public const decimal FirstJobMinimumCredits = 20m;

    /// <summary>Largest single transfer between members. Keeps a stolen session or a mistake from draining a wallet in one go.</summary>
    public const decimal MaxTransferAmount = 500m;

    /// <summary>Most a provider may ask as a visit charge on a physical job (kept if they arrive and the job does not go ahead).</summary>
    public const decimal MaxVisitCharge = 30m;

    /// <summary>Upper bound on a revised quote after inspecting a job on site.</summary>
    public const decimal MaxRevisedCreditAmount = 2000m;
}
