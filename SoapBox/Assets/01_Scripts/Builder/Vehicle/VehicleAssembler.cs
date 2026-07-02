using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using Soapbox.Builder.Parts;

namespace Soapbox.Builder.Vehicle
{
    /// <summary>
    /// Turns a finished build into a vehicle drivable by the existing
    /// <c>VehicleController</c>: validates it, ensures a configured Rigidbody on the
    /// root with the computed centre of mass, enables the driving behaviours on every
    /// part, gathers the steering/brake wheels from each <see cref="WheelRoleProvider"/>,
    /// and initialises the controller. The builder adapts to the controller — the
    /// controller's architecture is not changed (only a backward-compatible
    /// <c>Initialize</c> was added).
    /// </summary>
    public sealed class VehicleAssembler : MonoBehaviour
    {
        [Header("Rigidbody configuration")]
        [SerializeField, Min(0f)] private float _linearDamping = 0.05f;
        [SerializeField, Min(0f)] private float _angularDamping = 0.5f;
        [SerializeField] private RigidbodyInterpolation _interpolation = RigidbodyInterpolation.Interpolate;
        [SerializeField] private CollisionDetectionMode _collisionMode = CollisionDetectionMode.ContinuousDynamic;

        [Header("Validation requirements")]
        [SerializeField, Min(0)] private int _minWheels = 4;
        [SerializeField] private bool _requireChassis = true;
        [Tooltip("Off by default: the seat is part of the chassis, players don't place one.")]
        [SerializeField] private bool _requireSeat = false;

        [Header("Steering")]
        [Tooltip("Restrict steering to the front wheels only (decided by local Z). A wheel must still have IsSteering on its WheelRoleProvider to be eligible. Turn off to honour every provider flag.")]
        [SerializeField] private bool _frontWheelsSteerOnly = true;

        [Header("Driving feel (tuned to match the reference Test Vehicle)")]
        [Tooltip("Steering lock (deg) pushed onto the assembled VehicleController.")]
        [SerializeField, Min(0f)] private float _maxSteerAngle = 10f;
        [Tooltip("Steering responsiveness pushed onto the assembled VehicleController.")]
        [SerializeField, Min(0f)] private float _steerSpeed = 3f;
        [Tooltip("Lowers the computed centre of mass by this many metres so builds stay planted and don't tip.")]
        [SerializeField, Min(0f)] private float _centerOfMassDrop = 1.2f;

        /// <summary>
        /// Assembles the vehicle for driving. Returns false (with a reason) if the build
        /// fails validation.
        /// </summary>
        public bool AssembleForDriving(VehicleRoot vehicle, out string error)
        {
            error = null;

            ValidationResult validation = VehicleValidator.Validate(vehicle, _minWheels, _requireChassis, _requireSeat);
            if (!validation.IsValid)
            {
                error = string.Join("\n", validation.Errors);
                return false;
            }

            // Paint proxy colliders are non-convex MeshColliders; they must go before the
            // Rigidbody is added or Unity errors on non-convex mesh + non-kinematic body.
            DisablePaintColliders(vehicle);
            ConfigureRigidbody(vehicle);
            InitialiseController(vehicle);
            return true;
        }

        /// <summary>Disables every collider on the "Paint" layer (the build-only paint proxies).</summary>
        private static void DisablePaintColliders(VehicleRoot vehicle)
        {
            int paintLayer = LayerMask.NameToLayer("Paint");
            if (paintLayer < 0) return;

            Collider[] colliders = vehicle.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
                if (colliders[i].gameObject.layer == paintLayer) colliders[i].enabled = false;
        }

        private void ConfigureRigidbody(VehicleRoot vehicle)
        {
            Rigidbody rb = vehicle.GetComponent<Rigidbody>();
            if (rb == null) rb = vehicle.gameObject.AddComponent<Rigidbody>();

            VehicleStats stats = VehicleStatsCalculator.Compute(vehicle);

            rb.mass = Mathf.Max(stats.TotalWeight, 0.0001f);
            rb.linearDamping = _linearDamping;
            rb.angularDamping = _angularDamping;
            rb.interpolation = _interpolation;
            rb.collisionDetectionMode = _collisionMode;
            // Drop the centre of mass well below the parts so the vehicle is planted and
            // doesn't roll over, mirroring the reference Test Vehicle's low CoM.
            rb.centerOfMass = stats.CenterOfMass + Vector3.down * _centerOfMassDrop;
        }

        private void InitialiseController(VehicleRoot vehicle)
        {
            var brake = new List<Wheel>();
            var steerCandidates = new List<Wheel>();
            var steerLocalZ = new List<float>();

            IReadOnlyList<PartInstance> parts = vehicle.Parts;
            for (int i = 0; i < parts.Count; i++)
            {
                if (parts[i] == null) continue;

                // Enable driving physics now that the Rigidbody exists (lazily resolved by Wheel/Suspension).
                PartGameplayToggle.SetGameplayEnabled(parts[i].gameObject, true);

                WheelRoleProvider[] providers = parts[i].GetComponentsInChildren<WheelRoleProvider>(true);
                for (int p = 0; p < providers.Length; p++)
                {
                    Wheel wheel = providers[p].Wheel;
                    if (wheel == null) continue;

                    if (providers[p].IsBrake) brake.Add(wheel);
                    if (providers[p].IsSteering)
                    {
                        steerCandidates.Add(wheel);
                        steerLocalZ.Add(vehicle.transform.InverseTransformPoint(wheel.transform.position).z);
                    }
                }
            }

            List<Wheel> steering = SelectSteeringWheels(steerCandidates, steerLocalZ);

            VehicleController controller = vehicle.GetComponent<VehicleController>();
            if (controller == null) controller = vehicle.gameObject.AddComponent<VehicleController>();

            ApplySteeringFeel(controller);
            controller.Initialize(steering.ToArray(), brake.ToArray());
        }

        /// <summary>
        /// Pushes the assembler's steering-feel values onto the controller's private,
        /// inspector-only fields via reflection, so a runtime-assembled vehicle drives like
        /// the tuned reference vehicle without changing the production controller's API.
        /// </summary>
        private void ApplySteeringFeel(VehicleController controller)
        {
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
            System.Type t = controller.GetType();
            FieldInfo angle = t.GetField("_maxSteerAngle", flags);
            FieldInfo speed = t.GetField("_steerSpeed", flags);
            if (angle != null) angle.SetValue(controller, _maxSteerAngle);
            if (speed != null) speed.SetValue(controller, _steerSpeed);
        }

        /// <summary>
        /// Restricts steering to the front half of the vehicle (by local Z) so a build using
        /// all-steering wheel prefabs still steers like a car. Honours every eligible wheel
        /// when <see cref="_frontWheelsSteerOnly"/> is off or the wheels share a single axle.
        /// </summary>
        private List<Wheel> SelectSteeringWheels(List<Wheel> candidates, List<float> localZ)
        {
            if (!_frontWheelsSteerOnly || candidates.Count <= 1) return candidates;

            float min = localZ[0], max = localZ[0];
            for (int i = 1; i < localZ.Count; i++)
            {
                if (localZ[i] < min) min = localZ[i];
                if (localZ[i] > max) max = localZ[i];
            }

            // Single axle (no front/rear spread): keep them all steering.
            if (max - min < 0.1f) return candidates;

            float mid = (min + max) * 0.5f;
            var front = new List<Wheel>();
            for (int i = 0; i < candidates.Count; i++)
                if (localZ[i] > mid) front.Add(candidates[i]);

            return front.Count > 0 ? front : candidates;
        }
    }
}
