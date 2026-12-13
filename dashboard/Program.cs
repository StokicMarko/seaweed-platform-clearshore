using Dashboard.Components;
using Dashboard.Services;
using Dashboard.Services.ChangeRequests;
using Dashboard.Services.Countries;
using Dashboard.Services.Media;
using Dashboard.Services.MyRequests;
using Dashboard.Services.News;
using TabBlazor;
using Dashboard.Services.Reference;
using Dashboard.Services.Users;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Dashboard.Services.Notifications;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddSingleton<CircuitServicesAccessor>();
builder.Services.AddScoped<CircuitHandler, ServicesAccessorCircuitHandler>();
builder.Services.AddTransient<ActingUserHandler>();
builder.Services.ConfigureHttpClientDefaults(
    client => client.AddHttpMessageHandler<ActingUserHandler>());

builder.Services.AddHttpClient<IUserReader, HttpUserReader>(
    client =>
    {
        client.BaseAddress = new Uri(
            builder.Configuration["BackendUrl"]!);
    });

builder.Services.AddScoped<ActingUser>();

// Dashboard helper for media requests.
builder.Services.AddHttpClient<HttpMediaService>(
    client =>
    {
        client.Timeout = TimeSpan.FromMinutes(15);

        client.BaseAddress = new Uri(
            builder.Configuration["BackendUrl"]!);
    });

builder.Services.AddTransient<IMediaReader>(services =>
    services.GetRequiredService<HttpMediaService>());

builder.Services.AddTransient<IUploadRulesService>(services =>
    services.GetRequiredService<HttpMediaService>());

builder.Services.AddTransient<IMediaWriter>(services =>
    services.GetRequiredService<HttpMediaService>());

// Reads open requests and checks whether an item can be changed.
builder.Services.AddHttpClient<
    IOpenRequestReader,
    HttpOpenRequestReader>(
    client =>
    {
        client.BaseAddress = new Uri(
            builder.Configuration["BackendUrl"]!);
    });

// Dashboard helper for technology choices.
builder.Services.AddHttpClient<
    ITechnologyService,
    HttpTechnologyService>(
    client =>
    {
        client.BaseAddress = new Uri(
            builder.Configuration["BackendUrl"]!);
    });

// Dashboard helper for Main Admin review requests.
builder.Services.AddHttpClient<
    IChangeRequestReviewService,
    HttpChangeRequestReviewService>(
    client =>
    {
        client.BaseAddress = new Uri(
            builder.Configuration["BackendUrl"]!);
    });

// Dashboard helper for My requests.
builder.Services.AddHttpClient<HttpMyRequestsService>(
    client =>
    {
        client.Timeout = TimeSpan.FromMinutes(15);

        client.BaseAddress = new Uri(
            builder.Configuration["BackendUrl"]!);
    });

builder.Services.AddTransient<IMyRequestsReader>(services =>
    services.GetRequiredService<HttpMyRequestsService>());

builder.Services.AddTransient<IMyMediaRequestWriter>(services =>
    services.GetRequiredService<HttpMyRequestsService>());

builder.Services.AddTransient<IMyNewsRequestWriter>(services =>
    services.GetRequiredService<HttpMyRequestsService>());

builder.Services.AddTransient<IMyCountryRequestWriter>(services =>
    services.GetRequiredService<HttpMyRequestsService>());

// Dashboard helper for News submissions.
builder.Services.AddHttpClient<
    INewsWriter,
    HttpNewsService>(
    client =>
    {
        client.Timeout = TimeSpan.FromMinutes(15);

        client.BaseAddress = new Uri(
            builder.Configuration["BackendUrl"]!);
    });

// Reads the News list and individual published News items.
builder.Services.AddHttpClient<
    INewsReader,
    HttpNewsReader>(
    client =>
    {
        client.BaseAddress = new Uri(
            builder.Configuration["BackendUrl"]!);
    });

builder.Services.AddHttpClient<HttpCountryService>(
    client =>
    {
        client.Timeout = TimeSpan.FromMinutes(15);

        client.BaseAddress = new Uri(
            builder.Configuration["BackendUrl"]!);
    });

builder.Services.AddHttpClient<HttpReferenceService>(
    client =>
    {
        client.BaseAddress = new Uri(
            builder.Configuration["BackendUrl"]!);
    });

builder.Services.AddTransient<ICountryReader>(services =>
    services.GetRequiredService<HttpCountryService>());

builder.Services.AddTransient<ICountryWriter>(services =>
    services.GetRequiredService<HttpCountryService>());

builder.Services.AddTransient<IReferenceReader>(services =>
    services.GetRequiredService<HttpReferenceService>());

builder.Services.AddTransient<IReferenceWriter>(services =>
    services.GetRequiredService<HttpReferenceService>());

builder.Services.AddTabBlazor(options => options.EnablePopper = true);

builder.Services.AddScoped<FormNotifier>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler(
        "/Error",
        createScopeForErrors: true);

    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute(
    "/not-found",
    createScopeForStatusCodePages: true);

app.UseHttpsRedirection();
app.UseAntiforgery();

app.MapStaticAssets();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();