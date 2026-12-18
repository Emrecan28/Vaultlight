// Written with Claude; edited by Emrecan Garip: room names match the GDD map and both scenes.
using UnityEngine;
using UnityEngine.AI;

namespace Vaultlight.AI
{
    /// <summary>
    /// The museum's named rooms (GDD §7 map, 40×30 m, same layout in Museum.unity and the test scene).
    /// Used by the LLM dispatcher: the prompt lists these ids, and a reply is only accepted when it
    /// names one of them (the model proposes, the code decides).
    /// </summary>
    public static class MuseumRooms
    {
        public readonly struct Room
        {
            public readonly string Id;
            public readonly Rect Area; // x/z rectangle in world space
            public Room(string id, float xMin, float xMax, float zMin, float zMax) { Id = id; Area = Rect.MinMaxRect(xMin, zMin, xMax, zMax); }
            public Vector3 Center => new Vector3(Area.center.x, 0f, Area.center.y);
        }

        public static readonly Room[] All =
        {
            new Room("staff_room",      -20f, -8f, -15f, -8f),
            new Room("west_gallery_b",  -20f, -8f,  -8f,  3f),
            new Room("west_gallery_a",  -20f, -8f,   3f, 15f),
            new Room("central_hall",     -8f,  8f, -15f, 10f),
            new Room("storage",          -8f,  8f,  10f, 15f),
            new Room("east_gallery_b",    8f, 20f, -15f, -2f),
            new Room("east_gallery_a",    8f, 20f,  -2f, 10f),
            new Room("loading_dock",      8f, 20f,  10f, 15f),
        };

        public const string ExitRoom = "loading_dock";

        public static string IdAt(Vector3 p)
        {
            foreach (var r in All) if (r.Area.Contains(new Vector2(p.x, p.z))) return r.Id;
            return "central_hall";
        }

        public static bool TryGet(string id, out Room room)
        {
            foreach (var r in All) if (r.Id == id) { room = r; return true; }
            room = default;
            return false;
        }

        /// <summary>A walkable point near the room centre, or false if the room has no NavMesh there.</summary>
        public static bool TryGetPoint(string id, out Vector3 point)
        {
            point = default;
            if (!TryGet(id, out var r)) return false;
            if (!NavMesh.SamplePosition(r.Center, out var hit, 4f, NavMesh.AllAreas)) return false;
            point = hit.position;
            return true;
        }
    }
}
