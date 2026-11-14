using UnityEngine;

/// <summary>Assault/ranged-specific balance/config for <see cref="RangedWeapon"/>.</summary>
[CreateAssetMenu(menuName = "Combat/Assault Weapon Data", fileName = "AssaultWeaponData")]
public sealed class AssaultWeaponData : WeaponData
{
    [Header("Projectile")]
    [SerializeField] float projectileSpeed = 18f;
    [SerializeField] float projectileLifetime = 3f;
    [Tooltip("0 = no max distance (lifetime only).")]
    [SerializeField] float projectileMaxDistance;
    [Tooltip("Projectiles spawned per fire. 1 = single shot (revolver/bow).")]
    [SerializeField, Min(1)] int projectileCount = 1;
    [Tooltip("Total horizontal fan width in degrees across all projectiles. 0 = all share facing.")]
    [SerializeField, Min(0f)] float spreadAngleDegrees;
    [Tooltip("Clip frame at which projectiles spawn (delay from attack start).")]
    [SerializeField, Min(0)] int projectileSpawnAtFrame;
    [Tooltip("Frames per second used to convert projectileSpawnAtFrame to delay. Leave 0 to use 30.")]
    [SerializeField, Min(0f)] float projectileFramesPerSecond;
    [Tooltip("Layers that stop projectiles (walls). Separate from hitLayers damage targets.")]
    [SerializeField] LayerMask projectileObstacleLayers;

    [Header("Muzzle VFX")]
    [Tooltip("Optional muzzle flash. Empty prefab = no VFX. Timed independently of projectiles.")]
    [SerializeField] RangedMuzzleVfx muzzleVfx;

    [Header("Shell VFX")]
    [Tooltip("Optional shell eject VFX. Empty = no shells.")]
    [SerializeField] GameObject shellVfx;
    [Tooltip("Delay in seconds from attack start before spawning shell VFX.")]
    [SerializeField, Min(0f)] float shellVfxDelay;
    [Tooltip("Offset from the fire point (or attacker) in facing-local space (forward = +Z).")]
    [SerializeField] Vector3 shellVfxLocalOffset;
    [Tooltip("Extra Euler rotation (degrees) applied after facing, in local space.")]
    [SerializeField] Vector3 shellVfxLocalEulerAngles;

    [Header("Impact VFX")]
    [Tooltip("Spawned when a projectile hits an obstacle/wall. Empty = no VFX.")]
    [SerializeField] GameObject projectileImpactVfx;
    [Tooltip("Auto-destroy impact VFX after this many seconds. 0 = do not auto-destroy.")]
    [SerializeField, Min(0f)] float projectileImpactVfxLifetime = 1.5f;

    [Header("Attack range")]
    [Tooltip("Max horizontal strike distance. 0 = use projectileMaxDistance.")]
    [SerializeField, Min(0f)] float maxAttackRange;
    [Tooltip("Target closer than this is out of attack range (entity will reposition).")]
    [SerializeField, Min(0f)] float minAttackRange = 3f;
    [Tooltip("Total forward cone angle in degrees. 360 = distance-only.")]
    [SerializeField, Range(1f, 360f)] float attackConeAngle = 360f;
    [Tooltip("NavMesh stopping distance buffer subtracted from max attack range.")]
    [SerializeField, Min(0f)] float approachStopDistanceBuffer = 2f;

    [Header("Magazine")]
    [SerializeField, Min(1)] int magazineSize = 6;
    [Tooltip("Magazine reload duration in seconds (scaled time).")]
    [SerializeField, Min(0f)] float reloadTime = 1.5f;

    [Header("Ammo")]
    [Tooltip("Inventory item consumed to refill the magazine. Null = free reload (enemies / no requirement).")]
    [SerializeField] ItemData requiredAmmoItem;

    public float ProjectileSpeed => projectileSpeed;
    public float ProjectileLifetime => projectileLifetime;
    public float ProjectileMaxDistance => projectileMaxDistance;
    public int ProjectileCount => projectileCount;
    public float SpreadAngleDegrees => spreadAngleDegrees;
    public int ProjectileSpawnAtFrame => projectileSpawnAtFrame;
    public float ProjectileFramesPerSecond => projectileFramesPerSecond;
    public LayerMask ProjectileObstacleLayers =>
        projectileObstacleLayers.value != 0
            ? projectileObstacleLayers
            : (LayerMask)LayerMask.GetMask("Obstacle");
    public RangedMuzzleVfx MuzzleVfx => muzzleVfx;
    public GameObject ShellVfx => shellVfx;
    public float ShellVfxDelay => shellVfxDelay;
    public Vector3 ShellVfxLocalOffset => shellVfxLocalOffset;
    public Vector3 ShellVfxLocalEulerAngles => shellVfxLocalEulerAngles;
    public GameObject ProjectileImpactVfx => projectileImpactVfx;
    public float ProjectileImpactVfxLifetime => projectileImpactVfxLifetime;
    public float MaxAttackRange => maxAttackRange;
    public float MinAttackRange => minAttackRange;
    public float AttackConeAngle => attackConeAngle;
    public float ApproachStopDistanceBuffer => approachStopDistanceBuffer;
    public int MagazineSize => magazineSize;
    public float ReloadTime => reloadTime;
    public ItemData RequiredAmmoItem => requiredAmmoItem;

    public float ResolveProjectileSpawnDelaySeconds()
    {
        float fps = projectileFramesPerSecond > 0f ? projectileFramesPerSecond : 30f;
        return projectileSpawnAtFrame / fps;
    }
}
