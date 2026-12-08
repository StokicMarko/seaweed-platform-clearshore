using GrpcRepositories;
using GrpcRepositories.Generated;
using RepositoryContracts;
using Services;
using WebApi.Filters;

namespace WebApi.Registration;

/// Everything the news feature needs in DI, in one place. Program.cs only calls AddNews.
public static class NewsRegistration
{
    public static IServiceCollection AddNews(this IServiceCollection services, Uri dataServerAddress)
    {
        services.AddGrpcClient<NewsData.NewsDataClient>(options => options.Address = dataServerAddress);
        services.AddScoped<INewsRepository, NewsGrpcRepository>();
        services.AddScoped<INewsSubmissionService, NewsSubmissionService>();
        services.AddScoped<INewsChangeService, NewsChangeService>();
        services.AddScoped<INewsResubmitService, NewsResubmitService>();

        // The registry gets every applier registered, so the review service is not changed (open-closed).
        services.AddScoped<IChangeRequestApplier, NewsChangeRequestApplier>();

        // Lets only the news upload endpoints accept a bigger request (used with [ServiceFilter]).
        services.AddScoped<NewsRequestSizeLimitFilter>();

        return services;
    }
}