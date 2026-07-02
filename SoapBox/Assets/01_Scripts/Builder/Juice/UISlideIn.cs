using System.Collections;
using DG.Tweening;
using UnityEngine;

namespace Soapbox.Builder.Juice
{
    /// <summary>
    /// DOTween entrance for a UI panel: slides in from a screen edge (or pops from a
    /// smaller scale) with an ease-out-back overshoot, optionally fading a CanvasGroup,
    /// then keeps a gentle idle float going so the UI always feels alive. Unscaled time,
    /// so it also plays while paused.
    ///
    /// The entrance starts one frame late on purpose: the very first frame after a scene
    /// load usually spikes (asset loading, shader warm-up), and an unscaled tween started
    /// inside that spike would jump straight to its end — i.e. no visible slide at all.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class UISlideIn : MonoBehaviour
    {
        public enum Entrance { None, Left, Right, Top, Bottom, ScalePop }

        [SerializeField] private Entrance _direction = Entrance.Left;
        [SerializeField, Min(0f)] private float _distance = 420f;
        [SerializeField, Min(0.05f)] private float _duration = 0.5f;
        [SerializeField, Min(0f)] private float _delay = 0f;
        [SerializeField] private Ease _ease = Ease.OutBack;

        [Header("Idle float (after the entrance)")]
        [SerializeField] private bool _idleFloat = true;
        [SerializeField, Min(0f)] private float _floatAmplitude = 5f;
        [SerializeField, Min(0.1f)] private float _floatPeriod = 2.6f;

        private RectTransform _rt;
        private CanvasGroup _group;
        private Vector2 _homePos;
        private Vector3 _homeScale;
        private bool _cached;

        /// <summary>Caps huge frame deltas (scene-load spikes) so intro tweens stay visible.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitDOTweenSettings()
        {
            DOTween.useSmoothDeltaTime = true;
        }

        private void Awake() => Cache();

        private void Cache()
        {
            if (_cached) return;
            _rt = GetComponent<RectTransform>();
            _group = GetComponent<CanvasGroup>();
            _homePos = _rt.anchoredPosition;
            _homeScale = _rt.localScale;
            _cached = true;
        }

        private void OnEnable()
        {
            Cache();
            _rt.DOKill();
            if (_group != null) _group.DOKill();

            // Hide immediately (no one-frame flash at the authored pose)...
            _rt.anchoredPosition = _homePos + Offset();
            _rt.localScale = _direction == Entrance.ScalePop ? _homeScale * 0.55f : _homeScale;
            if (_group != null) _group.alpha = 0f;

            // ...then play the entrance once the frame rate has settled: a scene load
            // freezes several frames, and a tween started inside the freeze would be
            // fast-forwarded to its end (panel appears to "teleport" into place).
            StartCoroutine(PlayWhenStable());
        }

        private IEnumerator PlayWhenStable()
        {
            yield return UIJuiceTime.WaitForStableFrames();

            Sequence seq = DOTween.Sequence()
                .SetUpdate(true)
                .SetLink(gameObject, LinkBehaviour.KillOnDisable)
                .SetDelay(_delay);

            if (_direction == Entrance.ScalePop)
                seq.Join(_rt.DOScale(_homeScale, _duration).SetEase(_ease));
            else if (_direction != Entrance.None)
                seq.Join(_rt.DOAnchorPos(_homePos, _duration).SetEase(_ease));

            if (_group != null)
                seq.Join(_group.DOFade(1f, _duration * 0.8f).SetEase(Ease.OutQuad));

            if (_idleFloat)
                seq.AppendCallback(StartIdleFloat);
        }

        private void OnDisable()
        {
            // Coroutine stops and tweens are auto-killed via SetLink; restore the pose.
            _rt.anchoredPosition = _homePos;
            _rt.localScale = _homeScale;
            if (_group != null) _group.alpha = 1f;
        }

        private void StartIdleFloat()
        {
            _rt.DOAnchorPosY(_homePos.y + _floatAmplitude, _floatPeriod * 0.5f)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetUpdate(true)
                .SetLink(gameObject, LinkBehaviour.KillOnDisable);
        }

        private Vector2 Offset()
        {
            switch (_direction)
            {
                case Entrance.Left: return new Vector2(-_distance, 0f);
                case Entrance.Right: return new Vector2(_distance, 0f);
                case Entrance.Top: return new Vector2(0f, _distance);
                case Entrance.Bottom: return new Vector2(0f, -_distance);
                default: return Vector2.zero;
            }
        }
    }
}
