using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Soapbox.Builder.Painting
{
    /// <summary>
    /// Brush-based texture painting. While <see cref="Active"/>, holding the paint button and
    /// dragging over a part stamps the current colour into that part's paint texture (via
    /// <see cref="PaintSurface"/>). Raycasts a dedicated paint layer whose proxy MeshColliders
    /// make <c>RaycastHit.textureCoord</c> valid; those colliders are disabled for the test drive.
    /// A build-mode behaviour: disabled while test-driving.
    /// </summary>
    public sealed class TexturePainter : MonoBehaviour
    {
        [SerializeField] private Camera _camera;
        [SerializeField] private InputActionReference _paintButton; // held (left mouse)
        [SerializeField] private InputActionReference _point;
        [SerializeField] private LayerMask _paintMask;              // the "Paint" layer
        [SerializeField] private Color _color = Color.red;
        [SerializeField, Min(1)] private int _brushRadius = 8;

        private bool _active;

        /// <summary>Whether the brush is currently painting on drag.</summary>
        public bool Active { get => _active; set => _active = value; }

        /// <summary>Current brush colour.</summary>
        public Color Color { get => _color; set => _color = value; }

        /// <summary>Current brush radius in texture pixels.</summary>
        public int BrushRadius { get => _brushRadius; set => _brushRadius = Mathf.Max(1, value); }

        // UI-friendly setters.
        public void SetColor(Color c) => _color = c;
        public void SetBrushRadius(float r) => _brushRadius = Mathf.Max(1, Mathf.RoundToInt(r));
        public void SetActive(bool active) => _active = active;
        public void ToggleActive() => _active = !_active;

        private void Awake()
        {
            if (_camera == null) _camera = Camera.main;
        }

        private void OnEnable()
        {
            if (_paintButton?.action != null) _paintButton.action.Enable();
            if (_point?.action != null) _point.action.Enable();
        }

        private void OnDisable() => _active = false;

        private void Update()
        {
            if (!_active || _camera == null) return;
            if (_paintButton?.action == null || !_paintButton.action.IsPressed()) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

            Vector2 screen = _point?.action != null ? _point.action.ReadValue<Vector2>() : Vector2.zero;
            Ray ray = _camera.ScreenPointToRay(screen);
            if (!Physics.Raycast(ray, out RaycastHit hit, 1000f, _paintMask, QueryTriggerInteraction.Ignore))
                return;

            // The paint collider is a proxy child of the mesh object that owns the Renderer.
            Transform meshT = hit.collider.transform.parent != null ? hit.collider.transform.parent : hit.collider.transform;
            if (meshT.GetComponent<Renderer>() == null) return;

            PaintSurface surface = meshT.GetComponent<PaintSurface>();
            if (surface == null) surface = meshT.gameObject.AddComponent<PaintSurface>();
            surface.Stamp(hit.textureCoord, _color, _brushRadius);
        }
    }
}
