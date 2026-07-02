using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using Soapbox.Builder.Core;

namespace Soapbox.Builder.UI
{
    /// <summary>
    /// Wires the builder toolbar buttons (save, load, delete, duplicate, paint, test,
    /// undo, redo) to the <see cref="BuilderController"/>. All references are optional so
    /// a HUD can expose only the buttons it needs.
    /// </summary>
    public sealed class BuilderHUD : MonoBehaviour
    {
        [SerializeField] private BuilderController _builder;

        [Header("Buttons")]
        [SerializeField] private Button _saveButton;
        [SerializeField] private Button _loadButton;
        [SerializeField] private Button _deleteButton;
        [SerializeField] private Button _duplicateButton;
        [SerializeField] private Button _paintButton;
        [SerializeField] private Button _testButton;
        [SerializeField] private Button _undoButton;
        [SerializeField] private Button _redoButton;
        [SerializeField] private Button _chassisButton;

        [Header("Fields")]
        [SerializeField] private InputField _nameField;
        [SerializeField] private Text _statusText;
        [SerializeField] private Color _paintColor = Color.red;

        [Header("Test mode")]
        [Tooltip("Shown only while test-driving; returns to build mode.")]
        [SerializeField] private Button _backButton;
        [Tooltip("UI roots hidden while test-driving and revealed again on Back.")]
        [SerializeField] private GameObject[] _hiddenWhileTesting;

        private void Start()
        {
            Wire(_saveButton, OnSave);
            Wire(_loadButton, OnLoad);
            Wire(_deleteButton, () => _builder.DeleteSelected());
            Wire(_duplicateButton, () => _builder.DuplicateSelected());
            Wire(_paintButton, () => _builder.PaintSelected(_paintColor));
            Wire(_testButton, OnTest);
            Wire(_undoButton, () => _builder.Undo());
            Wire(_redoButton, () => _builder.Redo());
            Wire(_chassisButton, () => _builder.OpenChassisMenu());
            Wire(_backButton, OnBack);

            if (_backButton != null) _backButton.gameObject.SetActive(false);

            if (_builder != null)
            {
                _builder.History.Changed += RefreshUndoRedo;
                RefreshUndoRedo();
            }
        }

        private void OnDestroy()
        {
            if (_builder != null) _builder.History.Changed -= RefreshUndoRedo;
        }

        /// <summary>Sets the colour applied by the Paint button (e.g. from a colour picker).</summary>
        public void SetPaintColor(Color color) => _paintColor = color;

        private void OnSave()
        {
            _builder.Save(VehicleName());
            SetStatus($"Saved '{VehicleName()}'.");
            Flash(_saveButton, new Color32(62, 197, 75, 255)); // success green blink
        }

        private void OnLoad()
        {
            _builder.Load(VehicleName());
            SetStatus($"Loaded '{VehicleName()}'.");
        }

        private void OnTest()
        {
            if (_builder.TestVehicle(out string error))
            {
                SetStatus("Driving!");
                SetTestingUI(true);
            }
            else
            {
                SetStatus(error);
                ShakeTestButton(); // "nope" wobble + red blink
            }
        }

        private void OnBack()
        {
            _builder.StopTest();
            SetTestingUI(false); // panels replay their slide-in entrance — free juice
            SetStatus("Back to the garage!");
        }

        /// <summary>Swaps the HUD between build panels and the test-drive Back button.</summary>
        private void SetTestingUI(bool testing)
        {
            if (_hiddenWhileTesting != null)
                foreach (GameObject go in _hiddenWhileTesting)
                    if (go != null) go.SetActive(!testing);

            if (_backButton != null) _backButton.gameObject.SetActive(testing);
        }

        private void ShakeTestButton()
        {
            if (_testButton == null) return;

            Transform t = _testButton.transform;
            t.DOKill(true);
            t.DOShakeRotation(0.45f, new Vector3(0f, 0f, 8f), 20, 90f)
                .SetUpdate(true)
                .SetLink(_testButton.gameObject, LinkBehaviour.KillOnDisable);

            Flash(_testButton, new Color32(232, 68, 58, 255)); // failure red blink
        }

        /// <summary>Briefly blinks a button's image to a colour, then returns to its own.</summary>
        private static void Flash(Button button, Color color)
        {
            Image img = button != null ? button.targetGraphic as Image : null;
            if (img == null) return;

            img.DOKill(true);
            Color original = img.color;
            DOTween.Sequence()
                .Append(img.DOColor(color, 0.08f))
                .Append(img.DOColor(original, 0.4f))
                .SetUpdate(true)
                .SetLink(button.gameObject, LinkBehaviour.KillOnDisable);
        }

        private string VehicleName() =>
            _nameField != null && !string.IsNullOrWhiteSpace(_nameField.text) ? _nameField.text : "New Vehicle";

        private void SetStatus(string message)
        {
            if (_statusText != null) _statusText.text = message;
        }

        private void RefreshUndoRedo()
        {
            if (_undoButton != null) _undoButton.interactable = _builder.History.CanUndo;
            if (_redoButton != null) _redoButton.interactable = _builder.History.CanRedo;
        }

        private static void Wire(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button != null) button.onClick.AddListener(action);
        }
    }
}
