using UnityEngine;

namespace Soapbox.Builder.Juice
{
    /// <summary>
    /// One-shot world-space particle bursts for builder feedback (place, delete, test...),
    /// built entirely from code — no prefab or asset needed. Particles are small untextured
    /// tinted quads (square confetti, very Mario Kart) using the URP-safe Sprites/Default
    /// shader. Each burst destroys itself after playing.
    /// </summary>
    public static class BuildParticles
    {
        private static Material _material;

        private static Material Mat()
        {
            if (_material == null)
                _material = new Material(Shader.Find("Sprites/Default"));
            return _material;
        }

        /// <summary>Colourful celebration confetti (random palette per particle).</summary>
        public static void Confetti(Vector3 position, int count = 60, float speed = 5f)
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color32(255, 196, 0, 255), 0.00f),   // yellow
                    new GradientColorKey(new Color32(41, 171, 226, 255), 0.34f),  // blue
                    new GradientColorKey(new Color32(232, 68, 58, 255), 0.67f),   // red
                    new GradientColorKey(new Color32(62, 197, 75, 255), 1.00f),   // green
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });

            var color = new ParticleSystem.MinMaxGradient(gradient)
            {
                mode = ParticleSystemGradientMode.RandomColor
            };

            Spawn(position, color, count, 0.16f, speed, lifetime: 1.1f);
        }

        /// <summary>Single-colour burst (placement plop, delete poof, chassis spawn...).</summary>
        public static void Burst(Vector3 position, Color color, int count = 24, float speed = 3.5f)
        {
            var range = new ParticleSystem.MinMaxGradient(color, Color.white);
            Spawn(position, range, count, 0.12f, speed, lifetime: 0.75f);
        }

        private static void Spawn(
            Vector3 position, ParticleSystem.MinMaxGradient color, int count, float size, float speed, float lifetime)
        {
            var go = new GameObject("FX_Burst");
            go.transform.position = position;

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); // configure before playing

            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = lifetime;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.55f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.45f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = color;
            main.gravityModifier = 1.3f;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.18f;

            // Tumbling confetti feel.
            ParticleSystem.RotationOverLifetimeModule rotation = ps.rotationOverLifetime;
            rotation.enabled = true;
            rotation.z = new ParticleSystem.MinMaxCurve(-6f, 6f);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.material = Mat();

            ps.Play();
            Object.Destroy(go, lifetime + 0.5f);
        }
    }
}
