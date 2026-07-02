using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using Soapbox.Builder.Parts;

namespace Soapbox.Builder.UI
{
    /// <summary>
    /// A part-browser filter tab. Clicking it filters the <see cref="PartBrowserUI"/> to a
    /// single category, or shows everything when <see cref="_category"/> is left empty (an
    /// "All" tab). Tracks the browser's current filter to show a juicy selected state:
    /// the active tab tweens to the selected colour and bounces, the others settle back.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class CategoryTabButton : MonoBehaviour
    {
        [SerializeField] private PartBrowserUI _browser;
        [Tooltip("Category to filter to. Leave empty for an \"All\" tab that clears the filter.")]
        [SerializeField] private PartCategory _category;

        [Header("Selected state")]
        [SerializeField] private Color _selectedColor = new Color32(255, 196, 0, 255);
        [SerializeField] private Color _normalColor = new Color32(41, 171, 226, 255);
        [SerializeField] private Color _selectedTextColor = new Color32(38, 42, 74, 255);
        [SerializeField] private Color _normalTextColor = Color.white;

        private Image _image;
        private Text _label;

        private void Awake()
        {
            _image = GetComponent<Image>();
            _label = GetComponentInChildren<Text>();
        }

        private void Start()
        {
            GetComponent<Button>().onClick.AddListener(OnClick);

            if (_browser != null)
            {
                _browser.FilterChanged += OnFilterChanged;
                Apply(_browser.CurrentFilter == _category, instant: true);
            }
        }

        private void OnDestroy()
        {
            if (_browser != null) _browser.FilterChanged -= OnFilterChanged;
        }

        private void OnClick()
        {
            if (_browser != null) _browser.SetCategoryFilter(_category);
        }

        private void OnFilterChanged(PartCategory filter) => Apply(filter == _category, instant: false);

        private void Apply(bool selected, bool instant)
        {
            Color fill = selected ? _selectedColor : _normalColor;
            Color text = selected ? _selectedTextColor : _normalTextColor;

            if (instant)
            {
                if (_image != null) _image.color = fill;
                if (_label != null) _label.color = text;
                return;
            }

            if (_image != null)
            {
                _image.DOKill();
                _image.DOColor(fill, 0.2f).SetUpdate(true).SetLink(gameObject, LinkBehaviour.KillOnDisable);
            }
            if (_label != null)
            {
                _label.DOKill();
                _label.DOColor(text, 0.2f).SetUpdate(true).SetLink(gameObject, LinkBehaviour.KillOnDisable);
            }

            // The newly selected tab gets a little victory bounce.
            if (selected)
                transform.DOPunchScale(new Vector3(0.12f, 0.12f, 0f), 0.28f, 7, 0.8f)
                    .SetUpdate(true)
                    .SetLink(gameObject, LinkBehaviour.KillOnDisable);
        }
    }
}
