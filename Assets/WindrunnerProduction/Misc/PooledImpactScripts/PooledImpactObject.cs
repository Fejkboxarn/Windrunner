using UnityEngine;

/// <summary>
/// Rigidbody-driven projectile that replaces its flight visual with an impact
/// visual when it touches a Player/Water tagged collider (or tagged parent).
/// After a short impact-visual lifetime it deactivates for pooling.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Collider))]
public sealed class PooledImpactObject : MonoBehaviour
{
    [Header("Physics & Visuals")]
    [SerializeField] private Rigidbody body;
    [SerializeField] private Collider hitCollider;
    [SerializeField] private GameObject flightVisual;
    [SerializeField] private GameObject impactVisual;

    [Header("Impact")]
    [Tooltip("Seconds that the impact visual remains visible before the object returns to the pool.")]
    [SerializeField, Min(0f)] private float impactVisualLifetime = 1.5f;

    [Tooltip("Off = projectile stops immediately; On = impact visual can drift as physics slows.")]
    [SerializeField] private bool driftAfterImpact;

    [SerializeField, Range(0f, 1f)] private float impactSpeedMultiplier = 0.25f;
    [SerializeField, Min(0f)] private float impactLinearDamping = 5f;

    [Header("Safety")]
    [Tooltip("Recycle a projectile that never contacts Player or Water.")]
    [SerializeField, Min(0.1f)] private float maximumFlightLifetime = 15f;

    private float originalLinearDamping;
    private bool originalUseGravity;
    private bool originalIsKinematic;
    private Transform ignoredOwnerRoot;

    private enum ProjectileState { Inactive, Flying, ImpactEffect }
    private ProjectileState state;
    private float returnAt;

    private void Reset()
    {
        body = GetComponent<Rigidbody>();
        hitCollider = GetComponent<Collider>();
    }

    private void Awake()
    {
        if (body == null)
            body = GetComponent<Rigidbody>();
        if (hitCollider == null)
            hitCollider = GetComponent<Collider>();

        originalLinearDamping = body.linearDamping;
        originalUseGravity = body.useGravity;
        originalIsKinematic = body.isKinematic;
        state = ProjectileState.Inactive;
    }

    public void Launch(Vector3 initialVelocity, Transform ownerRootToIgnore = null)
    {
        ignoredOwnerRoot = ownerRootToIgnore;
        state = ProjectileState.Flying;
        returnAt = Time.time + maximumFlightLifetime;

        if (flightVisual != null)
            flightVisual.SetActive(true);
        if (impactVisual != null)
            impactVisual.SetActive(false);
        if (hitCollider != null)
            hitCollider.enabled = true;

        body.isKinematic = false;
        body.useGravity = originalUseGravity;
        body.linearDamping = originalLinearDamping;
        body.linearVelocity = initialVelocity;
        body.angularVelocity = Vector3.zero;
        body.WakeUp();
    }

    private void Update()
    {
        if (state != ProjectileState.Inactive && Time.time >= returnAt)
            ReturnToPool();
    }

    private void OnTriggerEnter(Collider other)
    {
        HandleContact(other);
    }

    private void OnCollisionEnter(Collision collision)
    {
        HandleContact(collision.collider);
    }

    private void HandleContact(Collider other)
    {
        if (state != ProjectileState.Flying || other == null)
            return;

        if (ignoredOwnerRoot != null && other.transform.IsChildOf(ignoredOwnerRoot))
            return;

        if (!HasTagOnSelfOrParent(other.transform, "Player") &&
            !HasTagOnSelfOrParent(other.transform, "Water"))
            return;

        // The flying projectile is now 'destroyed': it cannot hit anything else.
        state = ProjectileState.ImpactEffect;
        if (hitCollider != null)
            hitCollider.enabled = false;
        if (flightVisual != null)
            flightVisual.SetActive(false);
        if (impactVisual != null)
            impactVisual.SetActive(true);

        if (driftAfterImpact)
        {
            body.linearVelocity *= impactSpeedMultiplier;
            body.linearDamping = impactLinearDamping;
        }
        else
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.isKinematic = true;
            body.useGravity = false;
        }

        // Recycle the entire root after any impact effect finishes.
        returnAt = Time.time + impactVisualLifetime;
        if (impactVisualLifetime <= 0f)
            ReturnToPool();
    }

    private static bool HasTagOnSelfOrParent(Transform transformToCheck, string tag)
    {
        for (Transform current = transformToCheck; current != null; current = current.parent)
        {
            if (current.CompareTag(tag))
                return true;
        }

        return false;
    }

    private void ReturnToPool()
    {
        state = ProjectileState.Inactive;
        ignoredOwnerRoot = null;

        // Clear velocities while dynamic; Unity does not accept velocity
        // writes to kinematic Rigidbodies.
        body.isKinematic = false;
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        body.isKinematic = originalIsKinematic;
        body.useGravity = originalUseGravity;
        body.linearDamping = originalLinearDamping;

        if (hitCollider != null)
            hitCollider.enabled = true;

        if (impactVisual != null)
            impactVisual.SetActive(false);
        if (flightVisual != null)
            flightVisual.SetActive(true);

        gameObject.SetActive(false);
    }
}
