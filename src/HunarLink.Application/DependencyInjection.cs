using FluentValidation;
using HunarLink.Application.Features.Auth.Services;
using HunarLink.Application.Features.Cancellation.Services;
using HunarLink.Application.Features.Chat.Services;
using HunarLink.Application.Features.Dashboard.Services;
using HunarLink.Application.Features.Explore.Services;
using HunarLink.Application.Features.Jobs.Services;
using HunarLink.Application.Features.Profile.Services;
using HunarLink.Application.Features.ProviderProfile.Services;
using HunarLink.Application.Features.PublicStats.Services;
using HunarLink.Application.Features.Ratings.Services;
using HunarLink.Application.Features.CreditWallet.Services;
using HunarLink.Application.Features.Requests.Services;
using HunarLink.Application.Features.Tracking.Services;
using Microsoft.Extensions.DependencyInjection;

namespace HunarLink.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IExploreService, ExploreService>();
        services.AddScoped<IRequestService, RequestService>();
        services.AddScoped<IProviderProfileService, ProviderProfileService>();
        services.AddScoped<IJobsService, JobsService>();
        services.AddScoped<ITrackingService, TrackingService>();
        services.AddScoped<IProfileService, ProfileService>();
        services.AddScoped<ICancellationService, CancellationService>();
        services.AddScoped<IPublicStatsService, PublicStatsService>();
        services.AddScoped<IRatingService, RatingService>();
        services.AddScoped<IWalletService, WalletService>();
        services.AddScoped<IChatService, ChatService>();

        return services;
    }
}
