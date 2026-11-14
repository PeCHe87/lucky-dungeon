using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Routes <c>btnInteract</c> clicks to loot, repairable, locked door unlock, or level exit.
/// Place on <c>btnInteract</c> (or assign the Button explicitly).
/// </summary>
[RequireComponent(typeof(Button))]
public sealed class LootInteractButtonBinder : MonoBehaviour
{
    [SerializeField] Button button;

    void Awake()
    {
        if (button == null)
            button = GetComponent<Button>();

        // Ensure the scene-registered visibility view exists even if not yet on the prefab/scene.
        if (GetComponent<PlayerInteractButtonView>() == null)
            gameObject.AddComponent<PlayerInteractButtonView>();
    }

    void OnEnable()
    {
        if (button == null)
            button = GetComponent<Button>();

        if (button != null)
            button.onClick.AddListener(OnInteractClicked);
    }

    void OnDisable()
    {
        if (button != null)
            button.onClick.RemoveListener(OnInteractClicked);
    }

    void OnInteractClicked()
    {
        InteractableLoot loot = InteractableLoot.CurrentSearchable;
        if (loot != null)
        {
            loot.TryBeginOpen();
            return;
        }

        RepairableObject repairable = RepairableObject.CurrentRepairable;
        if (repairable != null)
        {
            repairable.TryRepair();
            return;
        }

        BuildingDoor door = BuildingDoor.CurrentUnlockable;
        if (door != null)
        {
            door.TryUnlockWithRequiredItem();
            return;
        }

        LevelExitArea exit = LevelExitArea.CurrentExit;
        if (exit != null)
            exit.TryExit();
    }
}
