using WeText.Api.Security;
using WeText.Database;
using WeText.utils;

namespace WeText.Api.Routes;

public static class NodeRoutes
{
    private static readonly ContextLogger Log = Logger.For("node");
    public static RouteGroupBuilder MapNodeRoutes(
        this RouteGroupBuilder apiGroup,
        WeTextDb db,
        string serverName)
    {
        // POST /api/v1/node/load
        apiGroup.MapPost("/node/load", (HttpContext http) =>
        {
            var claims = (JwtUserClaims)http.Items["JwtClaims"]!;
            bool isNewMember = db.Users.GetByUuid(claims.Uuid) is null;

            var user = db.Users.UpsertFromJwt(
                claims.Uuid,
                claims.UserName,
                claims.Pseudo,
                claims.ProfilePicturePath);

            var users = db.Users.GetAll()
                .Where(u => !u.IsBanned)
                .Select(u => new
                {
                    user_uuid = u.Uuid,
                    userName = u.UserName,
                    pseudo = u.Pseudo,
                    profilePicturePath = u.ProfilePicturePath
                });

            var channels = db.Channels.GetAccessibleForUser(user)
                .Select(c => new
                {
                    id = c.Id,
                    name = c.Name
                })
                .ToList();

            int defaultChannelId = channels.FirstOrDefault()?.id ?? 1;
            var defaultMessages = db.Messages.GetLastMessages(defaultChannelId, max: 50)
                .Select(m => new
                {
                    id = m.Id,
                    channel_id = m.ChannelId,
                    user_uuid = m.UserUuid,
                    content = m.Content,
                    creation_date = m.CreationDate.ToUniversalTime().ToString("O")
                });
            
            Log.Info($"[load] User '{user.UserName}' -> '{user.Uuid}' ({(isNewMember ? "new" : "returning")}) loaded node '{serverName}'.");
            return Results.Ok(new
            {
                server = new
                {
                    name = serverName,
                    defaultChannelId
                },
                users,
                channels,
                defaultChannelMessages = defaultMessages
            });
        });

        return apiGroup;
    }
}