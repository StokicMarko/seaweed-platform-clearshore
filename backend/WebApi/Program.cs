using System.Globalization;
using GrpcRepositories;
using GrpcRepositories.Generated;
using RepositoryContracts;
using WebApi.ErrorHandling;
using WebApi.Registration;
using WebApi.Users;
using Services;
using Microsoft.AspNetCore.Http.Features;


CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();

builder.Services.AddCors(options => options.AddPolicy("Dashboard", policy => policy
    .WithOrigins(builder.Configuration["DashboardUrl"]!)
    .WithMethods("GET")));

Uri dataServerAddress = new(builder.Configuration["DataServer:Address"]!);
builder.Services.AddGrpcClient<MediaData.MediaDataClient>(options => options.Address = dataServerAddress);
builder.Services.AddGrpcClient<TechnologyData.TechnologyDataClient>(options => options.Address = dataServerAddress);
builder.Services.AddGrpcClient<FileData.FileDataClient>(options => options.Address = dataServerAddress);
builder.Services.AddGrpcClient<ChangeRequestData.ChangeRequestDataClient>(options => options.Address = dataServerAddress);

builder.Services.AddScoped<IMediaRepository, MediaGrpcRepository>();
builder.Services.AddScoped<ITechnologyRepository, TechnologyGrpcRepository>();
builder.Services.AddScoped<IFileRepository, FileGrpcRepository>();
builder.Services.AddScoped<IChangeRequestRepository, ChangeRequestGrpcRepository>();
// My requests (UC08): separate interface, implemented by the same repository class.
builder.Services.AddScoped<IMyRequestsRepository, ChangeRequestGrpcRepository>();

builder.Services.Configure<MediaUploadOptions>(builder.Configuration.GetSection(MediaUploadOptions.SectionName));
builder.Services.Configure<CurrentUserOptions>(builder.Configuration.GetSection(CurrentUserOptions.SectionName));

builder.Services.AddScoped<IMediaFileValidator, MediaFileValidator>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<IConfiguredUsers, ConfiguredUsers>();
builder.Services.AddScoped<ICurrentUser, HeaderCurrentUser>();
builder.Services.AddScoped<IMediaSubmissionService, MediaSubmissionService>();
builder.Services.AddScoped<IChangeRequestSubmitter, ChangeRequestSubmitter>();
builder.Services.AddScoped<IOpenRequestGuard, OpenRequestGuard>();
builder.Services.AddScoped<IMediaChangeService, MediaChangeService>();

// One line per target.
builder.Services.AddScoped<IChangeRequestApplier, MediaChangeRequestApplier>();
// News has its own registration file (appliers, service, repository, size limit filter).
builder.Services.AddNews(dataServerAddress);

builder.Services.AddCountry(dataServerAddress);
// Reference adjustments (UC07): repository, service and applier.
builder.Services.AddReference(dataServerAddress);
// The registry receives every applier registered above and finds one by target type.
builder.Services.AddScoped<IChangeRequestApplierRegistry, ChangeRequestApplierRegistry>();
// The Main Admin's review work (list, open, approve, decline, return).
builder.Services.AddScoped<IChangeRequestReviewService, ChangeRequestReviewService>();
// A staff member's own requests.
builder.Services.AddScoped<IMyRequestsService, MyRequestsService>();
// The checks every resubmit shares (UC08 and later News / Country).
builder.Services.AddScoped<IReturnedRequestGuard, ReturnedRequestGuard>();
// Edit and resubmit a returned media request (UC08).
builder.Services.AddScoped<IMediaResubmitService, MediaResubmitService>();

// The server must accept the biggest allowed request with one file, or large videos fail (before rules run).
// The news upload endpoint raises its own limit for several files (NewsRequestSizeLimitFilter).
MediaUploadOptions uploadOptions = builder.Configuration
    .GetSection(MediaUploadOptions.SectionName).Get<MediaUploadOptions>() ?? new MediaUploadOptions();
long maxRequestBytes = uploadOptions.SingleFileRequestBytes;

builder.WebHost.ConfigureKestrel(kestrel => kestrel.Limits.MaxRequestBodySize = maxRequestBytes);
builder.Services.Configure<FormOptions>(form => form.MultipartBodyLengthLimit = maxRequestBytes);

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseCors("Dashboard");

app.UseAuthorization();

app.MapControllers();

app.Run();