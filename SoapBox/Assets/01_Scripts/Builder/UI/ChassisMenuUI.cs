using UnityEngine;
using Soapbox.Builder.Core;
using Soapbox.Builder.Parts;
using Soapbox.Builder.SaveSystem;

namespace Soapbox.Builder.UI
{
    /// <summary>
    /// The launch / "change chassis" menu. Lists every chassis-role part from the catalog as a
    /// clickable button; choosing one tells the <see cref="BuilderController"/> to start a build
    /// with that chassis. Reuses the <see cref="PartButton"/> prefab for entries.
    /// </summary>
    public sealed class ChassisMenuUI : MonoBehaviour
    {
        [SerializeField] private BuilderController _builder;
        [SerializeField] private PartCatalog _catalog;
        [SerializeField] private Transform _content;
        [SerializeField] private PartButton _buttonPrefab;

        private bool _built;

        private void OnEnable()
        {
            if (!_built) Build();
        }

        private void Build()
        {
            if (_catalog == null || _content == null || _buttonPrefab == null) return;

            var parts = _catalog.Parts;
            for (int i = 0; i < parts.Count; i++)
            {
                PartData data = parts[i];
                if (data == null || data.Category == null || data.Category.Role != VehicleRole.Chassis) continue;

                PartButton button = Instantiate(_buttonPrefab, _content);
                button.Bind(data, d => _builder.ChooseChassis(d));
            }

            _built = true;
        }
    }
}
