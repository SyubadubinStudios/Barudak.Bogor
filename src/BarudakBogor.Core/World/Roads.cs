using System.Numerics;
using BarudakBogor.Numerics;

namespace BarudakBogor.World;

public enum RoadKind
{
    /// <summary>Kampung alley: walkers, motorbikes and brave angkots.</summary>
    Gang,
    Street,
    Arterial,
    /// <summary>Winding two-lane mountain road.</summary>
    Mountain,
    Toll,
}

public sealed class RoadNode(int id, Vector2 position)
{
    public int Id { get; } = id;

    public Vector2 Position { get; } = position;

    /// <summary>Ids of the edges that meet here.</summary>
    public List<int> Edges { get; } = [];

    /// <summary>Widest road meeting here, used to pave the junction.</summary>
    public float MaxWidth { get; internal set; }
}

/// <summary>A stretch of road between two junctions, stored as a polyline on the ground plane.</summary>
public sealed class RoadEdge
{
    private readonly float[] _cumulative;

    internal RoadEdge(int id, int from, int to, Vector2[] points, RoadKind kind, string nameKey)
    {
        Id = id;
        From = from;
        To = to;
        Points = points;
        Kind = kind;
        NameKey = nameKey;
        Width = WidthOf(kind);
        _cumulative = new float[points.Length];
        for (int i = 1; i < points.Length; i++)
        {
            _cumulative[i] = _cumulative[i - 1] + Vector2.Distance(points[i - 1], points[i]);
        }
    }

    public int Id { get; }

    public int From { get; }

    public int To { get; }

    public Vector2[] Points { get; }

    public RoadKind Kind { get; }

    public string NameKey { get; }

    /// <summary>Full carriageway width in metres.</summary>
    public float Width { get; }

    public float Length => _cumulative[^1];

    /// <summary>Cruising speed of traffic in m/s.</summary>
    public float SpeedLimit => Kind switch
    {
        RoadKind.Gang => 4f,
        RoadKind.Street => 9f,
        RoadKind.Arterial => 14f,
        RoadKind.Mountain => 11f,
        _ => 24f,
    };

    public static float WidthOf(RoadKind kind) => kind switch
    {
        RoadKind.Gang => 3.2f,
        RoadKind.Street => 7f,
        RoadKind.Arterial => 10f,
        RoadKind.Mountain => 8f,
        _ => 14f,
    };

    /// <summary>Distance along the edge at polyline vertex <paramref name="index"/>.</summary>
    public float DistanceAtVertex(int index) => _cumulative[index];

    /// <summary>
    /// Height of the carriageway at every vertex (even entries) and half way between each pair
    /// (odd entries): the cross-sections the view draws the road through.
    /// </summary>
    internal float[]? Profile { get; set; }

    /// <summary>
    /// Per-half-segment sidewalk bitmask (bit 0 = left (+1), bit 1 = right (-1)).
    /// Shared between terrain height queries and chunk mesh generation so pedestrians and players
    /// always stand flush on the visible sidewalk top and sidewalks never overlap other roads.
    /// </summary>
    internal byte[]? Sidewalks { get; set; }

    /// <summary>Height of the carriageway at cross-section <paramref name="section"/>.</summary>
    public float ProfileAt(int section) => Profile![section];

    /// <summary>True when cross-section span <paramref name="halfSegment"/> has a raised sidewalk on <paramref name="side"/> (+1 left, -1 right).</summary>
    public bool HasSidewalk(int halfSegment, float side)
    {
        if (Sidewalks is not { } sw || (uint)halfSegment >= (uint)sw.Length)
        {
            return false;
        }

        return (sw[halfSegment] & (side >= 0f ? 1 : 2)) != 0;
    }

    /// <summary>True when there is a raised sidewalk at <paramref name="distance"/> metres along the edge on <paramref name="side"/>.</summary>
    public bool HasSidewalkAt(float distance, float side)
    {
        if (Sidewalks is null || Points.Length < 2)
        {
            return false;
        }

        distance = Math.Clamp(distance, 0f, Length);
        int hi = Array.BinarySearch(_cumulative, distance);
        if (hi < 0)
        {
            hi = ~hi;
        }

        hi = Math.Clamp(hi, 1, Points.Length - 1);
        float span = _cumulative[hi] - _cumulative[hi - 1];
        float t = span > 1e-5f ? (distance - _cumulative[hi - 1]) / span : 0f;
        int k = ((hi - 1) * 2) + (t >= 0.5f ? 1 : 0);
        return HasSidewalk(k, side);
    }

    /// <summary>Unit direction of the road at vertex <paramref name="index"/>, as the view draws it.</summary>
    public Vector2 Tangent(int index)
    {
        Vector2 d = Points[Math.Min(index + 1, Points.Length - 1)] - Points[Math.Max(index - 1, 0)];
        return d.LengthSquared() > 1e-6f ? Vector2.Normalize(d) : Vector2.UnitY;
    }

    /// <summary>Centre and direction of cross-section <paramref name="k"/> of <see cref="Profile"/>.</summary>
    public (Vector2 Centre, Vector2 Direction) Section(int k)
    {
        int i = k / 2;
        if ((k & 1) == 0)
        {
            return (Points[i], Tangent(i));
        }

        Vector2 t = Tangent(i) + Tangent(i + 1);
        return ((Points[i] + Points[i + 1]) * 0.5f, t.LengthSquared() > 1e-6f ? Vector2.Normalize(t) : Tangent(i));
    }

    /// <summary>Height of the carriageway at <paramref name="distance"/> metres from the start.</summary>
    public float SurfaceAt(float distance)
    {
        float[] profile = Profile ?? throw new InvalidOperationException("The road surfaces have not been built.");
        distance = Math.Clamp(distance, 0f, Length);
        int hi = Array.BinarySearch(_cumulative, distance);
        if (hi < 0)
        {
            hi = ~hi;
        }

        hi = Math.Clamp(hi, 1, Points.Length - 1);
        float span = _cumulative[hi] - _cumulative[hi - 1];
        float t = span > 1e-5f ? (distance - _cumulative[hi - 1]) / span : 0f;
        int k = (hi - 1) * 2;
        return t < 0.5f
            ? MathUtil.Lerp(profile[k], profile[k + 1], t * 2f)
            : MathUtil.Lerp(profile[k + 1], profile[k + 2], (t - 0.5f) * 2f);
    }

    /// <summary>Position and smoothed cross-section direction at <paramref name="distance"/> metres from the start, matching drawn road &amp; sidewalk quads.</summary>
    public Vector2 SampleSection(float distance, out Vector2 direction)
    {
        if (Points.Length < 2)
        {
            direction = Vector2.UnitY;
            return Points.Length == 1 ? Points[0] : Vector2.Zero;
        }

        distance = Math.Clamp(distance, 0f, Length);
        int hi = Array.BinarySearch(_cumulative, distance);
        if (hi < 0)
        {
            hi = ~hi;
        }

        hi = Math.Clamp(hi, 1, Points.Length - 1);
        float span = _cumulative[hi] - _cumulative[hi - 1];
        float segT = span > 1e-5f ? (distance - _cumulative[hi - 1]) / span : 0f;
        int k = ((hi - 1) * 2) + (segT >= 0.5f ? 1 : 0);
        float localT = segT >= 0.5f ? (segT - 0.5f) * 2f : segT * 2f;
        (Vector2 a, Vector2 ta) = Section(k);
        (Vector2 b, Vector2 tb) = Section(k + 1);
        Vector2 blended = Vector2.Lerp(ta, tb, localT);
        direction = blended.LengthSquared() > 1e-6f ? Vector2.Normalize(blended) : ta;
        return Vector2.Lerp(a, b, localT);
    }

    /// <summary>Position and unit direction at <paramref name="distance"/> metres from the start.</summary>
    public Vector2 Sample(float distance, out Vector2 direction)
    {
        distance = Math.Clamp(distance, 0f, Length);
        int hi = Array.BinarySearch(_cumulative, distance);
        if (hi < 0)
        {
            hi = ~hi;
        }

        hi = Math.Clamp(hi, 1, Points.Length - 1);
        Vector2 a = Points[hi - 1];
        Vector2 b = Points[hi];
        float span = _cumulative[hi] - _cumulative[hi - 1];
        direction = span > 1e-5f ? (b - a) / span : Vector2.UnitY;
        return a + (direction * (distance - _cumulative[hi - 1]));
    }
}

/// <summary>Result of a nearest-road query. <see cref="Lateral"/> is positive to the left of the edge direction.</summary>
public readonly record struct RoadHit(RoadEdge Edge, float Distance, Vector2 Point, Vector2 Direction, float Lateral);

/// <summary>
/// The road graph of the whole map plus a uniform grid over its segments for fast
/// "what road am I near" queries (used by building placement, traffic, the HUD and missions).
/// </summary>
public sealed class RoadNetwork
{
    private const float GridCell = 96f;

    private readonly List<RoadNode> _nodes = [];
    private readonly List<RoadEdge> _edges = [];
    private readonly Dictionary<long, List<(int Edge, int Segment)>> _grid = [];

    public IReadOnlyList<RoadNode> Nodes => _nodes;

    public IReadOnlyList<RoadEdge> Edges => _edges;

    public RoadNode AddNode(Vector2 position)
    {
        RoadNode node = new(_nodes.Count, position);
        _nodes.Add(node);
        return node;
    }

    /// <summary>Adds a straight edge, subdivided so it can follow the terrain.</summary>
    public RoadEdge AddEdge(RoadNode from, RoadNode to, RoadKind kind, string nameKey) =>
        AddEdge(from, to, [from.Position, to.Position], kind, nameKey);

    /// <summary>Adds an edge along <paramref name="path"/>; the first and last points snap to the nodes.</summary>
    public RoadEdge AddEdge(RoadNode from, RoadNode to, ReadOnlySpan<Vector2> path, RoadKind kind, string nameKey)
    {
        List<Vector2> points = [from.Position];
        const float step = 14f;
        Vector2 previous = from.Position;
        for (int i = 1; i < path.Length; i++)
        {
            Vector2 target = i == path.Length - 1 ? to.Position : path[i];
            float length = Vector2.Distance(previous, target);
            int pieces = Math.Max(1, (int)MathF.Ceiling(length / step));
            for (int k = 1; k <= pieces; k++)
            {
                points.Add(Vector2.Lerp(previous, target, k / (float)pieces));
            }

            previous = target;
        }

        RoadEdge edge = new(_edges.Count, from.Id, to.Id, [.. points], kind, nameKey);
        _edges.Add(edge);
        from.Edges.Add(edge.Id);
        to.Edges.Add(edge.Id);
        from.MaxWidth = MathF.Max(from.MaxWidth, edge.Width);
        to.MaxWidth = MathF.Max(to.MaxWidth, edge.Width);
        for (int i = 0; i < edge.Points.Length - 1; i++)
        {
            Vector2 mid = (edge.Points[i] + edge.Points[i + 1]) * 0.5f;
            long key = Key(mid);
            if (!_grid.TryGetValue(key, out List<(int, int)>? bucket))
            {
                _grid[key] = bucket = [];
            }

            bucket.Add((edge.Id, i));
        }

        return edge;
    }

    /// <summary>Smooth path through control points (Catmull-Rom), sampled every ~20 m.</summary>
    public static Vector2[] Spline(ReadOnlySpan<Vector2> control)
    {
        if (control.Length < 3)
        {
            return control.ToArray();
        }

        List<Vector2> result = [control[0]];
        for (int i = 0; i < control.Length - 1; i++)
        {
            Vector2 p0 = control[Math.Max(i - 1, 0)];
            Vector2 p1 = control[i];
            Vector2 p2 = control[i + 1];
            Vector2 p3 = control[Math.Min(i + 2, control.Length - 1)];
            int pieces = Math.Max(2, (int)(Vector2.Distance(p1, p2) / 20f));
            for (int k = 1; k <= pieces; k++)
            {
                float t = k / (float)pieces;
                float t2 = t * t;
                float t3 = t2 * t;
                result.Add(0.5f * ((2f * p1) + ((p2 - p0) * t) + (((2f * p0) - (5f * p1) + (4f * p2) - p3) * t2) + ((-p0 + (3f * p1) - (3f * p2) + p3) * t3)));
            }
        }

        return [.. result];
    }

    /// <summary>The other end of <paramref name="edge"/> seen from <paramref name="nodeId"/>.</summary>
    public static int OtherEnd(RoadEdge edge, int nodeId) => edge.From == nodeId ? edge.To : edge.From;

    /// <summary>Vertical offset of drawn road ribbons above <see cref="RoadEdge.Profile"/>.</summary>
    public const float RoadLift = 0.08f;

    /// <summary>Width of urban raised sidewalks (trotoar) outside the carriageway edge.</summary>
    public const float SidewalkWidth = 1.55f;

    /// <summary>Height of the kanstin curb riser above the drawn road asphalt.</summary>
    public const float SidewalkCurbHeight = 0.16f;

    /// <summary>Total height of the visible sidewalk paving above <see cref="RoadEdge.Profile"/>.</summary>
    public const float SidewalkDeckLift = RoadLift + SidewalkCurbHeight;

    private const float RaisedCell = 4f;
    private readonly HashSet<long> _raised = [];

    /// <summary>
    /// Works out the height of every carriageway. A road is flat from kerb to kerb, so across a
    /// slope it stands above the ground on its low side: those stretches are remembered, and
    /// <see cref="SurfaceAt"/> answers for them. Call once the ground and the bridges are final.
    /// </summary>
    internal void BuildSurfaces(Terrain terrain)
    {
        foreach (RoadEdge edge in _edges)
        {
            float half = edge.Width * 0.5f;
            int count = (edge.Points.Length * 2) - 1;
            float[] profile = new float[count];
            bool[] raised = new bool[count];
            for (int k = 0; k < count; k++)
            {
                (Vector2 c, Vector2 t) = edge.Section(k);
                Vector2 side = MathUtil.Left(t) * half;
                float centre = terrain.SolidAt(c.X, c.Y);
                float left = terrain.SolidAt(c.X + side.X, c.Y + side.Y);
                float right = terrain.SolidAt(c.X - side.X, c.Y - side.Y);
                float midL = terrain.SolidAt(c.X + (side.X * 0.5f), c.Y + (side.Y * 0.5f));
                float midR = terrain.SolidAt(c.X - (side.X * 0.5f), c.Y - (side.Y * 0.5f));
                // The whole cross-section rides on the highest of its three samples so the verge never pokes through.
                profile[k] = MathF.Max(centre, MathF.Max(left, right));
                float lowest = MathF.Min(centre, MathF.Min(MathF.Min(left, right), MathF.Min(midL, midR)));
                raised[k] = profile[k] - lowest > 0.02f;
            }

            edge.Profile = profile;
            for (int k = 0; k < count - 1; k++)
            {
                if (!raised[k] && !raised[k + 1])
                {
                    continue;
                }

                (Vector2 a, Vector2 ta) = edge.Section(k);
                (Vector2 b, Vector2 tb) = edge.Section(k + 1);
                Vector2 la = MathUtil.Left(ta) * (half + 1f);
                Vector2 lb = MathUtil.Left(tb) * (half + 1f);
                Vector2 min = Vector2.Min(Vector2.Min(a + la, a - la), Vector2.Min(b + lb, b - lb));
                Vector2 max = Vector2.Max(Vector2.Max(a + la, a - la), Vector2.Max(b + lb, b - lb));
                int x0 = (int)MathF.Floor(min.X / RaisedCell);
                int x1 = (int)MathF.Floor(max.X / RaisedCell);
                int z0 = (int)MathF.Floor(min.Y / RaisedCell);
                int z1 = (int)MathF.Floor(max.Y / RaisedCell);
                for (int rz = z0; rz <= z1; rz++)
                {
                    for (int rx = x0; rx <= x1; rx++)
                    {
                        _raised.Add(((long)rx << 32) ^ (uint)rz);
                    }
                }
            }
        }
    }

    /// <summary>
    /// Determines which urban road edges carry raised sidewalks (trotoar) on each side independently,
    /// suppressing any piece that would overlap another road carriageway, a junction disc, a bridge,
    /// water, a tight inner bend, or a solid building. Also registers every sidewalk footprint in
    /// <see cref="_raised"/> so <see cref="SurfaceAt"/> lifts pedestrians and the player flush onto
    /// the visible sidewalk deck.
    /// </summary>
    internal void BuildSidewalks(WorldMap map)
    {
        Terrain terrain = map.Terrain;
        foreach (RoadEdge edge in _edges)
        {
            if (edge.Kind is not (RoadKind.Arterial or RoadKind.Street) || edge.Length <= 18f || edge.Points.Length < 2)
            {
                continue;
            }

            float half = edge.Width * 0.5f;
            int halfCount = (edge.Points.Length - 1) * 2;
            byte[] mask = new byte[halfCount];
            float startClear = JunctionClearance(edge, edge.From);
            float endClear = JunctionClearance(edge, edge.To);
            bool any = false;

            for (int k = 0; k < halfCount; k++)
            {
                int seg = k / 2;
                float segD0 = edge.DistanceAtVertex(seg);
                float segD1 = edge.DistanceAtVertex(seg + 1);
                float d0 = (k & 1) == 0 ? segD0 : (segD0 + segD1) * 0.5f;
                float d1 = (k & 1) == 0 ? (segD0 + segD1) * 0.5f : segD1;
                if (d0 < startClear || d1 > edge.Length - endClear)
                {
                    continue;
                }

                (Vector2 a, Vector2 ta) = edge.Section(k);
                (Vector2 b, Vector2 tb) = edge.Section(k + 1);
                Vector2 chord = b - a;
                float segLenSq = chord.LengthSquared();
                if (segLenSq < 1f)
                {
                    continue;
                }

                Vector2 chordDir = chord / MathF.Sqrt(segLenSq);
                if (Vector2.Dot(ta, tb) < 0.85f || Vector2.Dot(ta, chordDir) < 0.85f || Vector2.Dot(tb, chordDir) < 0.85f)
                {
                    continue;
                }

                Vector2 leftA = MathUtil.Left(ta);
                Vector2 leftB = MathUtil.Left(tb);
                byte bits = 0;
                foreach (float side in (ReadOnlySpan<float>)[1f, -1f])
                {
                    Vector2 inA = a + (leftA * side * half);
                    Vector2 outA = a + (leftA * side * (half + SidewalkWidth));
                    Vector2 inB = b + (leftB * side * half);
                    Vector2 outB = b + (leftB * side * (half + SidewalkWidth));
                    // Guard against tight inner-curve folding, twisted tangents, or concave bowtie quads.
                    if (Vector2.Dot(inB - inA, chord) < 0.45f * segLenSq
                        || Vector2.Dot(outB - outA, chord) < 0.45f * segLenSq
                        || !IsConvexQuad(inA, outA, outB, inB))
                    {
                        continue;
                    }

                    Vector2 midIn = (inA + inB) * 0.5f;
                    Vector2 midOut = (outA + outB) * 0.5f;
                    Vector2 center = (midIn + midOut) * 0.5f;

                    // Ensure the sidewalk center truly lies outside its own road's carriageway.
                    MathUtil.ClosestOnSegment(edge.Points[seg], edge.Points[seg + 1], center, out Vector2 ownClosest);
                    if (Vector2.DistanceSquared(center, ownClosest) < (half + 0.15f) * (half + 0.15f))
                    {
                        continue;
                    }

                    if (map.LandUseAt(center) is not (LandUse.Kota or LandUse.Pasar or LandUse.Modern or LandUse.Kampus or LandUse.Kampung))
                    {
                        continue;
                    }

                    if (terrain.CorridorClearance(center) <= 12f
                        || terrain.WaterLevelAt(center) is not null
                        || terrain.WaterLevelAt(midOut) is not null
                        || IsNearBridge(map, center, 6f))
                    {
                        continue;
                    }

                    // Reject any sidewalk quad that intrudes on another road's carriageway, dual-lane median, or junction disc.
                    if (OverlapsOtherRoad(edge.Id, seg, inA, 0.35f)
                        || OverlapsOtherRoad(edge.Id, seg, inB, 0.35f)
                        || OverlapsOtherRoad(edge.Id, seg, midIn, 0.35f)
                        || OverlapsOtherRoad(edge.Id, seg, outA, 1.15f)
                        || OverlapsOtherRoad(edge.Id, seg, outB, 1.15f)
                        || OverlapsOtherRoad(edge.Id, seg, midOut, 1.15f)
                        || OverlapsOtherRoad(edge.Id, seg, center, 0.85f))
                    {
                        continue;
                    }

                    // Keep sidewalks outside real OSM buildings and landmark footprints.
                    if (map.IsInsideBuilding(center, 0f) || map.IsInsideBuilding(midOut, -0.15f))
                    {
                        continue;
                    }

                    bits |= (byte)(side > 0f ? 1 : 2);
                }

                mask[k] = bits;
                any |= bits != 0;
            }

            if (!any)
            {
                continue;
            }

            // Strip isolated single-half-segment stubs (~7 m) so sidewalks only appear as clean continuous runs.
            if (halfCount >= 3)
            {
                for (int sideBit = 1; sideBit <= 2; sideBit++)
                {
                    for (int k = 0; k < halfCount; k++)
                    {
                        if ((mask[k] & sideBit) == 0)
                        {
                            continue;
                        }

                        bool prev = k > 0 && (mask[k - 1] & sideBit) != 0;
                        bool next = k + 1 < halfCount && (mask[k + 1] & sideBit) != 0;
                        if (!prev && !next)
                        {
                            mask[k] &= (byte)~sideBit;
                        }
                    }
                }
            }

            bool hasAny = false;
            for (int k = 0; k < halfCount; k++)
            {
                if (mask[k] == 0)
                {
                    continue;
                }

                hasAny = true;
                (Vector2 a, Vector2 ta) = edge.Section(k);
                (Vector2 b, Vector2 tb) = edge.Section(k + 1);
                Vector2 la = MathUtil.Left(ta) * (half + SidewalkWidth + 0.6f);
                Vector2 lb = MathUtil.Left(tb) * (half + SidewalkWidth + 0.6f);
                Vector2 min = Vector2.Min(Vector2.Min(a + la, a - la), Vector2.Min(b + lb, b - lb));
                Vector2 max = Vector2.Max(Vector2.Max(a + la, a - la), Vector2.Max(b + lb, b - lb));
                int x0 = (int)MathF.Floor(min.X / RaisedCell);
                int x1 = (int)MathF.Floor(max.X / RaisedCell);
                int z0 = (int)MathF.Floor(min.Y / RaisedCell);
                int z1 = (int)MathF.Floor(max.Y / RaisedCell);
                for (int rz = z0; rz <= z1; rz++)
                {
                    for (int rx = x0; rx <= x1; rx++)
                    {
                        _raised.Add(((long)rx << 32) ^ (uint)rz);
                    }
                }
            }

            if (hasAny)
            {
                edge.Sidewalks = mask;
            }
        }
    }

    private float JunctionClearance(RoadEdge edge, int nodeId)
    {
        RoadNode node = _nodes[nodeId];
        if (node.Edges.Count <= 1)
        {
            return 1.5f;
        }

        if (node.Edges.Count == 2)
        {
            int otherId = node.Edges[0] == edge.Id ? node.Edges[1] : node.Edges[0];
            RoadEdge other = _edges[otherId];
            if (other.Kind == edge.Kind)
            {
                Vector2 dirA = edge.From == nodeId ? edge.Tangent(0) : -edge.Tangent(edge.Points.Length - 1);
                Vector2 dirB = other.From == nodeId ? other.Tangent(0) : -other.Tangent(other.Points.Length - 1);
                // Nearly straight continuation of the same street: keep the sidewalk seamless.
                if (Vector2.Dot(dirA, -dirB) > 0.9f)
                {
                    return 0f;
                }
            }

            return (node.MaxWidth * 0.62f) + SidewalkWidth + 1.5f;
        }

        return (node.MaxWidth * 0.68f) + SidewalkWidth + 2f;
    }

    private bool OverlapsOtherRoad(int selfEdgeId, int selfSegment, Vector2 p, float margin)
    {
        int cx = (int)MathF.Floor(p.X / GridCell);
        int cz = (int)MathF.Floor(p.Y / GridCell);
        for (int gz = cz - 1; gz <= cz + 1; gz++)
        {
            for (int gx = cx - 1; gx <= cx + 1; gx++)
            {
                if (!_grid.TryGetValue(Key(gx, gz), out List<(int Edge, int Segment)>? bucket))
                {
                    continue;
                }

                foreach ((int edgeId, int segment) in bucket)
                {
                    if (edgeId == selfEdgeId && Math.Abs(segment - selfSegment) <= 1)
                    {
                        continue;
                    }

                    RoadEdge other = _edges[edgeId];
                    float reach = (other.Width * 0.5f) + margin;
                    MathUtil.ClosestOnSegment(other.Points[segment], other.Points[segment + 1], p, out Vector2 closest);
                    if (Vector2.DistanceSquared(p, closest) < reach * reach)
                    {
                        return true;
                    }

                    if (edgeId != selfEdgeId)
                    {
                        RoadNode fromNode = _nodes[other.From];
                        if (fromNode.Edges.Count >= 3)
                        {
                            float jr = (fromNode.MaxWidth * 0.68f) + 0.9f;
                            if (Vector2.DistanceSquared(p, fromNode.Position) < jr * jr)
                            {
                                return true;
                            }
                        }

                        RoadNode toNode = _nodes[other.To];
                        if (toNode.Edges.Count >= 3)
                        {
                            float jr = (toNode.MaxWidth * 0.68f) + 0.9f;
                            if (Vector2.DistanceSquared(p, toNode.Position) < jr * jr)
                            {
                                return true;
                            }
                        }
                    }
                }
            }
        }

        return false;
    }

    private static bool IsNearBridge(WorldMap map, Vector2 p, float margin)
    {
        foreach (Bridge bridge in map.Bridges)
        {
            float reach = bridge.HalfWidth + margin;
            float reachSq = reach * reach;
            for (int i = 0; i < bridge.Path.Length - 1; i++)
            {
                MathUtil.ClosestOnSegment(bridge.Path[i], bridge.Path[i + 1], p, out Vector2 closest);
                if (Vector2.DistanceSquared(p, closest) < reachSq)
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// Height of the road carriageway or raised sidewalk at a world point where built up above the
    /// ground, otherwise <see cref="float.MinValue"/>.
    /// </summary>
    public float SurfaceAt(float x, float z) => SurfaceAtCore(x, z, includeSidewalks: true);

    /// <summary>
    /// Height of the road carriageway only (excluding raised sidewalks), used when drawing junction
    /// asphalt discs so junctions never lift onto an adjacent sidewalk.
    /// </summary>
    public float CarriagewaySurfaceAt(float x, float z) => SurfaceAtCore(x, z, includeSidewalks: false);

    private float SurfaceAtCore(float x, float z, bool includeSidewalks)
    {
        if (!_raised.Contains(((long)(int)MathF.Floor(x / RaisedCell) << 32) ^ (uint)(int)MathF.Floor(z / RaisedCell)))
        {
            return float.MinValue;
        }

        // Every road that covers the point has a say (a slip road beside a toll road, two streets
        // at a junction, or a raised sidewalk): what one stands on is the highest of them.
        Vector2 p = new(x, z);
        int cx = (int)MathF.Floor(x / GridCell);
        int cz = (int)MathF.Floor(z / GridCell);
        float surface = float.MinValue;
        for (int gz = cz - 1; gz <= cz + 1; gz++)
        {
            for (int gx = cx - 1; gx <= cx + 1; gx++)
            {
                if (!_grid.TryGetValue(Key(gx, gz), out List<(int Edge, int Segment)>? bucket))
                {
                    continue;
                }

                foreach ((int edgeId, int segment) in bucket)
                {
                    RoadEdge edge = _edges[edgeId];
                    Vector2 a = edge.Points[segment];
                    Vector2 b = edge.Points[segment + 1];
                    float half = edge.Width * 0.5f;
                    bool hasSw = includeSidewalks && edge.Sidewalks is not null;
                    float outerReach = hasSw ? half + SidewalkWidth + 0.14f : half + 0.3f;
                    MathUtil.ClosestOnSegment(a, b, p, out Vector2 closest);
                    if (Vector2.DistanceSquared(p, closest) > (outerReach + 3f) * (outerReach + 3f))
                    {
                        continue;
                    }

                    // The road is drawn as two quads per segment, each between two cross-sections
                    // that turn with the road. Find the quad the point is in, and how far along it.
                    float[] profile = edge.Profile!;
                    for (int k = segment * 2; k < (segment * 2) + 2; k++)
                    {
                        (Vector2 from, Vector2 fromDirection) = edge.Section(k);
                        (Vector2 to, Vector2 toDirection) = edge.Section(k + 1);

                        // Exact point-in-quad check against the exact sidewalk polygons drawn by ChunkBuilder,
                        // so curved or sloped sidewalks never drop walkers onto raw ground beneath the paving.
                        if (hasSw && edge.Sidewalks![k] != 0)
                        {
                            Vector2 leftA = MathUtil.Left(fromDirection);
                            Vector2 leftB = MathUtil.Left(toDirection);
                            foreach (float side in (ReadOnlySpan<float>)[1f, -1f])
                            {
                                if (!edge.HasSidewalk(k, side))
                                {
                                    continue;
                                }

                                Vector2 inA = from + (leftA * side * (half - 0.04f));
                                Vector2 outA = from + (leftA * side * (half + SidewalkWidth + 0.14f));
                                Vector2 inB = to + (leftB * side * (half - 0.04f));
                                Vector2 outB = to + (leftB * side * (half + SidewalkWidth + 0.14f));
                                if (PointInQuad(p, inA, outA, outB, inB, pad: 0.12f))
                                {
                                    Vector2 midA = (inA + outA) * 0.5f;
                                    Vector2 midB = (inB + outB) * 0.5f;
                                    Vector2 span = midB - midA;
                                    float spanLenSq = span.LengthSquared();
                                    float st = spanLenSq > 1e-4f ? Math.Clamp(Vector2.Dot(p - midA, span) / spanLenSq, 0f, 1f) : 0.5f;
                                    surface = MathF.Max(surface, MathUtil.Lerp(profile[k], profile[k + 1], st) + SidewalkDeckLift);
                                }
                            }
                        }

                        float roadReach = half + 0.3f;
                        float past = Vector2.Dot(p - from, fromDirection);
                        float ahead = Vector2.Dot(to - p, toDirection);
                        if (past >= -0.05f && ahead >= -0.05f && past + ahead >= 1e-4f)
                        {
                            float t = Math.Clamp(past / (past + ahead), 0f, 1f);
                            if (Vector2.DistanceSquared(p, Vector2.Lerp(from, to, t)) <= roadReach * roadReach)
                            {
                                surface = MathF.Max(surface, MathUtil.Lerp(profile[k], profile[k + 1], t));
                            }
                        }
                        else
                        {
                            // On tight bends cross-section planes can intersect on the inside kerb; still
                            // honour the cross-sections themselves and the span strictly between them.
                            if (MathF.Abs(past) <= 0.25f && Vector2.DistanceSquared(p, from) <= roadReach * roadReach)
                            {
                                surface = MathF.Max(surface, profile[k]);
                            }

                            if (MathF.Abs(ahead) <= 0.25f && Vector2.DistanceSquared(p, to) <= roadReach * roadReach)
                            {
                                surface = MathF.Max(surface, profile[k + 1]);
                            }

                            Vector2 seg = to - from;
                            float segLen2 = seg.LengthSquared();
                            if (segLen2 > 1e-4f)
                            {
                                float u = Vector2.Dot(p - from, seg) / segLen2;
                                if (u is >= 0f and <= 1f && Vector2.DistanceSquared(p, from + (seg * u)) <= roadReach * roadReach)
                                {
                                    surface = MathF.Max(surface, MathUtil.Lerp(profile[k], profile[k + 1], u));
                                }
                            }
                        }
                    }
                }
            }
        }

        return surface;
    }

    private static bool IsConvexQuad(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
    {
        static float Cross(Vector2 u, Vector2 v) => (u.X * v.Y) - (u.Y * v.X);

        float z0 = Cross(b - a, c - b);
        float z1 = Cross(c - b, d - c);
        float z2 = Cross(d - c, a - d);
        float z3 = Cross(a - d, b - a);
        return (z0 > 1e-4f && z1 > 1e-4f && z2 > 1e-4f && z3 > 1e-4f)
            || (z0 < -1e-4f && z1 < -1e-4f && z2 < -1e-4f && z3 < -1e-4f);
    }

    /// <summary>True when <paramref name="p"/> lies inside convex quad (a,b,c,d) or within <paramref name="pad"/> metres of its boundary.</summary>
    private static bool PointInQuad(Vector2 p, Vector2 a, Vector2 b, Vector2 c, Vector2 d, float pad)
    {
        float minX = MathF.Min(MathF.Min(a.X, b.X), MathF.Min(c.X, d.X)) - pad;
        float maxX = MathF.Max(MathF.Max(a.X, b.X), MathF.Max(c.X, d.X)) + pad;
        float minY = MathF.Min(MathF.Min(a.Y, b.Y), MathF.Min(c.Y, d.Y)) - pad;
        float maxY = MathF.Max(MathF.Max(a.Y, b.Y), MathF.Max(c.Y, d.Y)) + pad;
        if (p.X < minX || p.X > maxX || p.Y < minY || p.Y > maxY)
        {
            return false;
        }

        static float Cross(Vector2 u, Vector2 v) => (u.X * v.Y) - (u.Y * v.X);

        float c0 = Cross(b - a, p - a);
        float c1 = Cross(c - b, p - b);
        float c2 = Cross(d - c, p - c);
        float c3 = Cross(a - d, p - d);
        if ((c0 >= 0f && c1 >= 0f && c2 >= 0f && c3 >= 0f) || (c0 <= 0f && c1 <= 0f && c2 <= 0f && c3 <= 0f))
        {
            return true;
        }

        float padSq = pad * pad;
        MathUtil.ClosestOnSegment(a, b, p, out Vector2 q);
        if (Vector2.DistanceSquared(p, q) <= padSq) return true;
        MathUtil.ClosestOnSegment(b, c, p, out q);
        if (Vector2.DistanceSquared(p, q) <= padSq) return true;
        MathUtil.ClosestOnSegment(c, d, p, out q);
        if (Vector2.DistanceSquared(p, q) <= padSq) return true;
        MathUtil.ClosestOnSegment(d, a, p, out q);
        return Vector2.DistanceSquared(p, q) <= padSq;
    }

    /// <summary>Nearest road within <paramref name="maxDistance"/> metres, or null.</summary>
    public RoadHit? Nearest(Vector2 p, float maxDistance = 96f, Func<RoadEdge, bool>? filter = null)
    {
        int reach = (int)MathF.Ceiling(maxDistance / GridCell);
        int cx = (int)MathF.Floor(p.X / GridCell);
        int cz = (int)MathF.Floor(p.Y / GridCell);
        float best = maxDistance * maxDistance;
        RoadHit? hit = null;
        for (int z = cz - reach; z <= cz + reach; z++)
        {
            for (int x = cx - reach; x <= cx + reach; x++)
            {
                if (!_grid.TryGetValue(Key(x, z), out List<(int Edge, int Segment)>? bucket))
                {
                    continue;
                }

                foreach ((int edgeId, int segment) in bucket)
                {
                    RoadEdge edge = _edges[edgeId];
                    if (filter is not null && !filter(edge))
                    {
                        continue;
                    }

                    Vector2 a = edge.Points[segment];
                    Vector2 b = edge.Points[segment + 1];
                    float t = MathUtil.ClosestOnSegment(a, b, p, out Vector2 closest);
                    float d2 = Vector2.DistanceSquared(p, closest);
                    if (d2 < best)
                    {
                        best = d2;
                        Vector2 direction = Vector2.Normalize(b - a);
                        float along = edge.DistanceAtVertex(segment) + (t * Vector2.Distance(a, b));
                        float lateral = Vector2.Dot(p - closest, MathUtil.Left(direction));
                        hit = new RoadHit(edge, along, closest, direction, lateral);
                    }
                }
            }
        }

        return hit;
    }

    /// <summary>True when the point lies on a carriageway (plus <paramref name="margin"/>).</summary>
    public bool IsOnRoad(Vector2 p, float margin = 0f)
    {
        RoadHit? hit = Nearest(p, 24f + margin);
        return hit is { } h && Vector2.Distance(p, h.Point) <= (h.Edge.Width * 0.5f) + margin;
    }

    /// <summary>Visits every polyline segment whose midpoint lies inside the axis-aligned box.</summary>
    public void ForEachSegment(Vector2 min, Vector2 max, Action<RoadEdge, int> visit)
    {
        int x0 = (int)MathF.Floor(min.X / GridCell);
        int x1 = (int)MathF.Floor(max.X / GridCell);
        int z0 = (int)MathF.Floor(min.Y / GridCell);
        int z1 = (int)MathF.Floor(max.Y / GridCell);
        for (int z = z0; z <= z1; z++)
        {
            for (int x = x0; x <= x1; x++)
            {
                if (!_grid.TryGetValue(Key(x, z), out List<(int Edge, int Segment)>? bucket))
                {
                    continue;
                }

                foreach ((int edgeId, int segment) in bucket)
                {
                    RoadEdge edge = _edges[edgeId];
                    Vector2 mid = (edge.Points[segment] + edge.Points[segment + 1]) * 0.5f;
                    if (mid.X >= min.X && mid.X < max.X && mid.Y >= min.Y && mid.Y < max.Y)
                    {
                        visit(edge, segment);
                    }
                }
            }
        }
    }

    /// <summary>
    /// Fastest route between two junctions (A* on travel time). Returns the edge ids in order,
    /// or an empty list when the nodes are not connected.
    /// </summary>
    public List<int> FindRoute(int fromNode, int toNode)
    {
        List<int> route = [];
        if (fromNode == toNode)
        {
            return route;
        }

        Dictionary<int, (int Edge, float Cost)> visited = new() { [fromNode] = (-1, 0f) };
        PriorityQueue<int, float> open = new();
        open.Enqueue(fromNode, 0f);
        Vector2 goal = _nodes[toNode].Position;
        while (open.TryDequeue(out int current, out _))
        {
            if (current == toNode)
            {
                break;
            }

            float cost = visited[current].Cost;
            foreach (int edgeId in _nodes[current].Edges)
            {
                RoadEdge edge = _edges[edgeId];
                int next = OtherEnd(edge, current);
                float nextCost = cost + (edge.Length / edge.SpeedLimit);
                if (!visited.TryGetValue(next, out (int Edge, float Cost) seen) || nextCost < seen.Cost)
                {
                    visited[next] = (edgeId, nextCost);
                    open.Enqueue(next, nextCost + (Vector2.Distance(_nodes[next].Position, goal) / 24f));
                }
            }
        }

        if (!visited.ContainsKey(toNode))
        {
            return route;
        }

        for (int node = toNode; node != fromNode;)
        {
            int edgeId = visited[node].Edge;
            route.Add(edgeId);
            node = OtherEnd(_edges[edgeId], node);
        }

        route.Reverse();
        return route;
    }

    /// <summary>Junction closest to a point (linear scan; used at generation and mission setup only).</summary>
    public RoadNode NearestNode(Vector2 p)
    {
        RoadNode best = _nodes[0];
        float bestDistance = float.MaxValue;
        foreach (RoadNode node in _nodes)
        {
            float d = Vector2.DistanceSquared(node.Position, p);
            if (d < bestDistance)
            {
                bestDistance = d;
                best = node;
            }
        }

        return best;
    }

    private static long Key(Vector2 p) => Key((int)MathF.Floor(p.X / GridCell), (int)MathF.Floor(p.Y / GridCell));

    private static long Key(int x, int z) => ((long)x << 32) ^ (uint)z;
}
