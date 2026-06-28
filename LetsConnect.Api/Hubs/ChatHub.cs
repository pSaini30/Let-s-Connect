using LetsConnect.Api.Dtos;
using LetsConnect.Api.Services;
using Microsoft.AspNetCore.SignalR;

namespace LetsConnect.Api.Hubs;

public sealed class ChatHub(IAuthService authService, IChatService chatService) : Hub
{
    public override async Task OnConnectedAsync()
    {
        var user = await GetCurrentUserAsync();
        if (user is null)
        {
            Context.Abort();
            return;
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, UserGroup(user.Id));
        await base.OnConnectedAsync();
    }

    public async Task SendMessage(SendMessageRequest request)
    {
        var user = await GetCurrentUserAsync() ?? throw new HubException("Unauthorized.");
        var message = await chatService.SendAsync(user.Id, request.ReceiverId, request.Body, Context.ConnectionAborted);

        await Clients.Group(UserGroup(user.Id)).SendAsync("messageReceived", message);
        await Clients.Group(UserGroup(request.ReceiverId)).SendAsync("messageReceived", message);
    }

    private async Task<Domain.AppUser?> GetCurrentUserAsync()
    {
        var token = Context.GetHttpContext()?.Request.Query["access_token"].ToString();
        return await authService.ValidateTokenAsync(token, Context.ConnectionAborted);
    }

    private static string UserGroup(Guid userId)
    {
        return $"user:{userId}";
    }
}
