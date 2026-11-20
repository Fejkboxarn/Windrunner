using UnityEngine;

/// <summary>
/// Pre-creates two projectiles and optionally launches one every spawnInterval seconds.
/// Never instantiates more than two, and never replaces an active pooled object.
/// </summary>
public sealed class PooledImpactSpawner : MonoBehaviour
{
    [Header("Prefab & Launch")]
    [SerializeField] private PooledImpactObject projectilePrefab;
    [SerializeField] private Transform spawnPoint;
    [SerializeField, Min(0f)] private float launchSpeed = 15f;

    [Tooltip("Optional: Ignore the spawning character's own colliders.")]
    [SerializeField] private Transform ignoredOwnerRoot;

    [Header("Automatic Spawning")]
    [SerializeField] private bool autoSpawn = true;
    [SerializeField] private bool spawnImmediately = true;
    [SerializeField, Min(0.05f)] private float spawnInterval = 2f;

    private readonly PooledImpactObject[] pool = new PooledImpactObject[2];
    private float nextSpawnTime;
    private bool initialized;

    private void Awake()
    {
        if (projectilePrefab == null)
        {
            Debug.LogError("PooledImpactSpawner needs a PooledImpactObject prefab.", this);
            enabled = false;
            return;
        }

        for (int i = 0; i < pool.Length; i++)
        {
            // Leave spawned physics objects unparented: a moving spawner must
            // not indirectly move Rigidbody instances.
            PooledImpactObject instance = Instantiate(projectilePrefab);
            instance.name = projectilePrefab.name + "_Pooled_" + (i + 1);
            instance.gameObject.SetActive(false);
            pool[i] = instance;
        }

        initialized = true;
        ScheduleNextSpawn();
    }

    private void OnEnable()
    {
        // Awake runs before OnEnable when the component is first initialized.
        if (initialized)
            ScheduleNextSpawn();
    }

    private void Update()
    {
        if (!initialized || !autoSpawn || Time.time < nextSpawnTime)
            return;

        // Missed spawns do not queue up if both pool slots are occupied.
        Spawn();
        nextSpawnTime = Time.time + Mathf.Max(0.05f, spawnInterval);
    }

    private void ScheduleNextSpawn()
    {
        nextSpawnTime = Time.time + (spawnImmediately ? 0f : Mathf.Max(0.05f, spawnInterval));
    }

    /// <summary>
    /// Manually launches one available projectile, or does nothing if both
    /// pool slots are in use. Can be called from a UnityEvent.
    /// </summary>
    [ContextMenu("Spawn Object")]
    public void Spawn()
    {
        if (!initialized)
            return;

        Transform origin = spawnPoint != null ? spawnPoint : transform;

        foreach (PooledImpactObject projectile in pool)
        {
            if (projectile == null || projectile.gameObject.activeSelf)
                continue;

            projectile.transform.SetPositionAndRotation(origin.position, origin.rotation);
            projectile.gameObject.SetActive(true);
            projectile.Launch(origin.forward * launchSpeed, ignoredOwnerRoot);
            return;
        }
    }

    private void OnDestroy()
    {
        foreach (PooledImpactObject projectile in pool)
        {
            if (projectile != null)
                Destroy(projectile.gameObject);
        }
    }
}
