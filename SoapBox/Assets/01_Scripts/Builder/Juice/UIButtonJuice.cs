using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Soapbox.Builder.Juice
{
    /// <summary>
    /// DOTween hover/press juice for a uGUI element: bounces up with a slight tilt on
    /// hover, squashes on press, springs back on release. Uses unscaled time so it works
    /// while paused. Added automatically to buttons by <see cref="UIJuiceInstaller"/>,
    /// or placed directly on a widget.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class UIButtonJuice : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private float _hoverScale = 1.09f;
        [SerializeField] private float _pressScale = 0.92f;
        [Tooltip("Z tilt in degrees applied while hovered, for a playful Mario-Kart lean.")]
        [SerializeField] private float _hoverTilt = 2f;
        [SerializeField, Min(0.05f)] private float _duration = 0.18f;

        private RectTransform _rt;
        private Vector3 _baseScale;
        private Vector3 _baseEuler;
        private bool _cached;

        private void Awake() => Cache();

        private void Cache()
        {
            if (_cached) return;
            _rt = GetComponent<RectTransform>();
            _baseScale = _rt.localScale;
            _baseEuler = _rt.localEulerAngles;
            _cached = true;
        }

        private void OnDisable()
        {
            // Tweens are auto-killed via SetLink; snap back to the authored pose.
            _rt.localScale = _baseScale;
            _rt.localEulerAngles = _baseEuler;
        }

        public void OnPointerEnter(PointerEventData e) => Animate(_hoverScale, -_hoverTilt, _duration, Ease.OutBack);
        public void OnPointerExit(PointerEventData e) => Animate(1f, 0f, _duration, Ease.OutQuad);
        public void OnPointerDown(PointerEventData e) => Animate(_pressScale, 0f, 0.07f, Ease.OutQuad);
        public void OnPointerUp(PointerEventData e) => Animate(_hoverScale, -_hoverTilt, 0.25f, Ease.OutBack);

        private void Animate(float scale, float tilt, float duration, Ease ease)
        {
            Cache();
            _rt.DOKill();

            _rt.DOScale(_baseScale * scale, duration)
                .SetEase(ease)
                .SetUpdate(true)
                .SetLink(gameObject, LinkBehaviour.KillOnDisable);

            _rt.DOLocalRotate(_baseEuler + new Vector3(0f, 0f, tilt), duration)
                .SetEase(Ease.OutQuad)
                .SetUpdate(true)
                .SetLink(gameObject, LinkBehaviour.KillOnDisable);
        }
    }
}
