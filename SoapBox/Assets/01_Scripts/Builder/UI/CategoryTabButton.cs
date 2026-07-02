using UnityEngine;
using UnityEngine.UI;
using Soapbox.Builder.Parts;

namespace Soapbox.Builder.UI
{
    /// <summary>
    /// A part-browser filter tab. Clicking it filters the <see cref="PartBrowserUI"/> to a
    /// single category, or shows everything when <see cref="_category"/> is left empty (an
    /// "All" tab).
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class CategoryTabButton : MonoBehaviour
    {
        [SerializeField] private PartBrowserUI _browser;
        [Tooltip("Category to filter to. Leave empty for an \"All\" tab that clears the filter.")]
        [SerializeField] private PartCategory _category;

        private void Start()
        {
            GetComponent<Button>().onClick.AddListener(OnClick);
        }

        private void OnClick()
        {
            if (_browser != null) _browser.SetCategoryFilter(_category);
        }
    }
}
