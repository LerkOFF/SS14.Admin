using Content.Server.Database;

namespace SS14.Admin.Helpers;

/// <summary>
/// Helper functions for working with role whitelist entities.
/// </summary>
/// <seealso cref="RoleWhitelist"/>
public static class RoleWhitelistHelper
{
    /// <summary>
    /// Make a query that joins the role whitelist table with the player table.
    /// </summary>
    public static IQueryable<RoleWhitelistJoin> MakeRoleWhitelistJoin(PostgresServerDbContext dbContext)
    {
        var player = dbContext.Player;
        var whitelist = dbContext.RoleWhitelists;

        return whitelist.LeftJoin(
            player,
            w => w.PlayerUserId,
            p => p.UserId,
            (w, p) => new RoleWhitelistJoin { RoleWhitelist = w, Player = p });
    }

    public sealed class RoleWhitelistJoin
    {
        public required RoleWhitelist RoleWhitelist { get; set; }
        public Player? Player { get; set; }

        public void Deconstruct(out RoleWhitelist whitelist, out Player? player)
        {
            whitelist = RoleWhitelist;
            player = Player;
        }
    };
}
