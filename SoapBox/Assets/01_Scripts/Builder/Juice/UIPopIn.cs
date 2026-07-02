using UnityEngine;

namespace Soapbox.Builder.Juice
{
    /// <summary>
    /// Pops a UI element in whenever it is enabled: scales from a shrunk start up to its
    /// authored scale with an ease-out-back overshoot. Uses unscaled time so it also plays
    /// while the game is paused. Add to panels/menus for entrance juice.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class UIPopIn : MonoBehaviour
    {
        [SerializeField, Min(0.05f)] private float _duration = 0.28f;
        [SerializeField] private float _overshoot = 1.7f;
        [SerializeField] private Vector3 _from = new Vector3(0.6f, 0.6f, 1f);
        [SerializeField, Min(0f)] private float _delay = 0f;

        private RectTransform _rt;
        private Vector3 _to;
        private float _time;
        private bool _playing;

        private void Awake()
        {
            _rt = GetComponent<RectTransform>();
            _to = _rt.localScale;
        }

        private void OnEnable()
        {
            _time = -_delay;
            _playing = true;
            _rt.localScale = Vector3.Scale(_to, _from);
        }

        private void Update()
        {
            if (!_playing) return;

            _time += Time.unscaledDeltaTime;
            if (_time < 0f) return;

            float k = Mathf.Clamp01(_time / _duration);
            float e = EaseOutBack(k, _overshoot);
            _rt.localScale = Vector3.LerpUnclamped(Vector3.Scale(_to, _from), _to, e);

            if (k >= 1f)
            {
                _rt.localScale = _to;
                _playing = false;
            }
        }

        private static float EaseOutBack(float x, float s)
        {
            float c3 = s + 1f;
            float xm = x - 1f;
            return 1f + c3 * xm * xm * xm + s * xm * xm;
        }
    }
}
