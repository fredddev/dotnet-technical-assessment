using FluentValidation;
using LeaveManagement.Application.Auth;
using LeaveManagement.Application.LeaveRequests;
using Microsoft.Extensions.DependencyInjection;

namespace LeaveManagement.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ILeaveRequestService, LeaveRequestService>();

        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        return services;
    }
}
