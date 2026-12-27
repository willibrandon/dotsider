using Dotsider.Website;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors();
builder.Services.AddDemoOptions(builder.Configuration);
builder.Services.AddDemoSessionRateLimiting();

var app = builder.Build();
var demoOptions = app.Services.GetRequiredService<IOptions<DemoOptions>>().Value;
var logger = app.Logger;
var maxSessions = demoOptions.MaxSessions;
var originPolicy = app.Services.GetRequiredService<DemoOriginPolicy>();
var sampleAssembly = demoOptions.SampleAssembly;
var sessionTimeout = TimeSpan.FromMinutes(demoOptions.SessionTimeoutMinutes);

app.UseForwardedHeaders();
app.UseCors(policy =>
{
    if (originPolicy.AllowsAnyOrigin)
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
    else
        policy.WithOrigins(originPolicy.AllowedOrigins).AllowAnyHeader().AllowAnyMethod();
});

var webSocketOptions = new WebSocketOptions
{
    KeepAliveInterval = TimeSpan.FromSeconds(30)
};
foreach (var origin in originPolicy.AllowedOrigins)
    webSocketOptions.AllowedOrigins.Add(origin);

app.UseWebSockets(webSocketOptions);
app.UseMiddleware<DemoWebSocketOriginMiddleware>(!originPolicy.AllowsAnyOrigin);
app.UseRateLimiter();

var lifetime = app.Services.GetRequiredService<IHostApplicationLifetime>();
var sessionHandler = new DemoWebSocketSessionHandler(
    lifetime,
    logger,
    maxSessions,
    sessionTimeout,
    (webSocket, ct) => DemoTerminalSession.RunAsync(webSocket, sampleAssembly, ct));

app.MapDemoHealth();

app.Map("/ws", sessionHandler.HandleAsync)
    .RequireRateLimiting(DemoSessionRateLimitingExtensions.PolicyName);

app.Run();
