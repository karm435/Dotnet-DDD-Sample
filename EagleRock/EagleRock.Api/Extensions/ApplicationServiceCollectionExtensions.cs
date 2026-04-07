using EagleRock.Application.Commands;
using EagleRock.Application.Queries;

namespace EagleRock.Api.Extensions
{
    public static class ApplicationServiceCollectionExtensions
    {
        public static IServiceCollection AddApplication(this IServiceCollection services) // How to call this from program.cs
        {
            services.AddScoped<IngestTrafficDataHandler>();
            services.AddScoped<GetActiveEagleBotsHandler>();
            return services;
        }
    }
}