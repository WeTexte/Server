using System.Text.Json.Serialization;
using WeText.Api.Security;
using WeText.Database;
using WeText.utils;

namespace WeText.Api.Routes;

public static class MessageRoutes
{
    private static readonly ContextLogger Log = Logger.For("messages");
    
    public sealed record SendMessageRequest(
        [property: JsonPropertyName("content")] string Content
    );

    public sealed record UpdateMessageRequest(
        [property: JsonPropertyName("message_id")] int MessageId,
        [property: JsonPropertyName("content")] string Content
    );

    public static RouteGroupBuilder MapMessageRoutes(this RouteGroupBuilder apiGroup, WeTextDb db)
    {
        
        var group = apiGroup.MapGroup("/messages/{channel_id:int}");

        // GET /api/v1/messages/{channel_id}/history?count=50&start=0
        group.MapGet("/history", (int channel_id, int? count, int? start, HttpContext http) =>
        {
            var claims = (JwtUserClaims)http.Items["JwtClaims"]!;
            var user = db.Users.GetByUuid(claims.Uuid)
                ?? throw new UnauthorizedAccessException("User not registered on this node.");

            var channel = db.Channels.GetById(channel_id)
                ?? throw new KeyNotFoundException("Channel not found.");

            if (!user.CanAccessChannel(channel))
                throw new UnauthorizedAccessException("You do not have access to this channel.");

            int limit = count is >= 1 and <= 100 ? count.Value : 50;
            int? startCursor = start is > 0 ? start : null;

            var messages = db.Messages.GetLastMessages(channel.Id, limit, startCursor)
                .Select(m => new
                {
                    id = m.Id,
                    channel_id = m.ChannelId,
                    user_uuid = m.UserUuid,
                    content = m.Content,
                    creation_date = m.CreationDate.ToUniversalTime().ToString("O")
                });
            Log.Info($"[history] User '{user.UserName}' fetched {count} msg(s) from channel {channel.Id} (count={limit}, start={startCursor?.ToString() ?? "latest"}).");
            return Results.Ok(new { channel_id = channel.Id, messages });
        });

        // POST /api/v1/messages/{channel_id}/send
        group.MapPost("/send", (int channel_id, SendMessageRequest req, HttpContext http) =>
        {
            var claims = (JwtUserClaims)http.Items["JwtClaims"]!;
            var user = db.Users.GetByUuid(claims.Uuid)
                ?? throw new UnauthorizedAccessException("User not registered on this node.");

            var channel = db.Channels.GetById(channel_id)
                ?? throw new KeyNotFoundException("Channel not found.");

            if (!user.CanAccessChannel(channel))
                throw new UnauthorizedAccessException("You do not have access to this channel.");

            var msg = db.Messages.Create(channel.Id, user.Uuid, req.Content);

            Log.Info($"[send] User '{user.UserName}' sent msg #{msg.Id} in channel {channel.Name}.");
            var payload = new
            {
                id = msg.Id,
                channel_id = msg.ChannelId,
                user_uuid = msg.UserUuid,
                content = msg.Content,
                creation_date = msg.CreationDate.ToUniversalTime().ToString("O")
            };

            return Results.Created($"/api/v1/messages/{channel.Id}/{msg.Id}", payload);
        });

        // POST /api/v1/messages/{channel_id}/update
        group.MapPost("/update", (int channel_id, UpdateMessageRequest req, HttpContext http) =>
        {
            var claims = (JwtUserClaims)http.Items["JwtClaims"]!;
            var msg = db.Messages.GetById(channel_id, req.MessageId)
                ?? throw new KeyNotFoundException("Message not found.");

            // Domain model enforces ownership and throws UnauthorizedAccessException if mismatch
            msg.EditContent(req.Content, claims.Uuid);
            db.Messages.Save(msg);

            Log.Info($"[update] User '{claims.UserName}' edited msg #{msg.Id} in channel {channel_id}.");
            var payload = new
            {
                id = msg.Id,
                channel_id = msg.ChannelId,
                content = msg.Content
            };

            return Results.Ok(payload);
        });

        // DELETE /api/v1/messages/{channel_id}/delete/{message_id}
        group.MapDelete("/delete/{message_id:int}", (int channel_id, int message_id, HttpContext http) =>
        {
            var claims = (JwtUserClaims)http.Items["JwtClaims"]!;
            var msg = db.Messages.GetById(channel_id, message_id)
                ?? throw new KeyNotFoundException("Message not found.");

            if (!msg.IsOwnedBy(claims.Uuid))
                throw new UnauthorizedAccessException("Users can only delete their own messages.");

            db.Messages.DeleteById(msg.ChannelId, msg.Id);

            Log.Info($"[delete] User '{claims.UserName}' deleted msg #{msg.Id} in channel {channel_id}.");
            var payload = new
            {
                deleted = true,
                message_id = msg.Id,
                channel_id = msg.ChannelId
            };

            return Results.Ok(payload);
        });

        return apiGroup;
    }
}