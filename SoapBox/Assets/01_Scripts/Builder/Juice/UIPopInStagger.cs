using DG.Tweening;
using UnityEngine;

namespace Soapbox.Builder.Juice
{
    /// <summary>
    /// Pops the element in with an ease-out-back scale, delayed by its sibling index so a
    /// grid of items (e.g. the part browser entries) cascades in one after the other.
    /// Lives on the item prefab. Unscaled time.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class UIPopInStagger : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float _perItemDelay = 0.035f;
        [SerializeField, Min(0.05f)] private float _duration = 0.3f;
        [SerializeField, Range(0f, 1f)] private float _fromScale = 0.4f;

        private RectTransform _rt;
        private Vector3 _baseScale;
        private bool _cached;

        private void Awake()
        {
            if (_cached) return;
            _rt = GetComponent<RectTransform>();
            _baseScale = _rt.localScale;
            _cached = true;
        }

        private void OnEnable()
        {
            // Hide now, pop once the frame rate has settled — dodges the scene-load
            // freeze that would otherwise fast-forward the tween to its end (see UISlideIn).
            _rt.localScale = _baseScale * _fromScale;
            StartCoroutine(PopWhenStable());
        }

        private System.Collections.IEnumerator PopWhenStable()
        {
            yield return UIJuiceTime.WaitForStableFrames();
            _rt.DOScale(_baseScale, _duration)
                .SetEase(Ease.OutBack)
                .SetDelay(transform.GetSiblingIndex() * _perItemDelay)
                .SetUpdate(true)
                .SetLink(gameObject, LinkBehaviour.KillOnDisable);
        }

        private void OnDisable()
        {
            _rt.localScale = _baseScale;
        }
    }
}
