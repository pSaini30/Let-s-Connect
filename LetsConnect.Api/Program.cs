using LetsConnect.Api.Data;
using LetsConnect.Api.Domain;
using LetsConnect.Api.Dtos;
using LetsConnect.Api.Hubs;
using LetsConnect.Api.Infrastructure;
using LetsConnect.Api.Repositories;
using LetsConnect.Api.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
{
    options.AddPolicy("frontend", policy =>
    {
        policy
            .WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? ["http://localhost:5173"])
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

builder.Services.AddOpenApi();
builder.Services.AddSignalR();
builder.Services.AddDbContext<LetsConnectDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IPasswordHasher, PasswordHasher>();
builder.Services.AddScoped<IMessageEncryptor, MessageEncryptor>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IConnectionService, ConnectionService>();
builder.Services.AddScoped<IChatService, ChatService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors("frontend");

if (builder.Configuration.GetValue<bool>("Database:EnsureCreatedOnStartup"))
{
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<LetsConnectDbContext>();
    dbContext.Database.EnsureCreated();
}

var api = app.MapGroup("/api");

api.MapPost("/auth/signup", async (SignupRequest request, IAuthService auth, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await auth.SignupAsync(request, cancellationToken));
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

api.MapPost("/auth/login", async (LoginRequest request, IAuthService auth, CancellationToken cancellationToken) =>
{
    var response = await auth.LoginAsync(request, cancellationToken);
    return response is null ? Results.Unauthorized() : Results.Ok(response);
});

api.MapGet("/users/search", async (string q, HttpRequest request, IAuthService auth, IUserRepository users, CancellationToken cancellationToken) =>
{
    var currentUser = await RequireUserAsync(request, auth, cancellationToken);
    if (currentUser is null)
    {
        return Results.Unauthorized();
    }

    var matches = await users.SearchAsync(q, currentUser.Id, cancellationToken);
    return Results.Ok(matches.Select(user => new UserSummary(user.Id, user.Username, user.DisplayName)));
});

api.MapPost("/connections/requests", async (SendConnectionRequest body, HttpRequest request, IAuthService auth, IConnectionService connections, CancellationToken cancellationToken) =>
{
    var currentUser = await RequireUserAsync(request, auth, cancellationToken);
    if (currentUser is null)
    {
        return Results.Unauthorized();
    }

    try
    {
        return Results.Ok(await connections.SendRequestAsync(currentUser.Id, body.ReceiverId, cancellationToken));
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

api.MapGet("/connections/requests/pending", async (HttpRequest request, IAuthService auth, IConnectionService connections, CancellationToken cancellationToken) =>
{
    var currentUser = await RequireUserAsync(request, auth, cancellationToken);
    return currentUser is null
        ? Results.Unauthorized()
        : Results.Ok(await connections.GetPendingAsync(currentUser.Id, cancellationToken));
});

api.MapPost("/connections/requests/{requestId:guid}/accept", async (Guid requestId, HttpRequest request, IAuthService auth, IConnectionService connections, CancellationToken cancellationToken) =>
{
    var currentUser = await RequireUserAsync(request, auth, cancellationToken);
    if (currentUser is null)
    {
        return Results.Unauthorized();
    }

    try
    {
        await connections.AcceptRequestAsync(currentUser.Id, requestId, cancellationToken);
        return Results.NoContent();
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

api.MapGet("/connections", async (HttpRequest request, IAuthService auth, IConnectionService connections, CancellationToken cancellationToken) =>
{
    var currentUser = await RequireUserAsync(request, auth, cancellationToken);
    return currentUser is null
        ? Results.Unauthorized()
        : Results.Ok(await connections.GetContactsAsync(currentUser.Id, cancellationToken));
});

api.MapGet("/messages/{otherUserId:guid}", async (Guid otherUserId, HttpRequest request, IAuthService auth, IChatService chat, CancellationToken cancellationToken) =>
{
    var currentUser = await RequireUserAsync(request, auth, cancellationToken);
    if (currentUser is null)
    {
        return Results.Unauthorized();
    }

    try
    {
        return Results.Ok(await chat.GetConversationAsync(currentUser.Id, otherUserId, cancellationToken));
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapHub<ChatHub>("/hubs/chat");

app.Run();

static async Task<AppUser?> RequireUserAsync(HttpRequest request, IAuthService auth, CancellationToken cancellationToken)
{
    var header = request.Headers.Authorization.ToString();
    var token = header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
        ? header["Bearer ".Length..]
        : null;

    return await auth.ValidateTokenAsync(token, cancellationToken);
}
