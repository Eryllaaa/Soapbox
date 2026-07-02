using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using Soapbox.Builder.Core;
using Soapbox.Builder.Painting;

namespace Soapbox.Builder.UI
{
    /// <summary>
    /// Toolbar for brush texture painting: a toggle that enters/exits paint mode (via the
    /// <see cref="BuilderController"/>, which suspends placement/selection while painting),
    /// colour swatches, brush size +/- and an eraser. All references optional.
    /// Juice: the toggle tweens green/blue with a punch, the active swatch rides up a few
    /// pixels, and the size-slider handle pops on every step.
    /// </summary>
    public sealed class BrushPanelUI : MonoBehaviour
    {
        [SerializeField] private BuilderController _builder;
        [SerializeField] private TexturePainter _painter;

        [Header("Controls")]
        [SerializeField] private Button _toggleButton;
        [SerializeField] private Text _toggleLabel;
        [SerializeField] private Button[] _swatchButtons;
        [SerializeField] private Color[] _swatchColors;
        [SerializeField] private Button _sizeUpButton;
        [SerializeField] private Button _sizeDownButton;
        [SerializeField] private Button _eraserButton;
        [SerializeField] private Color _eraseColor = Color.white;
        [SerializeField, Min(1)] private int _sizeStep = 3;

        [Header("Size slider (optional, steps 1..10 mapped onto the radius range)")]
        [SerializeField] private Slider _sizeSlider;
        [SerializeField, Min(1)] private int _minRadius = 4;
        [SerializeField, Min(1)] private int _maxRadius = 40;

        [Header("Juice")]
        [SerializeField] private Color _toggleOnColor = new Color32(62, 197, 75, 255);
        [SerializeField] private Color _toggleOffColor = new Color32(41, 171, 226, 255);
        [Tooltip("How many pixels the active swatch rises above the others.")]
        [SerializeField, Min(0f)] private float _swatchRaise = 7f;

        private bool _on;
        private Vector2[] _swatchHomePos;

        private void Start()
        {
            if (_toggleButton != null) _toggleButton.onClick.AddListener(Toggle);

            if (_swatchButtons != null)
            {
                _swatchHomePos = new Vector2[_swatchButtons.Length];
                for (int i = 0; i < _swatchButtons.Length; i++)
                {
                    if (_swatchButtons[i] == null) continue;
                    _swatchHomePos[i] = ((RectTransform)_swatchButtons[i].transform).anchoredPosition;

                    int index = i;
                    Color c = (_swatchColors != null && i < _swatchColors.Length) ? _swatchColors[i] : Color.white;
                    _swatchButtons[i].onClick.AddListener(() => Pick(c, index));
                }
            }

            if (_sizeUpButton != null) _sizeUpButton.onClick.AddListener(() => Resize(_sizeStep));
            if (_sizeDownButton != null) _sizeDownButton.onClick.AddListener(() => Resize(-_sizeStep));
            if (_eraserButton != null) _eraserButton.onClick.AddListener(() => Pick(_eraseColor, -1));

            if (_sizeSlider != null)
            {
                _sizeSlider.minValue = 1f;
                _sizeSlider.maxValue = 10f;
                _sizeSlider.wholeNumbers = true;
                if (_painter != null)
                    _sizeSlider.SetValueWithoutNotify(
                        1f + 9f * Mathf.InverseLerp(_minRadius, _maxRadius, _painter.BrushRadius));
                _sizeSlider.onValueChanged.AddListener(OnSizeSlider);
            }

            Refresh();
        }

        /// <summary>Maps the 1..10 slider step onto the [min..max] brush radius range.</summary>
        private void OnSizeSlider(float step)
        {
            if (_painter != null)
                _painter.BrushRadius = Mathf.RoundToInt(Mathf.Lerp(_minRadius, _maxRadius, (step - 1f) / 9f));

            // Little pop on the handle for each step.
            if (_sizeSlider != null && _sizeSlider.handleRect != null)
            {
                _sizeSlider.handleRect.DOKill(true);
                _sizeSlider.handleRect.DOPunchScale(Vector3.one * 0.3f, 0.2f, 6, 0.6f)
                    .SetUpdate(true)
                    .SetLink(_sizeSlider.handleRect.gameObject, LinkBehaviour.KillOnDisable);
            }
        }

        private void Toggle()
        {
            _on = !_on;
            if (_builder != null) _builder.SetPaintMode(_on);

            if (_toggleButton != null)
                _toggleButton.transform.DOPunchScale(new Vector3(0.1f, 0.1f, 0f), 0.25f, 7, 0.8f)
                    .SetUpdate(true)
                    .SetLink(_toggleButton.gameObject, LinkBehaviour.KillOnDisable);

            Refresh();
        }

        /// <summary>Picks a paint colour; index -1 = eraser (no swatch highlighted).</summary>
        private void Pick(Color c, int index)
        {
            if (_painter != null) _painter.SetColor(c);
            HighlightSwatch(index);
        }

        /// <summary>Raises the active swatch a few pixels; the others settle back down.
        /// Uses anchored position (not scale) so it never fights the hover juice.</summary>
        private void HighlightSwatch(int index)
        {
            if (_swatchButtons == null || _swatchHomePos == null) return;

            for (int i = 0; i < _swatchButtons.Length; i++)
            {
                if (_swatchButtons[i] == null) continue;

                var rt = (RectTransform)_swatchButtons[i].transform;
                Vector2 target = _swatchHomePos[i] + (i == index ? Vector2.up * _swatchRaise : Vector2.zero);
                rt.DOKill();
                rt.DOAnchorPos(target, 0.22f)
                    .SetEase(Ease.OutBack)
                    .SetUpdate(true)
                    .SetLink(rt.gameObject, LinkBehaviour.KillOnDisable);
            }
        }

        private void Resize(int delta)
        {
            if (_painter != null) _painter.BrushRadius += delta;
        }

        private void Refresh()
        {
            if (_toggleLabel != null) _toggleLabel.text = _on ? "Brush: ON" : "Brush: OFF";

            if (_toggleButton != null && _toggleButton.targetGraphic != null)
            {
                _toggleButton.targetGraphic.DOKill();
                _toggleButton.targetGraphic.DOColor(_on ? _toggleOnColor : _toggleOffColor, 0.2f)
                    .SetUpdate(true)
                    .SetLink(_toggleButton.gameObject, LinkBehaviour.KillOnDisable);
            }
        }
    }
}
