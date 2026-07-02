using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Soapbox.Builder.Commands;
using Soapbox.Builder.Juice;
using Soapbox.Builder.Painting;
using Soapbox.Builder.Parts;
using Soapbox.Builder.Placement;
using Soapbox.Builder.SaveSystem;
using Soapbox.Builder.Selection;
using Soapbox.Builder.Vehicle;

namespace Soapbox.Builder.Core
{
    /// <summary>
    /// Thin coordinator that ties the builder subsystems together and exposes the
    /// high-level operations the UI and input call: place, delete, duplicate, undo, redo,
    /// paint, save, load and test. Delegates all real work to the subsystems; holds the
    /// undo/redo history.
    /// </summary>
    public sealed class BuilderController : MonoBehaviour
    {
        [Header("Subsystems")]
        [SerializeField] private VehicleRoot _vehicle;
        [SerializeField] private PartFactory _factory;
        [SerializeField] private PlacementController _placement;
        [SerializeField] private SelectionController _selection;
        [SerializeField] private PaintController _paint;
        [SerializeField] private VehicleAssembler _assembler;
        [SerializeField] private VehicleStatsTracker _stats;
        [SerializeField] private PartCatalog _catalog;
        [SerializeField] private Soapbox.Builder.Painting.TexturePainter _texturePainter;

        [Tooltip("Behaviours disabled while test-driving (placement, selection, builder camera, paint, etc.).")]
        [SerializeField] private MonoBehaviour[] _buildModeBehaviours;

        [Header("Input (editing)")]
        [SerializeField] private InputActionReference _deleteAction;
        [SerializeField] private InputActionReference _duplicateAction;
        [SerializeField] private InputActionReference _undoAction;
        [SerializeField] private InputActionReference _redoAction;

        [SerializeField] private float _duplicateOffset = 0.5f;

        [Header("Startup / environment")]
        [Tooltip("Chassis spawned automatically when the builder starts, so the player begins with a base to build on.")]
        [SerializeField] private PartData _startingChassis;
        [Tooltip("Renderers hidden while building and revealed when Test starts (e.g. the build platform / ground).")]
        [SerializeField] private Renderer[] _hiddenUntilTest;
        [Tooltip("Chassis-selection menu shown at launch (and via the Change Chassis button). If set, no chassis is auto-spawned until one is chosen.")]
        [SerializeField] private GameObject _chassisMenu;

        private readonly CommandHistory _history = new();
        private VehicleSaveData _preTestSnapshot;

        /// <summary>Undo/redo history (for binding UI button interactability).</summary>
        public CommandHistory History => _history;

        /// <summary>True once the vehicle has been assembled for a test drive.</summary>
        public bool IsTesting { get; private set; }

        private void OnEnable()
        {
            if (_placement != null) _placement.PartPlaced += OnPartPlaced;
            _history.Changed += OnHistoryChanged;

            Subscribe(_deleteAction, OnDeleteInput);
            Subscribe(_duplicateAction, OnDuplicateInput);
            Subscribe(_undoAction, OnUndoInput);
            Subscribe(_redoAction, OnRedoInput);
        }

        private void OnDisable()
        {
            if (_placement != null) _placement.PartPlaced -= OnPartPlaced;
            _history.Changed -= OnHistoryChanged;

            Unsubscribe(_deleteAction, OnDeleteInput);
            Unsubscribe(_duplicateAction, OnDuplicateInput);
            Unsubscribe(_undoAction, OnUndoInput);
            Unsubscribe(_redoAction, OnRedoInput);
        }

        private void Start()
        {
            SetEnvironmentVisible(false);   // hide the ground/platform while building

            // If a chassis-selection menu is wired, open it and wait for a choice; otherwise
            // fall back to auto-spawning the default starting chassis.
            if (_chassisMenu != null)
            {
                _chassisMenu.SetActive(true);
                return;
            }

            if (_startingChassis != null && _factory != null)
                _factory.Create(_startingChassis, Vector3.zero, Quaternion.identity);
        }

        /// <summary>Clears the current build, spawns the chosen chassis and closes the chassis menu.</summary>
        public void ChooseChassis(PartData chassis)
        {
            if (IsTesting || chassis == null || _factory == null) return;

            ClearVehicle();
            _history.Clear();
            _factory.Create(chassis, Vector3.zero, Quaternion.identity);
            if (_chassisMenu != null) _chassisMenu.SetActive(false);
            BuildParticles.Burst(Vector3.up * 0.5f, new Color32(255, 196, 0, 255), 32);
        }

        /// <summary>Clears the build and reopens the chassis-selection menu.</summary>
        public void OpenChassisMenu()
        {
            if (IsTesting || _chassisMenu == null) return;

            _placement?.CancelPlacement();
            _selection?.Deselect();
            ClearVehicle();
            _history.Clear();
            _chassisMenu.SetActive(true);
        }

        /// <summary>Shows or hides the "test only" environment renderers (e.g. the ground).</summary>
        private void SetEnvironmentVisible(bool visible)
        {
            if (_hiddenUntilTest == null) return;
            for (int i = 0; i < _hiddenUntilTest.Length; i++)
                if (_hiddenUntilTest[i] != null) _hiddenUntilTest[i].enabled = visible;
        }

        // ---------------------------------------------------------------------
        // High-level operations (also callable from UI buttons)
        // ---------------------------------------------------------------------

        /// <summary>Starts placing a new part of the given type.</summary>
        public void BeginPlace(PartData data)
        {
            if (IsTesting) return;
            // Clear any current selection (and its highlight) before entering placement, so a
            // previously selected part doesn't stay highlighted while building.
            _selection?.Deselect();
            _placement.BeginPlacement(data);
        }

        /// <summary>Deletes the selected part (undoable).</summary>
        public void DeleteSelected()
        {
            PartInstance selected = _selection != null ? _selection.Selected : null;
            if (selected == null || IsTesting) return;

            Vector3 poofAt = selected.transform.position; // grab before the part is destroyed
            _selection.Deselect();
            _history.Execute(new DeletePartCommand(_factory, _vehicle, selected));
            BuildParticles.Burst(poofAt, new Color32(232, 68, 58, 255), 18, 2.5f);
            CameraShaker.Shake(0.28f);
        }

        /// <summary>Duplicates the selected part (undoable).</summary>
        public void DuplicateSelected()
        {
            PartInstance selected = _selection != null ? _selection.Selected : null;
            if (selected == null || IsTesting) return;

            _history.Execute(new DuplicatePartCommand(_factory, _vehicle, selected, Vector3.up * _duplicateOffset));
            BuildParticles.Burst(selected.transform.position + Vector3.up * _duplicateOffset, new Color32(41, 171, 226, 255), 18, 2.5f);
        }

        /// <summary>Rotates the selected part by an angle about the world up axis (undoable).</summary>
        public void RotateSelected(float degrees)
        {
            PartInstance selected = _selection != null ? _selection.Selected : null;
            if (selected == null || IsTesting) return;

            Quaternion newRot = Quaternion.AngleAxis(degrees, Vector3.up) * selected.transform.rotation;
            _history.Execute(new TransformPartCommand(_vehicle, selected, selected.transform.position, newRot));
        }

        /// <summary>Moves the selected part by a world-space delta (undoable).</summary>
        public void MoveSelected(Vector3 delta)
        {
            PartInstance selected = _selection != null ? _selection.Selected : null;
            if (selected == null || IsTesting) return;

            Vector3 newPos = selected.transform.position + delta;
            _history.Execute(new TransformPartCommand(_vehicle, selected, newPos, selected.transform.rotation));
        }

        /// <summary>Enters/exits brush paint mode: suspends placement and selection so drags paint instead of placing/selecting.</summary>
        public void SetPaintMode(bool on)
        {
            if (on)
            {
                _placement?.CancelPlacement();
                _selection?.Deselect();
            }
            if (_placement != null) _placement.enabled = !on;
            if (_selection != null) _selection.enabled = !on;
            if (_texturePainter != null) _texturePainter.Active = on;
        }

        /// <summary>Undoes the last action.</summary>
        public void Undo() => _history.Undo();

        /// <summary>Redoes the last undone action.</summary>
        public void Redo() => _history.Redo();

        /// <summary>Paints the selected part with the given colour.</summary>
        public void PaintSelected(Color color)
        {
            if (_paint != null) _paint.PaintSelected(color);
        }

        /// <summary>Saves the current build under the given name.</summary>
        public void Save(string vehicleName)
        {
            _vehicle.VehicleName = vehicleName;
            VehicleSaveData data = VehicleSerializer.Capture(_vehicle);
            VehicleSaveSystem.Save(data, vehicleName);
        }

        /// <summary>Clears the build and loads the saved vehicle with the given name.</summary>
        public void Load(string vehicleName)
        {
            VehicleSaveData data = VehicleSaveSystem.Load(vehicleName);
            if (data == null) return;

            ClearVehicle();
            VehicleSerializer.Restore(data, _vehicle, _factory, _catalog);
            _history.Clear();
        }

        /// <summary>Validates and assembles the vehicle so it can be driven by the controller.</summary>
        public bool TestVehicle(out string error)
        {
            error = null;
            if (IsTesting) return true;

            _placement.CancelPlacement();
            _selection?.Deselect();

            // Snapshot the build first, so Back can restore it exactly as it was.
            _preTestSnapshot = VehicleSerializer.Capture(_vehicle);

            if (!_assembler.AssembleForDriving(_vehicle, out error)) return false;

            SetBuildModeEnabled(false);
            SetEnvironmentVisible(true);   // reveal the ground now that we're driving
            IsTesting = true;
            BuildParticles.Confetti(_vehicle.transform.position + Vector3.up * 1.5f); // it's race time!
            CameraShaker.Shake(0.55f);
            return true;
        }

        /// <summary>
        /// Stops the test drive and returns to build mode: strips the driving components
        /// added by the assembler, brings the root back to the pad and restores the
        /// pre-test build from the snapshot taken in <see cref="TestVehicle"/>.
        /// </summary>
        public void StopTest()
        {
            if (!IsTesting) return;

            // Destroy the controller before the Rigidbody it [RequireComponent]s on.
            VehicleController controller = _vehicle.GetComponent<VehicleController>();
            if (controller != null) DestroyImmediate(controller);
            Rigidbody rb = _vehicle.GetComponent<Rigidbody>();
            if (rb != null) DestroyImmediate(rb);

            _vehicle.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            ClearVehicle();
            if (_preTestSnapshot != null)
                VehicleSerializer.Restore(_preTestSnapshot, _vehicle, _factory, _catalog);
            _history.Clear();

            SetBuildModeEnabled(true);
            SetEnvironmentVisible(false);
            IsTesting = false;
            BuildParticles.Burst(Vector3.up * 0.5f, Color.white, 20, 2.5f); // soft landing puff
        }

        // ---------------------------------------------------------------------
        // Internals
        // ---------------------------------------------------------------------

        private void OnPartPlaced(PlacementCommit commit)
        {
            _history.Record(new PlacePartCommand(_factory, _vehicle, commit));
            // Auto-select the part we just placed so it can be painted/moved without re-clicking it.
            _selection?.Select(commit.Part);
        }

        private void OnHistoryChanged()
        {
            if (_stats != null) _stats.Recompute();
        }

        private void ClearVehicle()
        {
            var snapshot = new List<PartInstance>(_vehicle.Parts);
            for (int i = 0; i < snapshot.Count; i++)
                _factory.Remove(snapshot[i]);
        }

        private void SetBuildModeEnabled(bool enabled)
        {
            if (_buildModeBehaviours == null) return;
            for (int i = 0; i < _buildModeBehaviours.Length; i++)
                if (_buildModeBehaviours[i] != null) _buildModeBehaviours[i].enabled = enabled;
        }

        private void OnDeleteInput(InputAction.CallbackContext _) => DeleteSelected();
        private void OnDuplicateInput(InputAction.CallbackContext _) => DuplicateSelected();
        private void OnUndoInput(InputAction.CallbackContext _) => Undo();
        private void OnRedoInput(InputAction.CallbackContext _) => Redo();

        private static void Subscribe(InputActionReference r, System.Action<InputAction.CallbackContext> cb)
        {
            if (r?.action == null) return;
            r.action.performed += cb;
            r.action.Enable();
        }

        private static void Unsubscribe(InputActionReference r, System.Action<InputAction.CallbackContext> cb)
        {
            if (r?.action != null) r.action.performed -= cb;
        }
    }
}
