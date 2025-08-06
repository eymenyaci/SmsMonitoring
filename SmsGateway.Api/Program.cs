// SmsGateway.Api/Program.cs
using SmsGateway.Core.Interfaces;
using SmsGateway.Core.Services;
using SmsGateway.Core.Models;
using SmsGateway.Core.Enums;
using SmsGateway.Data.Context;
using SmsGateway.Data.Repositories;
using SmsGateway.Providers.Infobip;
using SmsGateway.Providers.Telnyx;
using SmsGateway.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();

// HTTP Client services with named clients
builder.Services.AddHttpClient("Infobip", client =>
{
    client.DefaultRequestHeaders.Add("Accept", "application/json");
    client.Timeout = TimeSpan.FromSeconds(30);
});

builder.Services.AddHttpClient("Telnyx", client =>
{
    client.DefaultRequestHeaders.Add("Accept", "application/json");
    client.Timeout = TimeSpan.FromSeconds(30);
});

// MongoDB Configuration
var mongoConnectionString = builder.Configuration.GetConnectionString("MongoDB") ?? "mongodb://admin:password123@localhost:27017";
var mongoDatabaseName = builder.Configuration["MongoDB:DatabaseName"] ?? "SmsGateway";

builder.Services.AddSingleton(new MongoContext(mongoConnectionString, mongoDatabaseName));

// Repository services
builder.Services.AddScoped<ISmsRepository, SmsRepository>();
builder.Services.AddScoped<ITestJobRepository, TestJobRepository>();

// Provider configurations
var infobipConfig = new InfobipConfiguration
{
    Provider = ProviderType.Infobip,
    ApiKey = builder.Configuration["Providers:Infobip:ApiKey"] ?? "",
    ApiUrl = builder.Configuration["Providers:Infobip:ApiUrl"] ?? "https://api.infobip.com/sms/2/text/advanced",
    From = builder.Configuration["Providers:Infobip:From"] ?? "Test",
    WebhookUrl = builder.Configuration["Providers:Infobip:WebhookUrl"] ?? "https://your-domain.com/api/webhook/infobip"
};

var telnyxConfig = new TelnyxConfiguration
{
    Provider = ProviderType.Telnyx,
    ApiKey = builder.Configuration["Providers:Telnyx:ApiKey"] ?? "",
    ApiUrl = builder.Configuration["Providers:Telnyx:ApiUrl"] ?? "https://api.telnyx.com/v2/messages",
    From = builder.Configuration["Providers:Telnyx:From"] ?? "Test",
    WebhookUrl = builder.Configuration["Providers:Telnyx:WebhookUrl"] ?? "https://your-domain.com/api/webhook/telnyx",
    MessagingProfileId = builder.Configuration["Providers:Telnyx:MessagingProfileId"] ?? ""
};

// Register configurations as singletons
builder.Services.AddSingleton(infobipConfig);
builder.Services.AddSingleton(telnyxConfig);

// Provider factory for creating providers
builder.Services.AddScoped<Func<ProviderType, ISmsProvider>>(serviceProvider => providerType =>
{
    var httpClientFactory = serviceProvider.GetRequiredService<IHttpClientFactory>();
    
    return providerType switch
    {
        ProviderType.Infobip => new InfobipSmsProvider(
            httpClientFactory.CreateClient("Infobip"),
            serviceProvider.GetRequiredService<ILogger<InfobipSmsProvider>>(),
            serviceProvider.GetRequiredService<InfobipConfiguration>()
        ),
        ProviderType.Telnyx => new TelnyxSmsProvider(
            httpClientFactory.CreateClient("Telnyx"),
            serviceProvider.GetRequiredService<ILogger<TelnyxSmsProvider>>(),
            serviceProvider.GetRequiredService<TelnyxConfiguration>()
        ),
        _ => throw new ArgumentException($"Unknown provider type: {providerType}")
    };
});

// Register all providers for IEnumerable<ISmsProvider> - used by SmsService
builder.Services.AddScoped<IEnumerable<ISmsProvider>>(serviceProvider =>
{
    var factory = serviceProvider.GetRequiredService<Func<ProviderType, ISmsProvider>>();
    
    return new List<ISmsProvider>
    {
        factory(ProviderType.Infobip),
        factory(ProviderType.Telnyx)
    };
});

// Core services
builder.Services.AddScoped<ISmsService, SmsService>();
builder.Services.AddScoped<ITestJobService, TestJobService>();

// Background service for automatic SMS testing
builder.Services.AddHostedService<SmsTestBackgroundService>();

// Add logging configuration
builder.Services.AddLogging(config =>
{
    config.AddConsole();
    config.AddDebug();
    config.SetMinimumLevel(LogLevel.Information);
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

// Log startup information
var logger = app.Services.GetRequiredService<ILogger<Program>>();
logger.LogInformation("SMS Gateway API started successfully");
logger.LogInformation("MongoDB Connection: {ConnectionString}", mongoConnectionString);
logger.LogInformation("Providers configured: Infobip, Telnyx");

app.Run();