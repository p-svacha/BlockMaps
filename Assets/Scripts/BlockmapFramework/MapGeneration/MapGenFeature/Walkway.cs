using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BlockmapFramework.WorldGeneration
{
    /// <summary>
    /// The plan of a straight path above the ground, like a bridge or stairs. Created and built by the WalkwayGenerator.
    /// </summary>
    public class Walkway
    {
        /// <summary>
        /// The direction leading from the first to the last row.
        /// </summary>
        public Direction Direction { get; private set; }
        public List<WalkwayRow> Rows { get; private set; }

        /// <summary>
        /// The ground in front of the first row. Null if the walkway doesn't start on the ground.
        /// </summary>
        public WalkwayRow StartGround { get; private set; }

        /// <summary>
        /// The ground behind the last row.
        /// </summary>
        public WalkwayRow EndGround { get; private set; }

        /// <summary>
        /// If true, it is made of solid blocks where it is above the terrain, else of thin air nodes.
        /// </summary>
        public bool IsSolid { get; private set; }

        /// <summary>
        /// Height of the fences on both sides.
        /// </summary>
        public int FenceHeight { get; init; } = 1;

        public Walkway(Direction direction, List<WalkwayRow> rows, WalkwayRow startGround, WalkwayRow endGround, bool isSolid)
        {
            IsSolid = isSolid;
            Direction = direction;
            Rows = rows;
            StartGround = startGround;
            EndGround = endGround;
        }

        /// <summary>
        /// Bridges start and end on the ground, stairs only end there.
        /// </summary>
        public bool IsBridge => StartGround != null;

        /// <summary>
        /// In altitude steps, where it is above the terrain.
        /// </summary>
        public int Thickness => GetThickness(IsSolid);
        public static int GetThickness(bool isSolid) => isSolid ? 1 : 0;

        /// <summary>
        /// Both ends that are on the ground.
        /// </summary>
        public List<WalkwayRow> Grounds => new List<WalkwayRow>() { StartGround, EndGround }.Where(g => g != null).ToList();

        /// <summary>
        /// All coordinates that are used, including the ground on both ends.
        /// </summary>
        public List<Vector2Int> Coordinates => Rows.Concat(Grounds).SelectMany(r => r.Coordinates).ToList();
    }

    /// <summary>
    /// All nodes of a walkway next to each other, ordered from left to right when looking in the direction of the walkway. It is flat or goes up or down by one.
    /// </summary>
    public class WalkwayRow
    {
        public List<Vector2Int> Coordinates { get; private set; }
        public int StartAltitude { get; private set; }
        public int EndAltitude { get; private set; }

        /// <summary>
        /// If true, the ground always gets raised instead of building something floating above it.
        /// </summary>
        public bool IsOnGround { get; set; }

        /// <summary>
        /// If true, pillars are added below.
        /// </summary>
        public bool HasPillars { get; set; }

        public int MinAltitude => Mathf.Min(StartAltitude, EndAltitude);
        public bool IsFlat => StartAltitude == EndAltitude;
        public Vector2 Center => new Vector2((float)Coordinates.Average(c => c.x), (float)Coordinates.Average(c => c.y));

        public WalkwayRow(List<Vector2Int> coordinates, int startAltitude, int endAltitude)
        {
            Coordinates = coordinates;
            StartAltitude = startAltitude;
            EndAltitude = endAltitude;
        }

        /// <summary>
        /// Returns the same row for a walkway going in the opposite direction.
        /// </summary>
        public WalkwayRow GetReversed()
        {
            return new WalkwayRow(Enumerable.Reverse(Coordinates).ToList(), EndAltitude, StartAltitude) { IsOnGround = IsOnGround, HasPillars = HasPillars };
        }
    }

    /// <summary>
    /// What a walkway is made of.
    /// </summary>
    public class WalkwayStyle
    {
        /// <summary>
        /// Should have stairs on slopes.
        /// </summary>
        public SurfaceDef Surface { get; init; }

        /// <summary>
        /// Used for pillars and the sides.
        /// </summary>
        public WallMaterialDef WallMaterial { get; init; }

        /// <summary>
        /// Fence on both sides.
        /// </summary>
        public FenceDef Fence { get; init; }

        public static WalkwayStyle Wooden => new WalkwayStyle()
        {
            Surface = SurfaceDefOf.WoodPlanks,
            WallMaterial = WallMaterialDefOf.WoodPlanks,
            Fence = FenceDefOf.WoodenFence,
        };
    }
}
