using System.Numerics;
using BarudakBogor.Localization;
using BarudakBogor.Numerics;
using BarudakBogor.World;

namespace BarudakBogor.Entities;

public enum VehicleKind
{
    Angkot,
    Motor,
    MobilKeluarga,
    Delman,
    Bajaj,
    TahuBulat,
    Bakso,
    GerobakCilok,
    GerobakBandrek,
    Becak,
    Bemo,
    Truk,
    Sedan,
}

/// <summary>Handling and presentation data of a vehicle type.</summary>
public sealed record VehicleSpec(
    VehicleKind Kind,
    string Model,
    L Name,
    float MaxSpeed,
    float Acceleration,
    float Braking,
    float MaxSteer,
    float Wheelbase,
    float Grip,
    float Radius,
    float Length,
    float WheelRadius,
    int Seats,
    bool Motorised,
    float OffRoad)
{
    private static readonly VehicleSpec[] All =
    [
        new(VehicleKind.Angkot, "angkot", new("Angkot", "Angkot Minibus"), 25f, 5.2f, 11f, 0.55f, 2.3f, 1f, 1.15f, 3.9f, 0.3f, 12, true, 0.55f),
        new(VehicleKind.Motor, "motor", new("Motor", "Motorbike"), 31f, 8.5f, 12f, 0.6f, 1.3f, 1.05f, 0.6f, 1.9f, 0.28f, 2, true, 0.75f),
        new(VehicleKind.MobilKeluarga, "mobil_keluarga", new("Mobil Keluarga", "Family Car"), 36f, 6.4f, 13f, 0.5f, 2.7f, 1.1f, 1.25f, 4.4f, 0.32f, 7, true, 0.5f),
        new(VehicleKind.Delman, "delman", new("Delman", "Horse Cart"), 7.5f, 2.2f, 5f, 0.5f, 2.6f, 1.3f, 1.2f, 4.2f, 0.55f, 4, false, 0.8f),
        new(VehicleKind.Bajaj, "bajaj", new("Bajaj", "Auto Rickshaw"), 16f, 4f, 8f, 0.7f, 1.9f, 0.85f, 0.9f, 2.6f, 0.22f, 3, true, 0.5f),
        new(VehicleKind.TahuBulat, "mobil_tahu_bulat", new("Mobil Tahu Bulat", "Tahu Bulat Truck"), 22f, 4.2f, 9f, 0.5f, 2.5f, 0.95f, 1.2f, 4f, 0.3f, 2, true, 0.5f),
        new(VehicleKind.Bakso, "mobil_bakso", new("Mobil Bakso", "Bakso Truck"), 21f, 4f, 9f, 0.5f, 2.5f, 0.95f, 1.2f, 4f, 0.3f, 2, true, 0.5f),
        new(VehicleKind.GerobakCilok, "gerobak_cilok", new("Gerobak Cilok", "Cilok Cart"), 3.2f, 2.4f, 6f, 0.8f, 1.1f, 1.6f, 0.75f, 1.6f, 0.25f, 1, false, 0.7f),
        new(VehicleKind.GerobakBandrek, "gerobak_bandrek", new("Gerobak Bandrek", "Bandrek Cart"), 3.2f, 2.4f, 6f, 0.8f, 1.1f, 1.6f, 0.75f, 1.6f, 0.25f, 1, false, 0.7f),
        new(VehicleKind.Becak, "becak", new("Becak", "Cycle Rickshaw"), 5.5f, 1.8f, 5f, 0.6f, 1.6f, 1.3f, 0.8f, 2.4f, 0.33f, 3, false, 0.6f),
        new(VehicleKind.Bemo, "bemo", new("Bemo", "Bemo Microbus"), 14f, 3.5f, 7f, 0.65f, 1.9f, 0.85f, 0.95f, 2.9f, 0.24f, 7, true, 0.5f),
        new(VehicleKind.Truk, "truk", new("Truk", "Truck"), 20f, 3f, 8f, 0.45f, 3.2f, 0.95f, 1.5f, 5.2f, 0.4f, 3, true, 0.55f),
        new(VehicleKind.Sedan, "sedan", new("Taksi", "Taxi"), 38f, 7f, 13f, 0.5f, 2.6f, 1.1f, 1.25f, 4.4f, 0.31f, 4, true, 0.45f),
    ];

    public static VehicleSpec Of(VehicleKind kind) => All[(int)kind];

    /// <summary>True for carts the player pushes on foot rather than sits in.</summary>
    public bool IsCart => Kind is VehicleKind.GerobakCilok or VehicleKind.GerobakBandrek;

    /// <summary>Half of the body width in metres (side-to-side OBB collision extent matching the 3D model).</summary>
    public float HalfWidth => Kind switch
    {
        VehicleKind.Truk => 1f,
        VehicleKind.MobilKeluarga or VehicleKind.Sedan => 0.9f,
        VehicleKind.Angkot or VehicleKind.TahuBulat or VehicleKind.Bakso => 0.84f,
        VehicleKind.Delman => 0.8f,
        VehicleKind.Bemo or VehicleKind.Bajaj => 0.7f,
        VehicleKind.Becak => 0.52f,
        VehicleKind.GerobakCilok or VehicleKind.GerobakBandrek => 0.48f,
        VehicleKind.Motor => 0.38f,
        _ => Radius * 0.75f,
    };

    /// <summary>Half of the full bumper-to-bumper body length in metres (front-to-back OBB extent matching the 3D model).</summary>
    public float HalfLength => Kind switch
    {
        VehicleKind.Truk => 2.66f,
        VehicleKind.Delman => 2.32f,
        VehicleKind.MobilKeluarga => 2.3f,
        VehicleKind.Sedan => 2.22f,
        VehicleKind.TahuBulat or VehicleKind.Bakso => 2.12f,
        VehicleKind.Angkot => 2.05f,
        VehicleKind.Bemo => 1.48f,
        VehicleKind.Bajaj => 1.36f,
        VehicleKind.Becak => 1.24f,
        VehicleKind.Motor => 0.98f,
        _ => Length * 0.52f,
    };
}

/// <summary>Driver input for one step, already mapped from keys or AI.</summary>
public readonly record struct DriveInput(float Throttle, float Brake, float Steer, bool Handbrake);

/// <summary>
/// Arcade vehicle model: a bicycle steering model with separate forward and sideways grip, so
/// wet roads and the handbrake make the tail step out. The car follows the terrain height and
/// is pushed out of buildings; there is no rigid body solver, which keeps it cheap and stable.
/// </summary>
public sealed class Vehicle(int id, VehicleKind kind)
{
    public int Id { get; } = id;

    public VehicleSpec Spec { get; } = VehicleSpec.Of(kind);

    public Vector3 Position { get; set; }

    /// <summary>Heading in radians: 0 faces +Z, positive turns toward +X.</summary>
    public float Yaw { get; set; }

    public float Pitch { get; private set; }

    public float Roll { get; private set; }

    /// <summary>Dynamic pitch from acceleration squat and braking nose-dive (radians).</summary>
    public float BodyPitch { get; private set; }

    /// <summary>Dynamic body roll from cornering lateral acceleration (radians).</summary>
    public float BodyRoll { get; private set; }

    /// <summary>Vertical spring-damper suspension heave in metres.</summary>
    public float SuspensionOffset { get; private set; }

    /// <summary>Combined terrain + dynamic pitch for rendering.</summary>
    public float TotalPitch => Pitch + BodyPitch;

    /// <summary>Combined terrain + dynamic roll for rendering.</summary>
    public float TotalRoll => Roll + BodyRoll;

    private float _suspensionVelocity;
    private float _lastGroundY;
    private float _lastForwardSpeed;
    private float _bumpPhase;

    /// <summary>Ground plane velocity in m/s.</summary>
    public Vector2 Velocity { get; set; }

    /// <summary>Signed speed along the heading in m/s.</summary>
    public float Speed { get; private set; }

    /// <summary>Current front wheel angle in radians, for the view.</summary>
    public float SteerAngle { get; private set; }

    /// <summary>Accumulated wheel rotation in radians, for the view.</summary>
    public float WheelSpin { get; private set; }

    /// <summary>0..1 how much the tyres are sliding sideways.</summary>
    public float Skid { get; private set; }

    /// <summary>Engine load 0..1, for audio.</summary>
    public float Revs { get; private set; }

    /// <summary>Speed in m/s at the last obstacle hit this step, 0 when nothing was hit.</summary>
    public float Impact { get; private set; }

    public bool IsOnRoad { get; private set; } = true;

    /// <summary>True while a driver (player or AI) is inside.</summary>
    public bool Occupied { get; set; }

    /// <summary>AI traffic is moved along its lane by <see cref="Population"/> instead of physics.</summary>
    public bool IsTraffic { get; init; }

    public bool Horn { get; set; }

    public bool LightsOn { get; set; }

    /// <summary>Passengers on board (angkot missions).</summary>
    public int Passengers { get; set; }

    public Vector2 Forward => MathUtil.Forward(Yaw);

    public Vector2 Ground => new(Position.X, Position.Z);

    /// <summary>Shortest horizontal distance from <paramref name="point"/> to this vehicle's oriented body footprint (0 when inside).</summary>
    public float DistanceToBody(Vector2 point)
    {
        Vector2 offset = point - Ground;
        Vector2 fwd = Forward;
        Vector2 left = MathUtil.Left(fwd);
        float dx = MathF.Max(0f, MathF.Abs(Vector2.Dot(offset, fwd)) - Spec.HalfLength);
        float dz = MathF.Max(0f, MathF.Abs(Vector2.Dot(offset, left)) - Spec.HalfWidth);
        return MathF.Sqrt((dx * dx) + (dz * dz));
    }

    /// <summary>Places the vehicle on the ground at a point, at rest.</summary>
    public void Place(WorldMap map, Vector2 position, float yaw)
    {
        float groundY = map.Terrain.HeightAt(position);
        Position = position.ToWorld(groundY);
        Yaw = yaw;
        Velocity = Vector2.Zero;
        Speed = 0f;
        Skid = 0f;
        BodyPitch = 0f;
        BodyRoll = 0f;
        SuspensionOffset = 0f;
        _suspensionVelocity = 0f;
        _lastGroundY = groundY;
        _lastForwardSpeed = 0f;
        AlignToGround(map, 1f);
    }

    /// <summary>Advances the physics by <paramref name="dt"/> seconds.</summary>
    public void Update(float dt, in DriveInput input, WorldMap map, float wetness)
    {
        VehicleSpec spec = Spec;
        Vector2 forward = Forward;
        Vector2 lateral = MathUtil.Left(forward);
        float vf = Vector2.Dot(Velocity, forward);
        float vl = Vector2.Dot(Velocity, lateral);

        Vector2 ground = Ground;
        IsOnRoad = map.Roads.IsOnRoad(ground, 1.5f);
        bool inWater = map.Terrain.WaterLevelAt(ground) is { } level && Position.Y < level - 0.25f;
        float surface = inWater ? 0.2f : IsOnRoad ? 1f : spec.OffRoad;
        float topSpeed = spec.MaxSpeed * surface;

        // Longitudinal: throttle fades out toward top speed, brake doubles as reverse at rest.
        float throttle = Math.Clamp(input.Throttle, 0f, 1f);
        float brake = Math.Clamp(input.Brake, 0f, 1f);
        if (throttle > 0f && vf > -0.5f)
        {
            vf += spec.Acceleration * throttle * MathF.Max(0f, 1f - (vf / topSpeed)) * dt;
        }
        else if (throttle > 0f)
        {
            vf += spec.Braking * throttle * dt;
        }

        if (brake > 0f)
        {
            if (vf > 0.4f)
            {
                vf = MathF.Max(0f, vf - (spec.Braking * brake * dt));
            }
            else
            {
                float reverseTop = topSpeed * 0.3f;
                vf -= spec.Acceleration * 0.7f * brake * MathF.Max(0f, 1f + (vf / reverseTop)) * dt;
            }
        }

        // Rolling resistance, air drag and the slope of the hill.
        float drag = 0.45f + (0.012f * MathF.Abs(vf)) + (vf > topSpeed ? 2.5f : 0f);
        vf -= MathF.Sign(vf) * MathF.Min(MathF.Abs(vf), drag * dt);
        vf -= 9.81f * MathF.Sin(Pitch) * 0.55f * dt;
        if (input.Handbrake)
        {
            vf -= MathF.Sign(vf) * MathF.Min(MathF.Abs(vf), spec.Braking * 0.8f * dt);
        }

        // Sideways grip: this is what rain takes away.
        float grip = spec.Grip * (1f - (0.5f * wetness)) * (input.Handbrake ? 0.3f : 1f) * (IsOnRoad ? 1f : 0.8f);
        vl *= MathF.Exp(-grip * 7.5f * dt);

        // Steering: less lock at speed, and never more yaw than the tyres can hold.
        float speedFactor = 1f / (1f + (MathF.Abs(vf) / 16f));
        float targetSteer = Math.Clamp(input.Steer, -1f, 1f) * spec.MaxSteer * speedFactor;
        SteerAngle += (targetSteer - SteerAngle) * MathUtil.Damp(9f, dt);
        float yawRate = vf / spec.Wheelbase * MathF.Tan(SteerAngle);
        float maxLateral = grip * 9.5f;
        float demand = MathF.Abs(vf * yawRate);
        if (demand > maxLateral)
        {
            yawRate *= maxLateral / demand;
        }

        Yaw = MathUtil.WrapAngle(Yaw + (yawRate * dt));
        Velocity = (forward * vf) + (lateral * vl);
        Skid = MathUtil.Saturate((MathF.Abs(vl) - 1.2f) / 5f);

        // Integrate, then get pushed out of anything solid.
        Vector2 next = ground + (Velocity * dt);
        next = Vector2.Clamp(next, new Vector2(-Terrain.HalfSize + 20f), new Vector2(Terrain.HalfSize - 20f));
        Vector2 resolved = map.ResolveCircle(next, spec.Radius, out Vector2 push);
        Impact = 0f;
        if (push != Vector2.Zero)
        {
            Vector2 normal = Vector2.Normalize(push);
            float into = Vector2.Dot(Velocity, normal);
            if (into < 0f)
            {
                Impact = -into;
                // Lose the speed into the wall, keep a little slide along it.
                Velocity -= normal * into * 1.15f;
                Velocity *= 0.86f;
            }
        }

        Speed = Vector2.Dot(Velocity, MathUtil.Forward(Yaw));
        float newGroundY = map.Terrain.HeightAt(resolved);
        Position = resolved.ToWorld(newGroundY);
        WheelSpin += Speed / spec.WheelRadius * dt;
        Revs = MathUtil.Saturate((MathF.Abs(Speed) / spec.MaxSpeed * 0.75f) + (throttle * 0.25f));
        AlignToGround(map, MathUtil.Damp(10f, dt));
        UpdateSuspension(dt, newGroundY, yawRate);
    }

    /// <summary>Kinematic move used by traffic: follows a lane, no slip.</summary>
    public void MoveKinematic(WorldMap map, Vector2 position, float yaw, float speed, float dt)
    {
        float prevYaw = Yaw;
        float newGroundY = map.Terrain.HeightAt(position);
        Position = position.ToWorld(newGroundY);
        Yaw = yaw;
        Speed = speed;
        Velocity = MathUtil.Forward(yaw) * speed;
        WheelSpin += speed / Spec.WheelRadius * dt;
        Revs = MathUtil.Saturate(MathF.Abs(speed) / Spec.MaxSpeed);
        AlignToGround(map, MathUtil.Damp(8f, dt));
        if (dt > 0.0001f)
        {
            float yawRate = MathUtil.WrapAngle(yaw - prevYaw) / dt;
            UpdateSuspension(dt, newGroundY, yawRate);
        }
        else
        {
            _lastGroundY = newGroundY;
            _lastForwardSpeed = speed;
        }
    }

    /// <summary>Spring-damper suspension heave and acceleration/cornering weight transfer.</summary>
    private void UpdateSuspension(float dt, float groundY, float yawRate)
    {
        if (dt <= 0.0001f)
        {
            return;
        }

        // Tall utility vehicles (angkot, truk, bemo) lean more noticeably than low sedans.
        float softness = Spec.Kind switch
        {
            VehicleKind.Angkot or VehicleKind.Truk or VehicleKind.Bemo or VehicleKind.TahuBulat or VehicleKind.Bakso => 1.35f,
            VehicleKind.Bajaj or VehicleKind.Delman => 1.2f,
            VehicleKind.Motor => 0.45f,
            _ => 0.9f,
        };

        // Longitudinal weight transfer: braking dives the nose (-), acceleration squats (+).
        float longAccel = Math.Clamp((Speed - _lastForwardSpeed) / dt, -14f, 14f);
        _lastForwardSpeed = Speed;
        float targetBodyPitch = Math.Clamp(longAccel * 0.0055f * softness, -0.075f, 0.065f);
        if (Impact > 1f)
        {
            targetBodyPitch -= MathF.Min(Impact * 0.008f, 0.08f);
            _suspensionVelocity -= MathF.Min(Impact * 0.14f, 0.65f);
        }

        // Lateral weight transfer: cornering rolls the body outward.
        float latAccel = Math.Clamp(Speed * yawRate, -12f, 12f);
        float targetBodyRoll = Spec.Kind == VehicleKind.Motor
            ? 0f
            : Math.Clamp(-latAccel * 0.0085f * softness, -0.11f, 0.11f);

        float blend = MathUtil.Damp(9f, dt);
        BodyPitch += (targetBodyPitch - BodyPitch) * blend;
        BodyRoll += (targetBodyRoll - BodyRoll) * blend;

        // Vertical spring-damper driven by terrain elevation steps and off-road roughness.
        float groundStep = Math.Clamp(groundY - _lastGroundY, -0.35f, 0.35f);
        _lastGroundY = groundY;
        _suspensionVelocity -= groundStep * 2.2f;

        if (!IsOnRoad && MathF.Abs(Speed) > 0.8f)
        {
            _bumpPhase += MathF.Abs(Speed) * dt * 2.4f;
            float ripple = MathF.Sin(_bumpPhase) * MathF.Min(MathF.Abs(Speed) * 0.025f, 0.22f);
            _suspensionVelocity += ripple * dt * 18f;
        }

        const float springK = 52f;
        const float damperC = 9.5f;
        float accelY = (-springK * SuspensionOffset) - (damperC * _suspensionVelocity);
        _suspensionVelocity += accelY * dt;
        SuspensionOffset = Math.Clamp(SuspensionOffset + (_suspensionVelocity * dt), -0.14f, 0.14f);
    }

    private void AlignToGround(WorldMap map, float blend)
    {
        Vector3 normal = map.Terrain.NormalAt(Position.X, Position.Z);
        Vector2 forward = Forward;
        Vector2 lateral = MathUtil.Left(forward);
        // Slope along the heading tilts the nose, slope across it rolls the body.
        float pitch = -MathF.Atan2((normal.X * forward.X) + (normal.Z * forward.Y), normal.Y);
        float roll = MathF.Atan2((normal.X * lateral.X) + (normal.Z * lateral.Y), normal.Y);
        Pitch += (pitch - Pitch) * blend;
        Roll += (roll - Roll) * blend;
    }
}
