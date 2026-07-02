using UnityEngine;

namespace Soapbox.Builder.Juice
{
    /// <summary>
    /// Trauma-based camera shake (Perlin noise, squared falloff). Call
    /// <see cref="Shake"/> from anywhere — the shaker self-installs on the main camera.
    /// Runs after the camera controllers and removes its own previous offset each frame,
    /// so it never fights or drifts whatever moves the camera.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public sealed class CameraShaker : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float _maxOffset = 0.18f;
        [SerializeField, Min(0f)] private float _maxRollDegrees = 1.2f;
        [SerializeField, Min(0.1f)] private float _decayPerSecond = 1.6f;
        [SerializeField, Min(1f)] private float _frequency = 22f;

        private static CameraShaker _instance;

        private float _trauma;
        private float _seed;
        private Vector3 _appliedOffset;
        private Quaternion _appliedRoll = Quaternion.identity;

        /// <summary>Adds trauma (0..1). Small bumps ~0.3, big events ~0.6.</summary>
        public static void Shake(float trauma)
        {
            if (_instance == null)
            {
                Camera cam = Camera.main;
                if (cam == null) return;
                _instance = cam.GetComponent<CameraShaker>();
                if (_instance == null) _instance = cam.gameObject.AddComponent<CameraShaker>();
            }

            _instance._trauma = Mathf.Clamp01(_instance._trauma + trauma);
        }

        private void Awake()
        {
            _seed = Random.value * 100f;
        }

        private void LateUpdate()
        {
            // Undo last frame's shake first, so the offset never accumulates even if the
            // camera controller didn't rewrite the pose this frame.
            transform.position -= _appliedOffset;
            transform.rotation *= Quaternion.Inverse(_appliedRoll);
            _appliedOffset = Vector3.zero;
            _appliedRoll = Quaternion.identity;

            if (_trauma <= 0f) return;
            _trauma = Mathf.Max(0f, _trauma - _decayPerSecond * Time.unscaledDeltaTime);

            float strength = _trauma * _trauma; // squared: gentle tail, punchy peak
            float t = Time.unscaledTime * _frequency;

            Vector3 offset = new Vector3(
                Mathf.PerlinNoise(_seed, t) * 2f - 1f,
                Mathf.PerlinNoise(_seed + 17f, t) * 2f - 1f,
                0f) * (_maxOffset * strength);
            offset = transform.rotation * offset; // shake in the camera's plane

            float roll = (Mathf.PerlinNoise(_seed + 31f, t) * 2f - 1f) * _maxRollDegrees * strength;

            _appliedOffset = offset;
            _appliedRoll = Quaternion.Euler(0f, 0f, roll);
            transform.position += _appliedOffset;
            transform.rotation *= _appliedRoll;
        }
    }
}
