using Content.Server.Database;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SS14.Admin.Helpers;

namespace SS14.Admin.Pages.EventItems;

[Authorize(Roles = EventItemsHelper.ManageRole)]
[ValidateAntiForgeryToken]
public sealed class Create : PageModel
{
    private readonly PostgresServerDbContext _dbContext;
    private readonly PlayerLocator _playerLocator;

    [BindProperty] public EventItemInput Input { get; set; } = new();

    /// <summary>Set when the form was pre-filled from an existing item.</summary>
    public int? CopiedFrom { get; private set; }

    public Create(PostgresServerDbContext dbContext, PlayerLocator playerLocator)
    {
        _dbContext = dbContext;
        _playerLocator = playerLocator;
    }

    public async Task<IActionResult> OnGetAsync(string? name, int? copyFrom)
    {
        if (copyFrom != null)
        {
            var source = await _dbContext.HorizonAdminLoadout.SingleOrDefaultAsync(i => i.Id == copyFrom);
            if (source == null)
                return NotFound();

            Input = EventItemInput.FromEntity(source);
            Input.IsEnabled = true;
            CopiedFrom = source.Id;
        }

        Input.NameOrUid ??= name;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (string.IsNullOrWhiteSpace(Input.NameOrUid))
        {
            TempData.SetStatusError("No player given");
            return Page();
        }

        var uid = await _playerLocator.Resolve(Input.NameOrUid);
        if (uid == null)
        {
            TempData.SetStatusError("Unable to find player");
            return Page();
        }

        var item = new HorizonAdminLoadout
        {
            PlayerUserId = uid.Value,
            GrantedBy = User.FindFirst("name")?.Value ?? "SS14.Admin",
            GrantedAt = DateTime.UtcNow,
        };

        var error = Input.ApplyTo(item, isNew: true);
        if (error != null)
        {
            TempData.SetStatusError(error);
            return Page();
        }

        _dbContext.HorizonAdminLoadout.Add(item);
        await _dbContext.SaveChangesAsync();

        TempData["HighlightEventItem"] = item.Id;
        TempData.SetStatusInformation($"Granted {item.CustomName ?? item.PrototypeId} (#{item.Id}). It will be given on the player's next spawn.");

        return RedirectToPage("./Index", new { search = uid.Value.ToString() });
    }
}
