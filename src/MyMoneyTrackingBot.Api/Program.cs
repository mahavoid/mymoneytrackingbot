using FluentValidation;
using Serilog;
using MyMoneyTrackingBot.Api.Authentication;
using MyMoneyTrackingBot.Api.Endpoints;
using MyMoneyTrackingBot.Api.Exceptions;
using MyMoneyTrackingBot.Application;
using MyMoneyTrackingBot.Infrastructure;
using MyMoneyTrackingBot.Infrastructure.Migrations;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, lc) => lc
    .ReadFrom.Configuration(ctx.Configuration)
    .Enrich.FromLogContext());

builder.Services.AddApplication();

builder.Services.AddInfrastructure(configuration: builder.Configuration);

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddValidatorsFromAssemblyContaining<Program>();

builder.Services.Configure<ApiOptions>(builder.Configuration.GetSection("Api"));
builder.Services.AddAuthentication(ApiKeyAuthenticationHandler.SchemeName)
    .AddScheme<ApiKeyAuthenticationOptions, ApiKeyAuthenticationHandler>(
        authenticationScheme: ApiKeyAuthenticationHandler.SchemeName,
        configureOptions: _ => { });
builder.Services.AddAuthorization();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();

var app = builder.Build();

var migrateOnStartup = builder.Configuration.GetValue<bool?>(key: "Database:MigrateOnStartup") ?? true;
using (var scope = app.Services.CreateScope())
{
    var databaseMigrator = scope.ServiceProvider.GetRequiredService<DatabaseMigrator>();
    await databaseMigrator.EnsureUpToDate(applyPendingMigrations: migrateOnStartup);
}

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.MapUserEndpoints();
app.MapPurchaseEndpoints();
app.MapBudgetEndpoints();
app.MapChatEndpoints();
app.MapHealthChecks("/health");

app.Run();
