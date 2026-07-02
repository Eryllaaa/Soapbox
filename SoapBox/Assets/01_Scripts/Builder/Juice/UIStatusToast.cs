using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace Soapbox.Builder.Juice
{
    /// <summary>
    /// Turns a plain status <see cref="Text"/> into a toast: whenever the text changes it
    /// pops in with a punch, holds, then fades out on its own. Works with code that just
    /// sets <c>text.text</c> (e.g. BuilderHUD) — no extra wiring needed. Unscaled time.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class UIStatusToast : MonoBehaviour
    {
        [SerializeField] private Text _text;
        [SerializeField, Min(0f)] private float _hold = 2.4f;
        [SerializeField, Min(0.05f)] private float _fadeDuration = 0.5f;

        private CanvasGroup _group;
        private RectTransform _rt;
        private Vector3 _baseScale;
        private string _lastText;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            _rt = GetComponent<RectTransform>();
            _baseScale = _rt.localScale;
            if (_text == null) _text = GetComponent<Text>();
            _group.alpha = 0f;
        }

        private void Update()
        {
            string current = _text != null ? _text.text : null;
            if (current == _lastText) return;

            _lastText = current;
            if (string.IsNullOrEmpty(current)) { _group.alpha = 0f; return; }
            Show();
        }

        private void Show()
        {
            _group.DOKill();
            _rt.DOKill();
            _rt.localScale = _baseScale;

            _group.alpha = 1f;
            _rt.DOPunchScale(new Vector3(0.12f, 0.12f, 0f), 0.35f, 8, 0.8f)
                .SetUpdate(true)
                .SetLink(gameObject, LinkBehaviour.KillOnDisable);

            _group.DOFade(0f, _fadeDuration)
                .SetDelay(_hold)
                .SetUpdate(true)
                .SetLink(gameObject, LinkBehaviour.KillOnDisable);
        }

        private void OnDisable()
        {
            _rt.localScale = _baseScale;
        }
    }
}
