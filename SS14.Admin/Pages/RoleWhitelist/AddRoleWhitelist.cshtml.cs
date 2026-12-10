using System.ComponentModel.DataAnnotations;
using Content.Server.Database;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SS14.Admin.Helpers;
using RoleWhitelistEntity = Content.Server.Database.RoleWhitelist;

namespace SS14.Admin.Pages.RoleWhitelist;

[ValidateAntiForgeryToken]
public sealed class AddRoleWhitelist : PageModel
{
    private static readonly char[] RoleSeparators = [',', ';', ' ', '\n', '\r', '\t'];

    private readonly PostgresServerDbContext _dbContext;
    private readonly PlayerLocator _playerLocator;
    private readonly IConfiguration _configuration;

    [BindProperty] public InputModel Input { get; set; } = new();

    /// <summary>
    /// Role IDs suggested in the input (already used in the DB + configured in appsettings).
    /// </summary>
    public List<string> KnownRoles { get; private set; } = new();

    /// <summary>
    /// Roles the resolved player already has (only filled when a player was given via query).
    /// </summary>
    public List<string> ExistingRoles { get; private set; } = new();

    public sealed class InputModel
    {
        [Required] public string? NameOrUid { get; set; }
        [Required] public string? Roles { get; set; }
    }

    public AddRoleWhitelist(
        PostgresServerDbContext dbContext,
        PlayerLocator playerLocator,
        IConfiguration configuration)
    {
        _dbContext = dbContext;
        _playerLocator = playerLocator;
        _configuration = configuration;
    }

    public async Task<IActionResult> OnGetAsync(string? name, string? role)
    {
        Input.NameOrUid ??= name;
        Input.Roles ??= role;

        if (Guid.TryParse(name, out var uid))
        {
            ExistingRoles = await _dbContext.RoleWhitelists
                .Where(w => w.PlayerUserId == uid)
                .Select(w => w.RoleId)
                .OrderBy(r => r)
                .ToListAsync();
        }

        await LoadKnownRoles();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        await LoadKnownRoles();

        if (string.IsNullOrWhiteSpace(Input.NameOrUid))
        {
            TempData.SetStatusError("No name given");
            return Page();
        }

        var roles = ParseRoles(Input.Roles);
        if (roles.Count == 0)
        {
            TempData.SetStatusError("No role given");
            return Page();
        }

        // Resolve UID from input.
        var uid = await _playerLocator.Resolve(Input.NameOrUid);
        if (uid == null)
        {
            TempData.SetStatusError("Unable to find player");
            return Page();
        }

        // role_whitelists has a foreign key to player, so the player must have joined the server at least once.
        var playerExists = await _dbContext.Player.AnyAsync(p => p.UserId == uid);
        if (!playerExists)
        {
            TempData.SetStatusError("Player has never connected to the server, role whitelist cannot be added");
            return Page();
        }

        var existing = await _dbContext.RoleWhitelists
            .Where(w => w.PlayerUserId == uid && roles.Contains(w.RoleId))
            .Select(w => w.RoleId)
            .ToListAsync();

        var toAdd = roles.Except(existing).ToList();
        if (toAdd.Count == 0)
        {
            TempData.SetStatusError($"Player is already whitelisted for: {string.Join(", ", existing)}");
            return Page();
        }

        foreach (var role in toAdd)
        {
            _dbContext.RoleWhitelists.Add(new RoleWhitelistEntity
            {
                PlayerUserId = uid.Value,
                RoleId = role,
            });
        }

        await _dbContext.SaveChangesAsync();

        var message = $"Added role whitelist: {string.Join(", ", toAdd)}";
        if (existing.Count > 0)
            message += $" (already had: {string.Join(", ", existing)})";

        TempData["HighlightNewRoleWhitelist"] = uid.Value;
        TempData["HighlightNewRoleWhitelistRoles"] = string.Join('\n', toAdd);
        TempData.SetStatusInformation(message);

        return RedirectToPage("./Index", new { search = uid.Value.ToString() });
    }

    private static List<string> ParseRoles(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return new List<string>();

        return input
            .Split(RoleSeparators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }

    private async Task LoadKnownRoles()
    {
        var fromDb = await _dbContext.RoleWhitelists
            .Select(w => w.RoleId)
            .Distinct()
            .ToListAsync();

        var fromConfig = _configuration.GetSection("RoleWhitelist:KnownRoles").Get<string[]>() ?? [];

        KnownRoles = fromDb
            .Concat(fromConfig)
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Distinct(StringComparer.Ordinal)
            .OrderBy(r => r, StringComparer.Ordinal)
            .ToList();
    }
}
