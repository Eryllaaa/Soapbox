using UnityEngine;

/// <summary>
/// Handles wheel-level physics for the soapbox racer:
/// side friction (grip / cornering), braking, and acceleration.
///
/// Setup
/// ─────
/// • Place this on its own GameObject (the "wheel pivot") that is a child of
///   the vehicle body.
/// • The Suspension component lives on a *sibling* GameObject and will slide
///   this transform's position along the spring axis — Wheel never references
///   Suspension.
/// • The VehicleController (or any other system) drives this component through
///   <see cref="Brake"/>, <see cref="StopBraking"/>, <see cref="Accelerate"/>,
///   <see cref="StopAccelerating"/>, and reads <see cref="IsGrounded"/>
///   to decide whether airborne control applies.
/// • Ground detection uses a capsule lying flat (its long axis along the
///   wheel's local-right/axle direction) so the cast footprint approximates
///   a tire's contact patch instead of a single point.
///
/// NOTE MULTIJOUEUR : ce script n'a aucune dépendance à Mirror. Il est
/// activé/désactivé depuis VehicleController.OnStartClient selon que le
/// client local possède ou non ce véhicule. Tant qu'il est "enabled", il se
/// comporte exactement comme en solo.
///
/// Who this script knows about : nobody.
/// </summary>
public class Wheel : MonoBehaviour
{
    // -------------------------------------------------------------------------
    // Inspector
    // -------------------------------------------------------------------------

    [Header("Friction")]
    [SerializeField, Range(0f, 1f)] private float _grip = 0.8f;
    [SerializeField, Range(0f, 1f)] private float _gripWhenBraking = 0.4f;
    [SerializeField, Min(0f)] private float _frictionStrength = 1f;

    [Header("Braking")]
    [SerializeField, Min(0f)] private float _brakingPower = 800f;

    [Header("Acceleration")]
    [Tooltip("Forward force applied while this wheel is accelerating (see Accelerate/StopAccelerating).")]
    [SerializeField, Min(0f)] private float _accelerationPower = 800f;

    [Header("Grounding")]
    [Tooltip("Should match the Suspension rest distance on the sibling Suspension object.")]
    [SerializeField, Min(0f)] private float _groundCheckDistance = 0.5f;
    [SerializeField] private LayerMask _groundMask = ~0;
    [Tooltip("Radius of the flat capsule used for ground detection. Roughly the tire's radius.")]
    [SerializeField, Min(0.01f)] private float _wheelRadius = 0.35f;
    [Tooltip("Distance between the capsule's two end-spheres, along the axle (local right) axis. Roughly the tire's width.")]
    [SerializeField, Min(0f)] private float _wheelWidth = 0.2f;

    [Header("Visual Tire (optional)")]
    [Tooltip("If assigned, rotated to match forward rolling speed.")]
    [SerializeField] private Transform _tireVisual;

    // -------------------------------------------------------------------------
    // Public API — driven by an external controller
    // -------------------------------------------------------------------------

    /// <summary>Tell the wheel to apply braking force this physics step.</summary>
    public void Brake() => _isBraking = true;

    /// <summary>Release the brakes.</summary>
    public void StopBraking() => _isBraking = false;

    /// <summary>Tell the wheel to apply forward acceleration force this physics step.</summary>
    public void Accelerate() => _isAccelerating = true;

    /// <summary>Stop applying acceleration force.</summary>
    public void StopAccelerating() => _isAccelerating = false;

    /// <summary>
    /// True when this wheel's raycast hit the ground during the last
    /// <c>FixedUpdate</c>. Exposed read-only so an external controller
    /// (e.g. <see cref="VehicleController"/>) can aggregate a vehicle-wide
    /// "any wheel grounded" check without coupling to Wheel internals.
    /// </summary>
    public bool IsGrounded => _isGrounded;

    // -------------------------------------------------------------------------
    // Private
    // -------------------------------------------------------------------------

    private Rigidbody _rb;
    private bool _isBraking;
    private bool _isAccelerating;
    private float _activeGrip;
    private bool _isGrounded;
    private RaycastHit _groundHit;

    private Vector3 _groundedCastPadding => transform.up * (Mathf.Max(_wheelRadius, _wheelWidth) + 0.1f);

    /// <summary>
    /// The owning Rigidbody, resolved lazily. Lazy resolution lets the modular builder
    /// add the Rigidbody to the vehicle root and then enable this wheel afterwards
    /// (Awake may have run while no Rigidbody existed yet).
    /// </summary>
    private Rigidbody Rb => _rb != null ? _rb : (_rb = GetComponentInParent<Rigidbody>());

    // -------------------------------------------------------------------------
    // Unity lifecycle
    // -------------------------------------------------------------------------

    private void Awake()
    {
        _activeGrip = _grip;
    }

    private void FixedUpdate()
    {
        _isGrounded = CheckGrounded(out _groundHit);
        print($"{name} grounded = {_isGrounded}");
        if (_isGrounded)
        {
            _activeGrip = _isBraking ? _gripWhenBraking : _grip;

            ApplySideFriction();

            if (_isBraking)
                ApplyBraking();

            if (_isAccelerating)
                ApplyAcceleration();
        }

        RollTireVisual();
    }

    // -------------------------------------------------------------------------
    // Private physics helpers
    // -------------------------------------------------------------------------

    /// <summary>
    /// Casts a capsule lying flat — its two end-spheres offset along the
    /// wheel's local-right (axle) axis — straight down to detect ground,
    /// approximating a tire's contact patch rather than a single ray.
    /// </summary>
    private bool CheckGrounded(out RaycastHit hit)
    {
        Vector3 origin = transform.position + _groundedCastPadding;
        Vector3 axleOffset = transform.forward * (_wheelWidth * 0.5f);

        Vector3 point0 = origin + axleOffset;
        Vector3 point1 = origin - axleOffset;

        return Physics.CapsuleCast(
            point0,
            point1,
            _wheelRadius,
            -transform.up,
            out hit,
            _groundCheckDistance + _groundedCastPadding.magnitude + 0.2f,
            _groundMask
        );

    }

    /// <summary>Resists lateral sliding (cornering / steering grip).</summary>
    private void ApplySideFriction()
    {
        Vector3 steeringDir = transform.right;
        Vector3 tireWorldVel = Rb.GetPointVelocity(transform.position);

        float steeringVel = Vector3.Dot(steeringDir, tireWorldVel);
        float desiredVelChange = -steeringVel * _activeGrip;
        float desiredAccel = desiredVelChange / Time.fixedDeltaTime;

        Rb.AddForceAtPosition(steeringDir * desiredAccel * _frictionStrength, transform.position);
    }

    /// <summary>Applies a force opposing the current forward velocity.</summary>
    private void ApplyBraking()
    {
        float brakingFactor = Vector3.Dot(transform.forward, Rb.linearVelocity);

        if (Mathf.Abs(brakingFactor) < 0.01f) return;

        Vector3 brakeDir = -Mathf.Sign(brakingFactor) * transform.forward;
        Rb.AddForceAtPosition(brakeDir * _brakingPower, transform.position);
    }

    /// <summary>Applies a fixed forward force while accelerating.</summary>
    private void ApplyAcceleration()
    {
        Rb.AddForceAtPosition(transform.forward * _accelerationPower, transform.position);
    }

    /// <summary>Spins the optional tire mesh based on the vehicle's forward speed.</summary>
    private void RollTireVisual()
    {
        if (_tireVisual == null || Rb == null) return;

        float forwardSpeed = Vector3.Dot(Rb.linearVelocity, transform.forward);
        float rollDeg = forwardSpeed * (180f / Mathf.PI) * Time.fixedDeltaTime;

        _tireVisual.localRotation *= Quaternion.Euler(rollDeg, 0f, 0f);
    }

    // -------------------------------------------------------------------------
    // Editor gizmos
    // -------------------------------------------------------------------------

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Vector3 origin = transform.position + transform.up * 0.1f;
        Vector3 axleOffset = transform.right * (_wheelWidth * 0.5f);

        Gizmos.color = _isGrounded ? Color.green : Color.yellow;
        Gizmos.DrawWireSphere(origin + axleOffset, _wheelRadius);
        Gizmos.DrawWireSphere(origin - axleOffset, _wheelRadius);

        Vector3 castEnd = origin - transform.up * _groundCheckDistance;
        Gizmos.DrawWireSphere(castEnd + axleOffset, _wheelRadius);
        Gizmos.DrawWireSphere(castEnd - axleOffset, _wheelRadius);
    }
#endif
}