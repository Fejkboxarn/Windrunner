using UnityEngine;

namespace AirflowPrototype
{
    // Retains the existing launch snapshot, swept Air Node check and hit events.
    // Equipped casts supply their own blade and never spawn the legacy pulse visual.
    public sealed class AirPulseProjectile : MonoBehaviour
    {
        private AirCaster _owner;
        private AirNode _target;
        // Launch-time values outlive Editor preview drafts and never change mid-flight.
        private readonly struct LaunchSettings
        {
            public readonly float Speed, Lifetime, HitRadius;
            public LaunchSettings(AirCastSettings settings)
            { Speed = settings.pulseSpeed; Lifetime = settings.pulseLifetime; HitRadius = settings.nodeHitRadius; }
        }
        private LaunchSettings _launch;
        private Vector3 _direction;
        private float _charge01;
        private float _age;
        private bool _resolved;
        private TrailRenderer _trail;
        private Vector3 _visualOffset;
        private Material _runtimeMaterial;
        private WindFlow _wind;
        private Windrunner.Daggers.DaggerCast _blade;
        private AirSlingController _sling;

        internal static void ThrowSling(AirCaster caster, AirSlingController sling,
            Windrunner.Daggers.DaggerCast blade, AirNode target)
        {
            var shot = new GameObject("Dagger throw").AddComponent<AirPulseProjectile>();
            shot._owner = caster;
            shot._target = target;
            shot._launch = new LaunchSettings(caster.Settings);
            shot._sling = sling;
            shot._blade = blade;
        }

        // A locked traversal target may wander. Use the actual blade as the swept
        // contact point and keep the lock, speed and lifetime independent of the camera.
        void AdvanceSling()
        {
            if (!_sling || !_sling.OwnsFlight(_blade) || !_target || !_target.IsAvailable)
            {
                ResolveMiss();
                return;
            }
            if (!_blade.TryLaunch()) return;
            _age += Time.deltaTime;
            var before = _blade.Position;
            var target = _target.TargetPosition;
            var point = _blade.Seek(target, _launch.Speed);
            transform.position = point;
            if (DistancePointToSegment(target, before, point) <= _launch.HitRadius) ResolveHit();
            else if (_age >= _launch.Lifetime) ResolveMiss();
        }

        public static void Spawn(
            AirCaster owner,
            AirNode target,
            Vector3 origin,
            Vector3 direction,
            float charge01,
            bool ready,
            AirCastSettings settings)
            => Spawn(owner,target,origin,direction,charge01,ready,settings,false);

        internal static void Spawn(AirCaster owner,AirNode target,Vector3 origin,Vector3 direction,
            float charge01,bool ready,AirCastSettings settings,bool perfect,Windrunner.Daggers.DaggerCast blade=null)
        {
            GameObject pulse = new GameObject(blade!=null?"Dagger throw":"Air Pulse");
            pulse.transform.position = origin;

            AirPulseProjectile projectile =
                pulse.AddComponent<AirPulseProjectile>();

            projectile._blade=blade;
            projectile.Initialize(
                owner,
                target,
                direction,
                charge01,
                ready,
                settings,
                perfect);
        }

        private void Initialize(
            AirCaster owner,
            AirNode target,
            Vector3 direction,
            float charge01,
            bool ready,
            AirCastSettings settings,
            bool perfect)
        {
            _owner = owner;
            _target = target;
            _direction = direction.sqrMagnitude > 0.0001f
                ? direction.normalized
                : transform.forward;
            _charge01 = charge01;
            _launch = new LaunchSettings(settings);
            if(owner && owner.Wind)_wind=owner.Wind.Launch(transform,_direction,perfect,charge01,_blade?.Left);
            if(_blade!=null || _wind!=null)return;

            // Converge the torso trail onto the original swept hit path without changing its trajectory.
            var visual = new GameObject("Wind emission").transform;
            visual.SetParent(transform, false);
            _visualOffset = owner ? owner.WindEmission - transform.position : Vector3.zero;
            visual.localPosition = _visualOffset;
            _trail = visual.gameObject.AddComponent<TrailRenderer>();
            _trail.time = settings.trailLifetime;
            _trail.startWidth =
                settings.trailStartWidth * Mathf.Lerp(0.75f, 1.15f, charge01);
            _trail.endWidth = settings.trailEndWidth;
            _trail.minVertexDistance = 0.025f;
            _trail.numCapVertices = 3;
            _trail.numCornerVertices = 2;
            _trail.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
            _trail.receiveShadows = false;
            _trail.AddPosition(visual.position);

            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");

            _runtimeMaterial = new Material(shader);
            _runtimeMaterial.color = ready
                ? new Color(0.84f, 0.97f, 1f, 1f)
                : new Color(0.60f, 0.82f, 0.92f, 1f);

            _trail.material = _runtimeMaterial;
            _trail.startColor = _runtimeMaterial.color;
            _trail.endColor =
                new Color(
                    _runtimeMaterial.color.r,
                    _runtimeMaterial.color.g,
                    _runtimeMaterial.color.b,
                    0.08f);
        }

        private void Update()
        {
            if (_resolved)
                return;

            if(_blade!=null)
            {
                if(_blade.Done || !_owner || !_owner.isActiveAndEnabled || !_owner.Blades ||
                    !_owner.Blades.CanSustainThrow)
                { ResolveMiss(); return; }
                if (_blade.Ability == Windrunner.Daggers.NodeAbility.AirSling) { AdvanceSling(); return; }
                bool held=!_blade.InFlight;
                if(!_blade.TryLaunch())return;
                if(held)
                {
                    _blade.BeginFlight(transform.position, _target ? _target.TargetPosition : transform.position,
                        _launch.Speed * _launch.Lifetime);
                    _wind?.BladeDeparted(transform,_blade.Left);
                }
            }
            float dt = Time.deltaTime;
            _age += dt;

            Vector3 previous = transform.position;
            Vector3 next =
                previous + _direction * (_launch.Speed * dt);

            transform.position = next;
            _blade?.Outbound(_launch.Speed);
            if(_trail)_trail.transform.localPosition = Vector3.Lerp(_visualOffset, Vector3.zero, _age / .075f);

            if (_target != null && _target.IsAvailable)
            {
                Vector3 targetPosition = _target.TargetPosition;

                float distanceNow =
                    Vector3.Distance(transform.position, targetPosition);

                float segmentDistance =
                    DistancePointToSegment(
                        targetPosition,
                        previous,
                        next);

                if (distanceNow <= _launch.HitRadius ||
                    segmentDistance <= _launch.HitRadius)
                {
                    ResolveHit();
                    return;
                }
            }

            if (_age >= _launch.Lifetime)
                ResolveMiss();
        }

        private void ResolveHit()
        {
            if (_resolved)
                return;

            _resolved = true;
            var blade = _blade;
            bool bladeHit=blade!=null;
            _blade?.Recall(_target.TargetPosition);
            _blade=null;
            _wind?.Finish(transform,true,_target.TargetPosition);
            _wind=null;

            if (_sling) _sling.ResolveFlight(blade, _target);
            else if (_owner != null)
            {
                if(bladeHit)_owner.NotifyDaggerHit(_target,_charge01);
                else _owner.NotifyPulseHit(_target,_charge01);
            }

            FinishVisual();
        }

        private void ResolveMiss()
        {
            if (_resolved)
                return;

            _resolved = true;
            var blade = _blade;
            if (blade != null) blade.Recall(blade.Ability == Windrunner.Daggers.NodeAbility.AirSling && !blade.Done
                ? blade.Position : transform.position);
            _blade=null;
            _wind?.Finish(transform,false,default);
            _wind=null;

            if (_sling) _sling.ResolveFlight(blade, null);
            else if (_owner != null && (blade == null || blade.Ability == Windrunner.Daggers.NodeAbility.AirCast))
                _owner.NotifyPulseMiss();

            FinishVisual();
        }

        private void FinishVisual()
        {
            if (_trail != null)
            {
                _trail.emitting = false;
                Destroy(gameObject, Mathf.Max(0.05f, _trail.time));
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            if (_sling && _blade != null) _sling.ResolveFlight(_blade, null);
            _blade?.Recall(transform.position);
            _wind?.Finish(transform,false,default);
            if (_runtimeMaterial != null)
                Destroy(_runtimeMaterial);
        }

        private static float DistancePointToSegment(
            Vector3 point,
            Vector3 a,
            Vector3 b)
        {
            Vector3 ab = b - a;
            float lengthSq = ab.sqrMagnitude;

            if (lengthSq <= 0.000001f)
                return Vector3.Distance(point, a);

            float t = Vector3.Dot(point - a, ab) / lengthSq;
            t = Mathf.Clamp01(t);

            Vector3 closest = a + ab * t;
            return Vector3.Distance(point, closest);
        }
    }
}
