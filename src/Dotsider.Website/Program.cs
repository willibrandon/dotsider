using Dotsider;
using Dotsider.Infrastructure;
using Dotsider.Website;
using Hex1b;
using Microsoft.Extensions.Options;
using System.Collections.Concurrent;
using System.Net.WebSockets;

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
    RunDotsiderSession);

app.MapDemoHealth();

app.Map("/ws", sessionHandler.HandleAsync)
    .RequireRateLimiting(DemoSessionRateLimitingExtensions.PolicyName);

app.Run();

async Task RunDotsiderSession(WebSocket ws, CancellationToken ct)
{
    var filePath = Path.GetFullPath(sampleAssembly);

    await using var wsAdapter = new WebSocketPresentationAdapter(ws, 120, 36, enableMouse: true);
    await using var presentation = new EscapeTimeoutPresentationAdapter(wsAdapter);

    var pendingMutations = new ConcurrentQueue<Action<DotsiderState>>();
    DotsiderState? capturedState = null;
    DotsiderApp? dotsiderApp = null;

    await using var terminal = DotsiderTerminal.Create(
        presentation,
        hex1bApp => ctx =>
        {
            capturedState ??= new DotsiderState(hex1bApp, filePath, pendingMutations);
            dotsiderApp ??= new DotsiderApp(capturedState);
            return dotsiderApp.Build(ctx);
        },
        enableInputCoalescing: false);

    await terminal.RunAsync(ct);
}
