using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Attaches modular skinned equipment meshes from an exported FBX onto Sara's existing Armature without creating a second skeleton or Animator.
/// </summary>
[DisallowMultipleComponent]
public sealed class SaraEquipmentBinder : MonoBehaviour
{
    private const string EquipmentContainerName = "Equipment_Attached";

    [Header("Equipment Source")]
    public GameObject EquipmentSourcePrefab;
    public string[] MeshNamesToAttach = { "baqueros", "botas_ready", "guantes_ready", "chaqueta_amarilla_retopo_seba" };

    [Header("Materials")]
    public Material PantsMaterialOverride;
    public Material BootsMaterialOverride;
    public Material GlovesMaterialOverride;
    public Material JacketMaterialOverride;

    [Header("Overlapping Original Meshes")]
    public string[] OriginalMeshesToHide = { "piernas_sara", "pies_sara", "manos_sara", "torax_sara" };
    public bool HideOverlappingOriginals = true;

    [Header("Lifecycle")]
    public bool AutoBindOnStart = true;
    public bool StartAttachedMeshesVisible = true;
    public bool LogDiagnostics = true;

    /// <summary>
    /// True when modular equipment meshes are already bound under the local container.
    /// </summary>
    public bool IsBound
    {
        get
        {
            Transform existing = transform.Find(EquipmentContainerName);
            return existing != null && existing.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length > 0;
        }
    }

    private void Start()
    {
        if (!AutoBindOnStart)
        {
            return;
        }

        EnsureBound();
    }

    /// <summary>
    /// Binds equipment once if not already bound, reusing existing renderers otherwise.
    /// </summary>
    public bool EnsureBound()
    {
        if (IsBound)
        {
            return true;
        }

        return BindEquipment();
    }

    /// <summary>
    /// Finds a bound equipment SkinnedMeshRenderer inside the local equipment container by exact name.
    /// </summary>
    public SkinnedMeshRenderer GetAttachedEquipmentRenderer(string meshName)
    {
        if (string.IsNullOrWhiteSpace(meshName))
        {
            return null;
        }

        Transform container = transform.Find(EquipmentContainerName);
        if (container == null)
        {
            return null;
        }

        string trimmedName = meshName.Trim();
        SkinnedMeshRenderer[] renderers = container.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        foreach (SkinnedMeshRenderer smr in renderers)
        {
            if (smr != null && string.Equals(smr.gameObject.name, trimmedName, StringComparison.OrdinalIgnoreCase))
            {
                return smr;
            }
        }

        return null;
    }

    /// <summary>
    /// Finds an original body Renderer under Sara (excluding bound equipment meshes) by exact name.
    /// </summary>
    public Renderer GetOriginalBodyRenderer(string meshName)
    {
        if (string.IsNullOrWhiteSpace(meshName))
        {
            return null;
        }

        string trimmedName = meshName.Trim();
        Transform container = transform.Find(EquipmentContainerName);
        Renderer[] allRenderers = GetComponentsInChildren<Renderer>(true);
        foreach (Renderer r in allRenderers)
        {
            if (r == null)
            {
                continue;
            }

            if (container != null && r.transform.IsChildOf(container))
            {
                continue;
            }

            if (string.Equals(r.gameObject.name, trimmedName, StringComparison.OrdinalIgnoreCase))
            {
                return r;
            }
        }

        return null;
    }

    [ContextMenu("Bind Equipment")]
    public bool BindEquipment()
    {
        if (EquipmentSourcePrefab == null)
        {
            Debug.LogError("[SaraEquipmentBinder] EquipmentSourcePrefab is not assigned.", this);
            return false;
        }

        Transform targetArmature = FindChildRecursive(transform, "Armature");
        if (targetArmature == null)
        {
            Debug.LogError("[SaraEquipmentBinder] Could not find existing 'Armature' under Sara.", this);
            return false;
        }

        Dictionary<string, Transform> boneMap = BuildBoneLookup(targetArmature);
        Transform fallbackRootBone = ResolveFallbackRootBone(targetArmature, boneMap);

        ClearExistingContainer();

        GameObject containerGo = new GameObject(EquipmentContainerName);
        containerGo.transform.SetParent(transform, false);
        containerGo.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        containerGo.transform.localScale = Vector3.one;

        SkinnedMeshRenderer[] sourceRenderers = EquipmentSourcePrefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        HashSet<string> wantedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (MeshNamesToAttach != null)
        {
            foreach (string meshName in MeshNamesToAttach)
            {
                if (!string.IsNullOrWhiteSpace(meshName))
                {
                    wantedNames.Add(meshName.Trim());
                }
            }
        }

        int attachedCount = 0;
        int totalMissingBones = 0;

        foreach (SkinnedMeshRenderer srcSmr in sourceRenderers)
        {
            if (srcSmr == null || srcSmr.sharedMesh == null)
            {
                continue;
            }

            if (wantedNames.Count > 0 && !wantedNames.Contains(srcSmr.gameObject.name))
            {
                continue;
            }

            GameObject pieceGo = new GameObject(srcSmr.gameObject.name);
            pieceGo.layer = gameObject.layer;
            pieceGo.transform.SetParent(containerGo.transform, false);
            pieceGo.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            pieceGo.transform.localScale = Vector3.one;

            SkinnedMeshRenderer dstSmr = pieceGo.AddComponent<SkinnedMeshRenderer>();
            dstSmr.sharedMesh = srcSmr.sharedMesh;
            dstSmr.localBounds = srcSmr.localBounds;
            dstSmr.quality = srcSmr.quality;
            dstSmr.updateWhenOffscreen = true;

            Transform[] srcBones = srcSmr.bones;
            Transform[] dstBones = new Transform[srcBones.Length];
            int mappedCount = 0;
            int missingCount = 0;

            for (int i = 0; i < srcBones.Length; i++)
            {
                Transform srcBone = srcBones[i];
                if (srcBone != null && boneMap.TryGetValue(srcBone.name, out Transform matchedBone))
                {
                    dstBones[i] = matchedBone;
                    mappedCount++;
                }
                else
                {
                    dstBones[i] = fallbackRootBone;
                    missingCount++;
                    totalMissingBones++;
                    if (LogDiagnostics)
                    {
                        string missingName = srcBone != null ? srcBone.name : "<null>";
                        Debug.LogWarning($"[SaraEquipmentBinder] Missing bone '{missingName}' on '{srcSmr.gameObject.name}'.", this);
                    }
                }
            }

            dstSmr.bones = dstBones;

            if (srcSmr.rootBone != null && boneMap.TryGetValue(srcSmr.rootBone.name, out Transform remappedRoot))
            {
                dstSmr.rootBone = remappedRoot;
            }
            else
            {
                dstSmr.rootBone = fallbackRootBone;
            }

            Material overrideMat = ResolveMaterialOverride(srcSmr.gameObject.name);
            if (overrideMat != null)
            {
                int slotCount = Math.Max(1, srcSmr.sharedMaterials.Length);
                Material[] mats = new Material[slotCount];
                for (int m = 0; m < slotCount; m++)
                {
                    mats[m] = overrideMat;
                }
                dstSmr.sharedMaterials = mats;
            }
            else
            {
                dstSmr.sharedMaterials = srcSmr.sharedMaterials;
            }

            dstSmr.enabled = StartAttachedMeshesVisible;

            attachedCount++;
            if (LogDiagnostics)
            {
                string matName = dstSmr.sharedMaterial != null ? dstSmr.sharedMaterial.name : "<none>";
                Debug.Log($"[SaraEquipmentBinder] Attached '{pieceGo.name}': bones={mappedCount}/{srcBones.Length}, missing={missingCount}, material='{matName}', rootBone='{dstSmr.rootBone.name}'.", this);
            }
        }

        if (HideOverlappingOriginals)
        {
            SetOriginalMeshesVisible(false);
        }

        if (attachedCount == 0)
        {
            Debug.LogError("[SaraEquipmentBinder] No matching equipment SkinnedMeshRenderers were attached.", this);
            return false;
        }

        return totalMissingBones == 0;
    }

    [ContextMenu("Restore Original Meshes")]
    public void RestoreOriginalMeshes()
    {
        ClearExistingContainer();
        SetOriginalMeshesVisible(true);
    }

    private void ClearExistingContainer()
    {
        Transform existing = transform.Find(EquipmentContainerName);
        if (existing == null)
        {
            return;
        }

#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            DestroyImmediate(existing.gameObject);
            return;
        }
#endif
        Destroy(existing.gameObject);
    }

    private void SetOriginalMeshesVisible(bool visible)
    {
        if (OriginalMeshesToHide == null || OriginalMeshesToHide.Length == 0)
        {
            return;
        }

        HashSet<string> hideSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string n in OriginalMeshesToHide)
        {
            if (!string.IsNullOrWhiteSpace(n))
            {
                hideSet.Add(n.Trim());
            }
        }

        Transform container = transform.Find(EquipmentContainerName);
        Renderer[] allRenderers = GetComponentsInChildren<Renderer>(true);
        foreach (Renderer r in allRenderers)
        {
            if (r == null)
            {
                continue;
            }

            if (container != null && r.transform.IsChildOf(container))
            {
                continue;
            }

            if (hideSet.Contains(r.gameObject.name))
            {
                r.enabled = visible;
            }
        }
    }

    private Material ResolveMaterialOverride(string meshName)
    {
        if (string.IsNullOrEmpty(meshName))
        {
            return null;
        }

        if (meshName.IndexOf("bota", StringComparison.OrdinalIgnoreCase) >= 0 ||
            meshName.IndexOf("boot", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return BootsMaterialOverride;
        }

        if (meshName.IndexOf("baquer", StringComparison.OrdinalIgnoreCase) >= 0 ||
            meshName.IndexOf("pant", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return PantsMaterialOverride;
        }

        if (meshName.IndexOf("guant", StringComparison.OrdinalIgnoreCase) >= 0 ||
            meshName.IndexOf("glove", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return GlovesMaterialOverride;
        }

        if (meshName.IndexOf("chaquet", StringComparison.OrdinalIgnoreCase) >= 0 ||
            meshName.IndexOf("jacket", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return JacketMaterialOverride;
        }

        return null;
    }

    private static Dictionary<string, Transform> BuildBoneLookup(Transform armatureRoot)
    {
        Dictionary<string, Transform> lookup = new Dictionary<string, Transform>(StringComparer.Ordinal);
        Transform[] transforms = armatureRoot.GetComponentsInChildren<Transform>(true);
        foreach (Transform t in transforms)
        {
            if (!lookup.ContainsKey(t.name))
            {
                lookup.Add(t.name, t);
            }
        }

        return lookup;
    }

    private static Transform ResolveFallbackRootBone(Transform armatureRoot, Dictionary<string, Transform> boneMap)
    {
        if (boneMap.TryGetValue("mixamorig:Hips", out Transform hips))
        {
            return hips;
        }

        return armatureRoot;
    }

    private static Transform FindChildRecursive(Transform parent, string exactName)
    {
        Transform[] children = parent.GetComponentsInChildren<Transform>(true);
        foreach (Transform child in children)
        {
            if (child != parent && string.Equals(child.name, exactName, StringComparison.Ordinal))
            {
                return child;
            }
        }

        return null;
    }
}
