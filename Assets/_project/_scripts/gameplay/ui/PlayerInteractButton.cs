using UnityEngine;

/// <summary>
/// Shared HUD <c>btnInteract</c> visibility for loot search, repairables, locked-door unlock, and level exits.
/// Sources OR together so one system leaving range does not hide the button for the other.
/// Visibility is applied through the scene-registered <see cref="PlayerInteractButtonView"/>.
/// </summary>
public static class PlayerInteractButton
{
    static bool s_lootAvailable;
    static bool s_repairAvailable;
    static bool s_doorUnlockAvailable;
    static bool s_levelExitAvailable;

    public static bool IsVisible =>
        s_lootAvailable || s_repairAvailable || s_doorUnlockAvailable || s_levelExitAvailable;

    public static void SetLootAvailable(bool available)
    {
        if (s_lootAvailable == available)
            return;

        s_lootAvailable = available;
        Refresh();
    }

    public static void SetRepairAvailable(bool available)
    {
        if (s_repairAvailable == available)
            return;

        s_repairAvailable = available;
        Refresh();
    }

    public static void SetDoorUnlockAvailable(bool available)
    {
        if (s_doorUnlockAvailable == available)
            return;

        s_doorUnlockAvailable = available;
        Refresh();
    }

    public static void SetLevelExitAvailable(bool available)
    {
        if (s_levelExitAvailable == available)
            return;

        s_levelExitAvailable = available;
        Refresh();
    }

    /// <summary>
    /// Called by <see cref="PlayerInteractButtonView"/> after it registers so pending availability is applied.
    /// </summary>
    internal static void NotifyViewReady() => Refresh();

    static void Refresh()
    {
        bool visible = IsVisible;
        PlayerInteractButtonView view = PlayerInteractButtonView.Instance;
        if (view != null)
            view.SetVisible(visible);

        GameEvents.RaiseLootInteractAvailableChanged(visible);
    }
}
