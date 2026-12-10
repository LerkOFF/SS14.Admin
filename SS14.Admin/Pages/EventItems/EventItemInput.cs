using System.ComponentModel.DataAnnotations;
using Content.Server.Database;

namespace SS14.Admin.Pages.EventItems;

/// <summary>
/// Form fields shared by the create and edit pages.
/// </summary>
public sealed class EventItemInput
{
    /// <summary>Player name or user ID. Only used when creating.</summary>
    public string? NameOrUid { get; set; }

    [Required] public string PrototypeId { get; set; } = "";
    public string? CustomName { get; set; }
    public string? CustomDescription { get; set; }

    [Range(0, int.MaxValue)] public int CreditCost { get; set; }

    /// <summary>Empty = permanent.</summary>
    [Range(1, int.MaxValue)] public int? MaxUses { get; set; }

    /// <summary>Only used when editing.</summary>
    [Range(0, int.MaxValue)] public int? RemainingUses { get; set; }

    public bool IsEnabled { get; set; } = true;
    public string? ComponentOverridesYaml { get; set; }

    public static EventItemInput FromEntity(HorizonAdminLoadout item)
    {
        return new EventItemInput
        {
            PrototypeId = item.PrototypeId,
            CustomName = item.CustomName,
            CustomDescription = item.CustomDescription,
            CreditCost = item.CreditCost,
            MaxUses = item.MaxUses,
            RemainingUses = item.RemainingUses,
            IsEnabled = item.IsEnabled,
            ComponentOverridesYaml = item.ComponentOverridesYaml,
        };
    }

    /// <summary>
    /// Validates the input and copies the common fields onto the entity.
    /// </summary>
    /// <returns>An error message, or null on success.</returns>
    public string? ApplyTo(HorizonAdminLoadout item, bool isNew)
    {
        var protoId = PrototypeId?.Trim();
        if (string.IsNullOrEmpty(protoId))
            return "Prototype ID is required";

        if (CreditCost < 0)
            return "Cost cannot be negative";

        if (MaxUses is <= 0)
            return "Max uses must be at least 1 (leave empty for permanent)";

        int? remaining;
        if (MaxUses == null)
        {
            remaining = null;
        }
        else if (isNew)
        {
            remaining = MaxUses;
        }
        else
        {
            remaining = RemainingUses ?? MaxUses;
            if (remaining < 0)
                return "Remaining uses cannot be negative";
            if (remaining > MaxUses)
                return "Remaining uses cannot exceed max uses";
        }

        item.PrototypeId = protoId;
        item.CustomName = NullIfEmpty(CustomName);
        item.CustomDescription = NullIfEmpty(CustomDescription);
        item.CreditCost = CreditCost;
        item.MaxUses = MaxUses;
        item.RemainingUses = remaining;
        item.IsEnabled = IsEnabled;
        item.ComponentOverridesYaml = string.IsNullOrWhiteSpace(ComponentOverridesYaml)
            ? null
            : ComponentOverridesYaml.Replace("\r\n", "\n");

        return null;
    }

    private static string? NullIfEmpty(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
