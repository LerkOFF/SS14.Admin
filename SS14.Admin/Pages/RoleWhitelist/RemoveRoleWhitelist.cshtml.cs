using Content.Server.Database;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SS14.Admin.Helpers;
using RoleWhitelistEntity = Content.Server.Database.RoleWhitelist;

namespace SS14.Admin.Pages.RoleWhitelist;

[ValidateAntiForgeryToken]
public sealed class RemoveRoleWhitelist : PageModel
{
    private readonly PostgresServerDbContext _dbContext;

    public RoleWhitelistEntity Whitelist = default!;
    public Player? Player;
    public string? ReturnTo;

    public RemoveRoleWhitelist(PostgresServerDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IActionResult> OnGetAsync(Guid userId, string roleId, string? returnTo)
    {
        ReturnTo = returnTo;

        var whitelist = await Find(userId, roleId);
        if (whitelist == null)
            return NotFound();

        Whitelist = whitelist;
        Player = await _dbContext.Player.SingleOrDefaultAsync(p => p.UserId == userId);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(Guid userId, string roleId, string? returnTo)
    {
        var whitelist = await Find(userId, roleId);
        if (whitelist == null)
            return NotFound();

        _dbContext.RoleWhitelists.Remove(whitelist);
        await _dbContext.SaveChangesAsync();

        TempData.SetStatusInformation($"Removed role whitelist {roleId}");

        if (returnTo == "player")
            return RedirectToPage("/Players/Info", new { userId });

        return RedirectToPage("./Index");
    }

    private Task<RoleWhitelistEntity?> Find(Guid userId, string roleId)
    {
        return _dbContext.RoleWhitelists
            .SingleOrDefaultAsync(w => w.PlayerUserId == userId && w.RoleId == roleId);
    }
}
