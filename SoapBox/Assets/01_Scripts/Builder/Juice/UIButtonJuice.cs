using UnityEngine;
using UnityEngine.EventSystems;

namespace Soapbox.Builder.Juice
{
    /// <summary>
    /// Hover/press juice for a uGUI element: smoothly scales up on hover and squashes on press.
    /// Uses unscaled time so it works while paused. Added automatically to buttons by
    /// <see cref="UIJuiceInstaller"/>, or placed directly on a widget.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class UIButtonJuice : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private float _hoverScale = 1.08f;
        [SerializeField] private float _pressScale = 0.9f;
        [SerializeField] private float _speed = 16f;

        private RectTransform _rt;
        private Vector3 _base;
        private float _target = 1f;
        private bool _hover;
        private bool _press;

        private void Awake()
        {
            _rt = GetComponent<RectTransform>();
            _base = _rt.localScale;
        }

        private void OnEnable()
        {
            _hover = _press = false;
            _target = 1f;
            if (_rt != null) _rt.localScale = _base;
        }

        public void OnPointerEnter(PointerEventData e) { _hover = true; Retarget(); }
        public void OnPointerExit(PointerEventData e) { _hover = false; _press = false; Retarget(); }
        public void OnPointerDown(PointerEventData e) { _press = true; Retarget(); }
        public void OnPointerUp(PointerEventData e) { _press = false; Retarget(); }

        private void Retarget() => _target = _press ? _pressScale : (_hover ? _hoverScale : 1f);

        private void Update()
        {
            if (_rt == null) return;
            _rt.localScale = Vector3.Lerp(_rt.localScale, _base * _target, 1f - Mathf.Exp(-_speed * Time.unscaledDeltaTime));
        }
    }
}
