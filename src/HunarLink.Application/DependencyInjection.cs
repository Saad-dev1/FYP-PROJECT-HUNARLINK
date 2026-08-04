using FluentValidation;
using HunarLink.Application.Features.Auth.Services;
using HunarLink.Application.Features.Dashboard.Services;
using HunarLink.Application.Features.Explore.Services;
using HunarLink.Application.Features.Jobs.Services;
using HunarLink.Application.Features.ProviderProfile.Services;
using HunarLink.Application.Features.Requests.Services;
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

        return services;
    }
}
