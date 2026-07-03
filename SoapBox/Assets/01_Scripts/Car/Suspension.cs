using UnityEngine;

/// <summary>
/// Self-contained suspension spring.
///
/// Setup
/// ─────
/// • Place this component on its own GameObject (the "suspension anchor") that
///   sits at the top of the wheel travel range, as a child of the vehicle body.
/// • Assign <see cref="_wheelTransform"/> to the Transform of the separate
///   GameObject that carries the <see cref="Wheel"/> component.
///   Suspension will slide that transform up and down along the spring axis;
///   neither script holds a reference to the other component.
///
/// NOTE MULTIJOUEUR : aucune dépendance à Mirror. Activé/désactivé depuis
/// VehicleController.OnStartClient. Contrairement à Wheel, ce script ne fait
/// que du raycast géométrique + repositionnement d'un Transform enfant — il
/// pourrait être laissé actif même sur les clients distants pour un meilleur
/// rendu visuel (voir note de fin de fichier dans VehicleController), au prix
/// d'un coût CPU (un raycast par roue par client par frame physique).
///
/// Who this script knows about : nobody (only a plain Transform).
/// </summary>
public class Suspension : MonoBehaviour
{
    // -------------------------------------------------------------------------
    // Inspector
    // -------------------------------------------------------------------------

    [Header("Target")]
    [Tooltip("The transform that will be repositioned by the spring " +
             "(e.g. the GameObject that carries the Wheel component).")]
    [SerializeField] private Transform _wheelTransform;

    [Header("Spring")]
    [SerializeField, Min(0f)] private float _restDistance = 0.5f;
    [Tooltip("Desired spring stiffness, tuned for a 1kg body. The force actually applied each " +
             "frame is scaled by the Rigidbody's mass, so the spring's response (bounce height/" +
             "frequency) feels the same regardless of vehicle weight.")]
    [SerializeField, Min(0f)] private float _desiredSpringStrength = 30f;
    [Tooltip("Desired spring damping, tuned for a 1kg body. Scaled by the Rigidbody's mass the " +
             "same way as _desiredSpringStrength.")]
    [SerializeField, Min(0f)] private float _desiredSpringDamp = 3f;

    [Header("Layer Mask")]
    [SerializeField] private LayerMask _groundMask = ~0;

    // -------------------------------------------------------------------------
    // Private
    // -------------------------------------------------------------------------

    private Rigidbody _rb;

    /// <summary>
    /// The owning Rigidbody, resolved lazily so the modular builder can add the
    /// Rigidbody to the vehicle root and enable this suspension afterwards.
    /// </summary>
    private Rigidbody Rb => _rb != null ? _rb : (_rb = GetComponentInParent<Rigidbody>());
    private float MassRatio => Rb.mass / 1000f;

    // -------------------------------------------------------------------------
    // Unity lifecycle
    // -------------------------------------------------------------------------

    private void Awake()
    {
        if (_wheelTransform == null)
            Debug.LogWarning($"[Suspension] '_wheelTransform' is not assigned on '{name}'. " +
                             "The spring will still apply force but nothing will be repositioned.", this);
    }

    private void FixedUpdate()
    {
        bool grounded = Physics.Raycast(
            transform.position,
            -transform.up,
            out RaycastHit hit,
            _restDistance,
            _groundMask
        );

        if (grounded)
            ApplySpring(hit);

        PositionWheelTransform(grounded, grounded ? hit.point : Vector3.zero);
    }

    // -------------------------------------------------------------------------
    // Private helpers
    // -------------------------------------------------------------------------

    /// <summary>Computes and applies the damped spring force to the rigidbody.</summary>
    private void ApplySpring(RaycastHit hit)
    {
        Vector3 springDir = hit.normal;
        Vector3 pointVelocity = Rb.GetPointVelocity(hit.point);

        float offset = _restDistance - hit.distance;
        float velocity = Vector3.Dot(springDir, pointVelocity);

        // _desiredSpringStrength/_desiredSpringDamp are tuned for a 1kg body; scaling the
        // resulting force by Rb.mass keeps the spring's acceleration response (offset ÷ mass)
        // — and therefore its bounce height/frequency — consistent regardless of how heavy
        // the vehicle actually is.
        float desiredForce = (offset * _desiredSpringStrength * 100f) - (velocity * _desiredSpringDamp * 100f);
        float force = desiredForce * MassRatio;

        Rb.AddForceAtPosition(springDir * force, transform.position);
    }

    /// <summary>
    /// Slides <see cref="_wheelTransform"/> to the contact point when grounded,
    /// or to the fully-extended rest position when airborne.
    /// </summary>
    private void PositionWheelTransform(bool grounded, Vector3 contactPoint)
    {
        if (_wheelTransform == null) return;

        _wheelTransform.position = grounded
            ? contactPoint
            : transform.position + (-transform.up * _restDistance);
    }

    // -------------------------------------------------------------------------
    // Gizmos
    // -------------------------------------------------------------------------

    private void OnDrawGizmosSelected()
    {
        bool hit = Physics.Raycast(transform.position, -transform.up, out RaycastHit info, _restDistance);
        Gizmos.color = hit ? Color.green : Color.red;
        Gizmos.DrawLine(transform.position, transform.position - transform.up * _restDistance);

        if (_wheelTransform != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(_wheelTransform.position, 0.05f);
        }
    }
}