using FluentValidation;
using Serilog;
using MyMoneyTrackingBot.Api.Authentication;
using MyMoneyTrackingBot.Api.Endpoints;
using MyMoneyTrackingBot.Api.Exceptions;
using MyMoneyTrackingBot.Application;
using MyMoneyTrackingBot.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, lc) => lc
    .ReadFrom.Configuration(ctx.Configuration)
    .Enrich.FromLogContext());

builder.Services.AddApplication();

builder.Services.AddStubInfrastructure();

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

var app = builder.Build();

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

app.Run();
