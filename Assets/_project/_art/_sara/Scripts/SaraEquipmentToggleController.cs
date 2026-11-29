using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Toggles Sara's modular boots (B), pants (N), gloves (M), and jacket (V) independently during Play Mode using the existing bound SkinnedMeshRenderers.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(SaraEquipmentBinder))]
public sealed class SaraEquipmentToggleController : MonoBehaviour
{
    [Header("References")]
    public SaraEquipmentBinder EquipmentBinder;

    [Header("Mesh Names")]
    public string OriginalFeetMeshName = "pies_sara";
    public string BootsMeshName = "botas_ready";
    public string OriginalLegsMeshName = "piernas_sara";
    public string PantsMeshName = "baqueros";
    public string OriginalHandsMeshName = "manos_sara";
    public string GlovesMeshName = "guantes_ready";
    public string OriginalTorsoMeshName = "torax_sara";
    public string JacketMeshName = "chaqueta_amarilla_retopo_seba";

    [Header("Input (New Input System)")]
    public Key BootsToggleKey = Key.B;
    public Key PantsToggleKey = Key.N;
    public Key GlovesToggleKey = Key.M;
    public Key JacketToggleKey = Key.V;

    [Header("Diagnostics")]
    public bool LogToggleMessages = true;

    private Renderer originalFeetRenderer;
    private SkinnedMeshRenderer bootsRenderer;
    private Renderer originalLegsRenderer;
    private SkinnedMeshRenderer pantsRenderer;
    private Renderer originalHandsRenderer;
    private SkinnedMeshRenderer glovesRenderer;
    private Renderer originalTorsoRenderer;
    private SkinnedMeshRenderer jacketRenderer;

    private bool initialized;
    private bool bootsEquipped;
    private bool pantsEquipped;
    private bool glovesEquipped;
    private bool jacketEquipped;

    public bool IsBootsEquipped => bootsEquipped;
    public bool IsPantsEquipped => pantsEquipped;
    public bool IsGlovesEquipped => glovesEquipped;
    public bool IsJacketEquipped => jacketEquipped;
    public Renderer OriginalFeetRenderer => originalFeetRenderer;
    public SkinnedMeshRenderer BootsRenderer => bootsRenderer;
    public Renderer OriginalLegsRenderer => originalLegsRenderer;
    public SkinnedMeshRenderer PantsRenderer => pantsRenderer;
    public Renderer OriginalHandsRenderer => originalHandsRenderer;
    public SkinnedMeshRenderer GlovesRenderer => glovesRenderer;
    public Renderer OriginalTorsoRenderer => originalTorsoRenderer;
    public SkinnedMeshRenderer JacketRenderer => jacketRenderer;

    private void Awake()
    {
        EnsureInitialized();
    }

    private void Start()
    {
        EnsureInitialized();
    }

    private void Update()
    {
        if (!EnsureInitialized())
        {
            return;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }

        if (BootsToggleKey != Key.None && keyboard[BootsToggleKey].wasPressedThisFrame)
        {
            ToggleBoots();
        }

        if (PantsToggleKey != Key.None && keyboard[PantsToggleKey].wasPressedThisFrame)
        {
            TogglePants();
        }

        if (GlovesToggleKey != Key.None && keyboard[GlovesToggleKey].wasPressedThisFrame)
        {
            ToggleGloves();
        }

        if (JacketToggleKey != Key.None && keyboard[JacketToggleKey].wasPressedThisFrame)
        {
            ToggleJacket();
        }
    }

    /// <summary>
    /// Ensures the binder has bound equipment once, caches the 8 target renderers, and starts with base body visible.
    /// </summary>
    public bool EnsureInitialized()
    {
        if (initialized)
        {
            return true;
        }

        if (EquipmentBinder == null)
        {
            EquipmentBinder = GetComponent<SaraEquipmentBinder>();
        }

        if (EquipmentBinder == null)
        {
            Debug.LogError("[SaraEquipmentToggleController] SaraEquipmentBinder component not found.", this);
            return false;
        }

        if (!EquipmentBinder.EnsureBound())
        {
            Debug.LogWarning("[SaraEquipmentToggleController] Equipment binding reported warnings or incomplete mapping.", this);
        }

        originalFeetRenderer = EquipmentBinder.GetOriginalBodyRenderer(OriginalFeetMeshName);
        bootsRenderer = EquipmentBinder.GetAttachedEquipmentRenderer(BootsMeshName);
        originalLegsRenderer = EquipmentBinder.GetOriginalBodyRenderer(OriginalLegsMeshName);
        pantsRenderer = EquipmentBinder.GetAttachedEquipmentRenderer(PantsMeshName);
        originalHandsRenderer = EquipmentBinder.GetOriginalBodyRenderer(OriginalHandsMeshName);
        glovesRenderer = EquipmentBinder.GetAttachedEquipmentRenderer(GlovesMeshName);
        originalTorsoRenderer = EquipmentBinder.GetOriginalBodyRenderer(OriginalTorsoMeshName);
        jacketRenderer = EquipmentBinder.GetAttachedEquipmentRenderer(JacketMeshName);

        bool allFound = true;
        allFound &= ValidateRenderer(originalFeetRenderer, OriginalFeetMeshName, "original feet");
        allFound &= ValidateRenderer(bootsRenderer, BootsMeshName, "boots");
        allFound &= ValidateRenderer(originalLegsRenderer, OriginalLegsMeshName, "original legs");
        allFound &= ValidateRenderer(pantsRenderer, PantsMeshName, "pants");
        allFound &= ValidateRenderer(originalHandsRenderer, OriginalHandsMeshName, "original hands");
        allFound &= ValidateRenderer(glovesRenderer, GlovesMeshName, "gloves");
        allFound &= ValidateRenderer(originalTorsoRenderer, OriginalTorsoMeshName, "original torso");
        allFound &= ValidateRenderer(jacketRenderer, JacketMeshName, "jacket");

        if (!allFound)
        {
            return false;
        }

        initialized = true;
        SetBootsEquipped(false, logMessage: false);
        SetPantsEquipped(false, logMessage: false);
        SetGlovesEquipped(false, logMessage: false);
        SetJacketEquipped(false, logMessage: false);
        return true;
    }

    /// <summary>
    /// Toggles independently between Sara's original feet and modular boots.
    /// </summary>
    public bool ToggleBoots()
    {
        SetBootsEquipped(!bootsEquipped, logMessage: true);
        return bootsEquipped;
    }

    /// <summary>
    /// Toggles independently between Sara's original legs and modular pants.
    /// </summary>
    public bool TogglePants()
    {
        SetPantsEquipped(!pantsEquipped, logMessage: true);
        return pantsEquipped;
    }

    /// <summary>
    /// Toggles independently between Sara's original hands and modular gloves.
    /// </summary>
    public bool ToggleGloves()
    {
        SetGlovesEquipped(!glovesEquipped, logMessage: true);
        return glovesEquipped;
    }

    /// <summary>
    /// Toggles independently between Sara's original torso and modular jacket.
    /// </summary>
    public bool ToggleJacket()
    {
        SetJacketEquipped(!jacketEquipped, logMessage: true);
        return jacketEquipped;
    }

    /// <summary>
    /// Sets whether modular boots replace Sara's original feet without affecting legs/pants, hands/gloves, or torso/jacket.
    /// </summary>
    public void SetBootsEquipped(bool equipped, bool logMessage = true)
    {
        if (!EnsureInitialized())
        {
            return;
        }

        ApplySlotState(
            originalFeetRenderer,
            bootsRenderer,
            equipped,
            ref bootsEquipped,
            "Botas equipadas",
            "Pies originales restaurados",
            logMessage,
            "boots");
    }

    /// <summary>
    /// Sets whether modular pants replace Sara's original legs without affecting feet/boots, hands/gloves, or torso/jacket.
    /// </summary>
    public void SetPantsEquipped(bool equipped, bool logMessage = true)
    {
        if (!EnsureInitialized())
        {
            return;
        }

        ApplySlotState(
            originalLegsRenderer,
            pantsRenderer,
            equipped,
            ref pantsEquipped,
            "Pantalón equipado",
            "Piernas originales restauradas",
            logMessage,
            "pants");
    }

    /// <summary>
    /// Sets whether modular gloves replace Sara's original hands without affecting feet/boots, legs/pants, or torso/jacket.
    /// </summary>
    public void SetGlovesEquipped(bool equipped, bool logMessage = true)
    {
        if (!EnsureInitialized())
        {
            return;
        }

        ApplySlotState(
            originalHandsRenderer,
            glovesRenderer,
            equipped,
            ref glovesEquipped,
            "Guantes equipados",
            "Manos originales restauradas",
            logMessage,
            "gloves");
    }

    /// <summary>
    /// Sets whether modular jacket replaces Sara's original torso without affecting feet/boots, legs/pants, or hands/gloves.
    /// </summary>
    public void SetJacketEquipped(bool equipped, bool logMessage = true)
    {
        if (!EnsureInitialized())
        {
            return;
        }

        ApplySlotState(
            originalTorsoRenderer,
            jacketRenderer,
            equipped,
            ref jacketEquipped,
            "Chaqueta equipada",
            "Tórax original restaurado",
            logMessage,
            "jacket");
    }

    private void ApplySlotState(
        Renderer originalRenderer,
        Renderer equipmentRenderer,
        bool equipped,
        ref bool stateFlag,
        string equippedMessage,
        string restoredMessage,
        bool logMessage,
        string slotLabel)
    {
        if (originalRenderer == null || equipmentRenderer == null)
        {
            Debug.LogError($"[SaraEquipmentToggleController] Cannot toggle {slotLabel}: missing renderer reference.", this);
            return;
        }

        stateFlag = equipped;
        originalRenderer.enabled = !equipped;
        equipmentRenderer.enabled = equipped;

        if (logMessage && LogToggleMessages)
        {
            Debug.Log(equipped ? equippedMessage : restoredMessage, this);
        }
    }

    private bool ValidateRenderer(Renderer rendererRef, string meshName, string roleLabel)
    {
        if (rendererRef != null)
        {
            return true;
        }

        Debug.LogError($"[SaraEquipmentToggleController] Could not find {roleLabel} renderer '{meshName}'.", this);
        return false;
    }
}
