using UnityEngine;

namespace PVVT.Environment
{
    public enum PropKind
    {
        Cone = 0,
        BreakablePole = 1,
        BreakableCrate = 2,
        Barrel = 3,
        Rock = 4,
        Barrier = 5
    }

    /// <summary>
    /// Gives environment props realistic physical reactions to vehicle impacts:
    /// - Cones fly and tumble without damaging a 14-ton armored hull
    /// - Light poles and signs use a breakable FixedJoint so they snap cleanly on impact and kill lamp emission
    /// - Crates shatter into flying wooden planks (on IgnoreRaycast layer so wheels never wedge on them)
    /// - Concrete barriers, barrels, and rocks transfer heavy kinetic shock and sparks
    /// </summary>
    public sealed class DestructibleProp : MonoBehaviour
    {
        public PropKind Kind { get; private set; }
        public float HullDamageScale { get; private set; } = 1f;

        private Rigidbody _rb;
        private bool _detached;
        private bool _shattered;
        private Renderer _lampRenderer;
        private Material _crateDebrisMat;

        public void Configure(
            PropKind kind,
            float hullDamageScale,
            bool useBreakableJoint = false,
            Renderer lampRenderer = null,
            Material debrisMat = null)
        {
            Kind = kind;
            HullDamageScale = hullDamageScale;
            _lampRenderer = lampRenderer;
            _crateDebrisMat = debrisMat;
            _rb = GetComponent<Rigidbody>();

            if (_rb != null && useBreakableJoint)
            {
                _rb.isKinematic = false;
                var joint = gameObject.AddComponent<FixedJoint>();
                joint.breakForce = 2200f;
                joint.breakTorque = 1200f;
            }
        }

        private void OnJointBreak(float breakForce)
        {
            if (_detached) return;
            _detached = true;

            if (_lampRenderer != null && _lampRenderer.material.HasProperty("_EmissionColor"))
            {
                _lampRenderer.material.SetColor("_EmissionColor", Color.black);
            }
            SpawnImpactBurst(transform.position + Vector3.up * 0.5f, new Color(1.0f, 0.78f, 0.25f), 14, 5.5f);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (_shattered || collision.rigidbody == null) return;

            float impactSpeed = collision.relativeVelocity.magnitude;
            if (impactSpeed < 1.2f) return;

            Vector3 hitPoint = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
            Vector3 pushDir = (transform.position - collision.transform.position).normalized;
            pushDir = (pushDir + Vector3.up * 0.42f).normalized;

            if (Kind == PropKind.BreakablePole)
            {
                if (_rb != null && impactSpeed >= 2.0f)
                {
                    _rb.AddForceAtPosition(pushDir * Mathf.Clamp(impactSpeed * 95f, 220f, 1800f), hitPoint, ForceMode.Impulse);
                    _rb.AddTorque(Random.insideUnitSphere * Mathf.Clamp(impactSpeed * 35f, 60f, 450f), ForceMode.Impulse);
                }
                return;
            }

            if (Kind == PropKind.BreakableCrate && impactSpeed >= 6.5f)
            {
                ShatterCrate(hitPoint, collision.relativeVelocity);
                return;
            }

            if (_rb != null && !_rb.isKinematic)
            {
                float boost = Kind == PropKind.Cone ? 2.6f : (Kind == PropKind.Barrel ? 1.5f : 1.0f);
                _rb.AddForceAtPosition(pushDir * impactSpeed * _rb.mass * 0.22f * boost, hitPoint, ForceMode.Impulse);
            }
        }

        private void ShatterCrate(Vector3 hitPoint, Vector3 relVel)
        {
            _shattered = true;
            SpawnImpactBurst(hitPoint, new Color(0.65f, 0.50f, 0.32f), 18, 4.5f);

            Vector3 origin = transform.position;
            for (int i = 0; i < 6; i++)
            {
                var plank = GameObject.CreatePrimitive(PrimitiveType.Cube);
                plank.name = "CrateDebris";
                plank.layer = 2; // Ignore Raycast so WheelColliders never wedge on debris
                plank.transform.position = origin + Random.insideUnitSphere * 0.45f;
                plank.transform.rotation = Random.rotation;
                plank.transform.localScale = new Vector3(0.75f, 0.12f, 0.22f);

                var mr = plank.GetComponent<MeshRenderer>();
                if (mr != null && _crateDebrisMat != null)
                    mr.sharedMaterial = _crateDebrisMat;

                var drb = plank.AddComponent<Rigidbody>();
                drb.mass = 6f;
                Vector3 eject = (Random.insideUnitSphere + Vector3.up * 0.85f).normalized;
                drb.AddForce(eject * Random.Range(28f, 65f) - relVel * 0.35f, ForceMode.Impulse);
                drb.AddTorque(Random.insideUnitSphere * 18f, ForceMode.Impulse);
                Destroy(plank, 10f);
            }

            Destroy(gameObject);
        }

        public static void SpawnImpactBurst(Vector3 pos, Color color, int count, float speed)
        {
            var go = new GameObject("PVVT_ImpactSparks");
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.duration = 0.4f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed * 1.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.14f);
            main.startColor = color;
            main.gravityModifier = 1.4f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.2f;

            var pr = go.GetComponent<ParticleSystemRenderer>();
            Shader s = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (s == null) s = Shader.Find("Particles/Standard Unlit");
            if (s != null)
            {
                var mat = new Material(s);
                mat.SetColor("_BaseColor", color);
                pr.sharedMaterial = mat;
            }

            ps.Play();
            Destroy(go, 1.5f);
        }
    }
}
