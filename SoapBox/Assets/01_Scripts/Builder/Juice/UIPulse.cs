using DG.Tweening;
using UnityEngine;

namespace Soapbox.Builder.Juice
{
    /// <summary>
    /// Looping attention pulse (Mario-Kart "GO!" style): gently scales up and down forever,
    /// with an optional slow rotation wiggle. Put it on a label or icon you want the player
    /// to look at (e.g. the TEST button text) — not on the Button itself, so it doesn't
    /// fight the hover juice. Unscaled time.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class UIPulse : MonoBehaviour
    {
        [SerializeField, Range(0f, 0.5f)] private float _scaleAmount = 0.06f;
        [SerializeField, Min(0.1f)] private float _period = 0.9f;
        [Tooltip("Rotation wiggle in degrees around Z (0 = no wiggle).")]
        [SerializeField, Range(0f, 15f)] private float _wiggleDegrees = 2f;
        [SerializeField, Min(0f)] private float _delay = 0f;

        private RectTransform _rt;
        private Vector3 _baseScale;
        private Vector3 _baseEuler;
        private bool _cached;

        private void Awake()
        {
            if (_cached) return;
            _rt = GetComponent<RectTransform>();
            _baseScale = _rt.localScale;
            _baseEuler = _rt.localEulerAngles;
            _cached = true;
        }

        private void OnEnable()
        {
            _rt.DOScale(_baseScale * (1f + _scaleAmount), _period * 0.5f)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetDelay(_delay)
                .SetUpdate(true)
                .SetLink(gameObject, LinkBehaviour.KillOnDisable);

            if (_wiggleDegrees > 0f)
            {
                _rt.localEulerAngles = _baseEuler + new Vector3(0f, 0f, -_wiggleDegrees);
                _rt.DOLocalRotate(_baseEuler + new Vector3(0f, 0f, _wiggleDegrees), _period)
                    .SetEase(Ease.InOutSine)
                    .SetLoops(-1, LoopType.Yoyo)
                    .SetDelay(_delay)
                    .SetUpdate(true)
                    .SetLink(gameObject, LinkBehaviour.KillOnDisable);
            }
        }

        private void OnDisable()
        {
            _rt.localScale = _baseScale;
            _rt.localEulerAngles = _baseEuler;
        }
    }
}
