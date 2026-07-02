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

        private bool _on;

        private void Start()
        {
            if (_toggleButton != null) _toggleButton.onClick.AddListener(Toggle);

            if (_swatchButtons != null)
            {
                for (int i = 0; i < _swatchButtons.Length; i++)
                {
                    if (_swatchButtons[i] == null) continue;
                    Color c = (_swatchColors != null && i < _swatchColors.Length) ? _swatchColors[i] : Color.white;
                    _swatchButtons[i].onClick.AddListener(() => Pick(c));
                }
            }

            if (_sizeUpButton != null) _sizeUpButton.onClick.AddListener(() => Resize(_sizeStep));
            if (_sizeDownButton != null) _sizeDownButton.onClick.AddListener(() => Resize(-_sizeStep));
            if (_eraserButton != null) _eraserButton.onClick.AddListener(() => Pick(_eraseColor));

            Refresh();
        }

        private void Toggle()
        {
            _on = !_on;
            if (_builder != null) _builder.SetPaintMode(_on);
            Refresh();
        }

        private void Pick(Color c)
        {
            if (_painter != null) _painter.SetColor(c);
        }

        private void Resize(int delta)
        {
            if (_painter != null) _painter.BrushRadius += delta;
        }

        private void Refresh()
        {
            if (_toggleLabel != null) _toggleLabel.text = _on ? "Brush: ON" : "Brush: OFF";
        }
    }
}
