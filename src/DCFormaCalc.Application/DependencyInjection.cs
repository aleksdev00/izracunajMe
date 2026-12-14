using DCFormaCalc.Application.Projects;
using Microsoft.Extensions.DependencyInjection;

namespace DCFormaCalc.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IProjectService, ProjectService>();
        return services;
    }
}
