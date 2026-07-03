using System;
using Mirror;
using Soapbox.Race;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class VehicleController : NetworkBehaviour
{
    // -------------------------------------------------------------------------
    // Inspector
    // -------------------------------------------------------------------------

    [Header("Wheel Groups")]
    [Tooltip("Wheels that will receive steering rotation.")]
    [SerializeField] private Wheel[] _steeringWheels;

    [Tooltip("Wheels that will receive braking commands.")]
    [SerializeField] private Wheel[] _brakeWheels;

    [Tooltip("Wheels that will receive acceleration force.")]
    [SerializeField] private Wheel[] _accelerationWheels;

    [Header("Suspension")]
    [SerializeField] private Suspension[] _suspensions;

    [Header("Steering")]
    [SerializeField] private float _maxSteerAngle = 30f;
    [SerializeField] private float _steerSpeed = 5f;

    [Header("Air Control")]
    [SerializeField, Min(0f)] private float _airPitchTorque = 1500f;
    [SerializeField, Min(0f)] private float _airYawTorque = 1500f;
    [SerializeField, Range(0f, 1f)] private float _airControlDeadZone = 0.05f;

    [Header("Speed Limit")]
    [Tooltip("Hard maximum speed (m/s). The Rigidbody's linear velocity is clamped to this every physics step.")]
    [SerializeField, Min(0f)] private float _maxSpeed = 30f;

    // -------------------------------------------------------------------------
    // Private — input state
    // -------------------------------------------------------------------------

    private float _steerInput;
    private bool _brakeInput;
    private bool _accelerateInput;
    private float _pitchInput;
    private float _yawInput;

    // -------------------------------------------------------------------------
    // Private — steering & physics
    // -------------------------------------------------------------------------

    private float _currentSteerAngle;
    private Quaternion[] _steeringNeutralRotations;
    private Rigidbody _rb;
    private InputActions _actions;

    // -------------------------------------------------------------------------
    // Unity lifecycle
    // -------------------------------------------------------------------------

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();

        if (_rb == null)
            Debug.LogError("[VehicleController] No Rigidbody found on this GameObject.", this);

        // Null-guard the arrays so the controller can also be added at runtime by
        // the modular builder before its wheels are assigned via Initialize().
        _steeringWheels ??= Array.Empty<Wheel>();
        _brakeWheels ??= Array.Empty<Wheel>();
        _accelerationWheels ??= Array.Empty<Wheel>();
        _suspensions ??= Array.Empty<Suspension>();

        SnapshotNeutralRotations();

        _actions = new InputActions();
    }

    /// <summary>
    /// Assigns the steering, brake, and (optionally) acceleration wheel sets at runtime and
    /// re-snapshots steering neutral rotations. Used by the modular vehicle builder so a
    /// dynamically assembled vehicle can be driven by this controller without manual
    /// inspector wiring. Existing scene-authored vehicles continue to work unchanged via
    /// the serialized arrays.
    /// </summary>
    public void Initialize(Wheel[] steeringWheels, Wheel[] brakeWheels, Wheel[] accelerationWheels = null)
    {
        _steeringWheels = steeringWheels ?? Array.Empty<Wheel>();
        _brakeWheels = brakeWheels ?? Array.Empty<Wheel>();
        _accelerationWheels = accelerationWheels ?? Array.Empty<Wheel>();
        SnapshotNeutralRotations();
    }

    /// <summary>Records each steering wheel's current local rotation as its neutral pose.</summary>
    private void SnapshotNeutralRotations()
    {
        _steeringNeutralRotations = new Quaternion[_steeringWheels.Length];
        for (int i = 0; i < _steeringWheels.Length; i++)
        {
            if (_steeringWheels[i] != null)
                _steeringNeutralRotations[i] = _steeringWheels[i].transform.localRotation;
        }
    }

    private void Start()
    {
        // In offline play (e.g. the Builder's "Test" mode, no network) Mirror never
        // raises OnStartAuthority, so enable local input here. Networked play keeps
        // routing input activation through OnStartAuthority for the owning client only.
        if (IsOffline())
            EnableLocalInput();
    }

    public override void OnStartClient()
    {
        if (IsOffline()) return;

        SetWheelsEnabled(isOwned);
        SetSuspensionsEnabled(isOwned);
    }

    public override void OnStartAuthority()
    {
        EnableLocalInput();
    }

    public override void OnStopAuthority()
    {
        if (IsOffline()) return;
        DisableLocalInput();
    }

    private void OnDestroy()
    {
        DisableLocalInput();
    }

    private void EnableLocalInput()
    {
        if (_actions == null) return;

        _actions.Enable();

        _actions.Vehicle.Steer.performed += OnSteer;
        _actions.Vehicle.Steer.canceled += OnSteer;

        _actions.Vehicle.Brake.performed += OnBrake;
        _actions.Vehicle.Brake.canceled += OnBrake;

        _actions.Vehicle.Pitch.performed += OnPitch;
        _actions.Vehicle.Pitch.canceled += OnPitch;

        _actions.Vehicle.Yaw.performed += OnYaw;
        _actions.Vehicle.Yaw.canceled += OnYaw;

        // NOTE: reuses the existing "DebugAcceleration" input action, which is now the
        // real gameplay acceleration input rather than an editor-only debug control.
        // Consider renaming this action to "Accelerate" in the InputActions asset.
        _actions.Vehicle.DebugAcceleration.performed += OnAccelerate;
        _actions.Vehicle.DebugAcceleration.canceled += OnAccelerate;
    }

    private void DisableLocalInput()
    {
        if (_actions == null) return;

        _actions.Vehicle.Steer.performed -= OnSteer;
        _actions.Vehicle.Steer.canceled -= OnSteer;

        _actions.Vehicle.Brake.performed -= OnBrake;
        _actions.Vehicle.Brake.canceled -= OnBrake;

        _actions.Vehicle.Pitch.performed -= OnPitch;
        _actions.Vehicle.Pitch.canceled -= OnPitch;

        _actions.Vehicle.Yaw.performed -= OnYaw;
        _actions.Vehicle.Yaw.canceled -= OnYaw;

        _actions.Vehicle.DebugAcceleration.performed -= OnAccelerate;
        _actions.Vehicle.DebugAcceleration.canceled -= OnAccelerate;

        _actions.Disable();
    }

    private void FixedUpdate()
    {
        // IsOffline() est évalué en premier : en mode hors-ligne (voiture du Builder
        // sans NetworkIdentity), le court-circuit évite de lire isOwned qui lèverait
        // une NullReferenceException faute de netIdentity.
        if (!IsOffline() && !isOwned) return;

        // =================================================================
        // FIX : Blocage de la voiture pendant le compte à rebours
        // Si le gestionnaire de course existe et qu'on n'est pas "En Course", on bloque
        // =================================================================
        if (RaceManager.Instance != null && RaceManager.Instance.State != RaceManager.RaceState.Racing)
            return;

        ClampSpeed();
        HandleSteering();
        HandleBraking();
        HandleAcceleration();
        HandleAirControl();
    }

    // -------------------------------------------------------------------------
    // Input callbacks
    // -------------------------------------------------------------------------

    private void OnSteer(InputAction.CallbackContext ctx) => _steerInput = ctx.ReadValue<float>();
    private void OnBrake(InputAction.CallbackContext ctx) => _brakeInput = ctx.ReadValueAsButton();
    private void OnAccelerate(InputAction.CallbackContext ctx) => _accelerateInput = ctx.ReadValueAsButton();
    private void OnPitch(InputAction.CallbackContext ctx) => _pitchInput = ctx.ReadValue<float>();
    private void OnYaw(InputAction.CallbackContext ctx) => _yawInput = ctx.ReadValue<float>();

    // -------------------------------------------------------------------------
    // Private physics helpers
    // -------------------------------------------------------------------------

    /// <summary>
    /// Clamps the Rigidbody's linear velocity so it never exceeds <see cref="_maxSpeed"/>.
    /// This is applied directly to the velocity vector, preserving direction.
    /// </summary>
    private void ClampSpeed()
    {
        if (_rb == null) return;

        if (_rb.linearVelocity.magnitude > _maxSpeed)
            _rb.linearVelocity = _rb.linearVelocity.normalized * _maxSpeed;
    }

    /// <summary>
    /// Smoothly rotates each steering wheel around its own local Y axis,
    /// offset from the rotation it had when the scene started.
    /// </summary>
    private void HandleSteering()
    {
        float targetAngle = _steerInput * _maxSteerAngle;
        _currentSteerAngle = Mathf.MoveTowards(
            _currentSteerAngle,
            targetAngle,
            _steerSpeed * _maxSteerAngle * Time.fixedDeltaTime
        );

        for (int i = 0; i < _steeringWheels.Length; i++)
        {
            if (_steeringWheels[i] == null) continue;

            _steeringWheels[i].transform.localRotation =
                _steeringNeutralRotations[i] * Quaternion.Euler(0f, _currentSteerAngle, 0f);
        }
    }

    /// <summary>Tells brake wheels to start or stop braking.</summary>
    private void HandleBraking()
    {
        foreach (Wheel wheel in _brakeWheels)
        {
            if (wheel == null) continue;

            if (_brakeInput) wheel.Brake();
            else wheel.StopBraking();
        }
    }

    /// <summary>Tells acceleration wheels to start or stop accelerating.</summary>
    private void HandleAcceleration()
    {
        foreach (Wheel wheel in _accelerationWheels)
        {
            if (wheel == null) continue;

            if (_accelerateInput) wheel.Accelerate();
            else wheel.StopAccelerating();
        }
    }

    private void HandleAirControl()
    {
        if (_rb == null) return;
        if (IsAnyWheelGrounded()) return;

        if (Mathf.Abs(_pitchInput) > _airControlDeadZone)
            _rb.AddTorque(transform.right * (_pitchInput * _airPitchTorque), ForceMode.Force);

        if (Mathf.Abs(_yawInput) > _airControlDeadZone)
            _rb.AddTorque(transform.up * (_yawInput * _airYawTorque), ForceMode.Force);
    }

    private bool IsAnyWheelGrounded()
    {
        for (int i = 0; i < _steeringWheels.Length; i++)
            if (_steeringWheels[i] != null && _steeringWheels[i].IsGrounded) return true;

        for (int i = 0; i < _brakeWheels.Length; i++)
            if (_brakeWheels[i] != null && _brakeWheels[i].IsGrounded) return true;

        for (int i = 0; i < _accelerationWheels.Length; i++)
            if (_accelerationWheels[i] != null && _accelerationWheels[i].IsGrounded) return true;

        return false;
    }

    // Debug acceleration has been removed now that real acceleration lives in Wheel,
    // driven through the _accelerationWheels array and the (renamed) Accelerate input.

    // -------------------------------------------------------------------------
    // Private network helpers
    // -------------------------------------------------------------------------

    private void SetWheelsEnabled(bool enabled)
    {
        foreach (Wheel wheel in _steeringWheels)
            if (wheel != null) wheel.enabled = enabled;

        foreach (Wheel wheel in _brakeWheels)
            if (wheel != null) wheel.enabled = enabled;

        foreach (Wheel wheel in _accelerationWheels)
            if (wheel != null) wheel.enabled = enabled;
    }

    private void SetSuspensionsEnabled(bool enabled)
    {
        foreach (Suspension suspension in _suspensions)
            if (suspension != null) suspension.enabled = enabled;
    }

    private bool IsOffline() => !NetworkServer.active && !NetworkClient.active;
}