using System.Collections;
using UnityEngine;

namespace Soapbox.Builder.Juice
{
    /// <summary>
    /// Spawn juice for a placed part: a squash-and-stretch pop plus an optional one-shot
    /// particle burst. Lives on the part prefab root, so every spawn path (placement,
    /// duplicate, load, chassis menu) gets it for free. Fires when the part becomes active
    /// (the placement ghost is inactive until committed, so it never pops while ghosting).
    /// The transform settles back to its captured scale, keeping the builder's unit-scale
    /// invariant once the pop finishes.
    /// </summary>
    public sealed class PartJuice : MonoBehaviour
    {
        [Tooltip("Optional particle burst spawned at the part's position on spawn.")]
        [SerializeField] private GameObject _spawnFx;
        [SerializeField, Min(0.05f)] private float _duration = 0.35f;
        [SerializeField] private float _startSquash = 0.6f;

        private Transform _t;
        private Vector3 _to;
        private bool _captured;

        private void Awake()
        {
            _t = transform;
            _to = _t.localScale;
            _captured = true;
        }

        private void OnEnable()
        {
            if (!_captured) return;
            if (_spawnFx != null) Instantiate(_spawnFx, _t.position, Quaternion.identity);
            StopAllCoroutines();
            StartCoroutine(Pop());
        }

        private IEnumerator Pop()
        {
            float time = 0f;
            while (time < _duration)
            {
                time += Time.deltaTime;
                float k = Mathf.Clamp01(time / _duration);

                // Ease-out-back gives an overshoot so Y stretches past 1 before settling.
                float ey = EaseOutBack(k, 2.4f);
                float y = Mathf.Lerp(_startSquash, 1f, ey);
                float xz = 1f / Mathf.Sqrt(Mathf.Max(0.2f, y)); // rough volume preservation

                _t.localScale = new Vector3(_to.x * xz, _to.y * y, _to.z * xz);
                yield return null;
            }
            _t.localScale = _to;
        }

        private static float EaseOutBack(float x, float s)
        {
            float c3 = s + 1f;
            float xm = x - 1f;
            return 1f + c3 * xm * xm * xm + s * xm * xm;
        }
    }
}
