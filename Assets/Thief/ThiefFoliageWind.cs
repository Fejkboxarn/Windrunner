using MagicaCloth2;
using UnityEngine;
using Windrunner.Foliage;

namespace Windrunner.Production
{
    // Sample after the environment publishes, before Magica's post-LateUpdate simulation.
    [DefaultExecutionOrder(10100), DisallowMultipleComponent]
    public sealed class ThiefFoliageWind : MonoBehaviour
    {
        [Tooltip("Magica wind speed at foliage strength 1. Zero disconnects the local wind.")]
        [Range(0, 15)] public float speedPerStrength = 7.5f;
        MagicaWindZone zone;

        void LateUpdate()
        {
            if (speedPerStrength <= 0 || !FoliageEnvironment.TrySampleWind(transform.position,
                    out var direction, out var strength, out var turbulence))
            {
                if (zone) zone.enabled = false;
                return;
            }

            if (!zone)
            {
                var anchor = new GameObject("Local foliage wind");
                anchor.transform.SetParent(transform, false);
                anchor.transform.localPosition = Vector3.up;
                zone = anchor.AddComponent<MagicaWindZone>();
                zone.mode = MagicaWindZone.Mode.SphereDirection;
                zone.radius = 1.35f;
            }
            zone.SetWindDirection(direction);
            zone.main = Mathf.Clamp(strength * speedPerStrength, 0, 30);
            zone.turbulence = Mathf.Clamp01(turbulence);
            zone.enabled = true;
        }

        void OnDisable() { if (zone) zone.enabled = false; }
        void OnDestroy() { if (zone) Destroy(zone.gameObject); }
    }
}
