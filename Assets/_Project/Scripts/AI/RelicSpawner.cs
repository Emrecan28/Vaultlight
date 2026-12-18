// AI-assisted: Claude, 2026-12-10; reviewed by Emrecan Garip
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Vaultlight.AI
{
    /// <summary>
    /// PCG (Week 11 "PCG and Generative AI"): pick 3 of 6 pedestals, never two in the same wing, seeded.
    /// Fallback (GDD §5): unreachable pedestals are dropped; if no valid layout, use the fixed backup layout.
    /// Karahan owns the pedestal art; this only decides WHERE relics go.
    /// </summary>
    public class RelicSpawner : MonoBehaviour
    {
        [System.Serializable]
        public class Pedestal
        {
            public Transform point;
            [Tooltip("0 = West, 1 = Central, 2 = East")] public int wing;
        }

        [SerializeField] Pedestal[] _pedestals;
        [SerializeField] GameObject[] _relicPrefabs; // Sun Disk, Glass Crown, Bronze Owl
        [SerializeField] Transform _playerStart;
        [SerializeField] int[] _backupLayout = { 0, 2, 4 };
        [Tooltip("0 = random seed each run. Set a number for a repeatable demo.")]
        [SerializeField] int _seed;
        [SerializeField] bool _spawnOnStart = true;

        readonly List<GameObject> _spawned = new List<GameObject>();

        /// <summary>Used when no prefab is assigned (index, position) → relic. Set by the presentation layer.</summary>
        public static System.Func<int, Vector3, GameObject> FallbackFactory;
        public int LastSeed { get; private set; }
        public IReadOnlyList<GameObject> Spawned => _spawned;

        void Start() { if (_spawnOnStart) Spawn(); }

        public void Spawn()
        {
            Clear();
            LastSeed = _seed != 0 ? _seed : System.Environment.TickCount;
            var chosen = Choose(LastSeed);
            for (int i = 0; i < chosen.Count; i++)
            {
                var p = _pedestals[chosen[i]].point;
                var prefab = _relicPrefabs != null && i < _relicPrefabs.Length ? _relicPrefabs[i] : null;
                if (prefab != null) _spawned.Add(Instantiate(prefab, p.position, p.rotation));
                else if (FallbackFactory != null) _spawned.Add(FallbackFactory(i, p.position));
            }
            Debug.Log($"[RelicSpawner] seed {LastSeed} -> pedestals {string.Join(",", chosen)}");
        }

        public void Clear()
        {
            foreach (var go in _spawned) if (go != null) Destroy(go);
            _spawned.Clear();
        }

        /// <summary>Pure selection logic (unit tested through ChooseFrom).</summary>
        List<int> Choose(int seed)
        {
            var valid = new List<int>();
            var wings = new List<int>();
            for (int i = 0; i < _pedestals.Length; i++)
            {
                if (_pedestals[i]?.point == null) continue;
                if (_playerStart != null && !IsReachable(_playerStart.position, _pedestals[i].point.position))
                {
                    Debug.LogWarning($"[RelicSpawner] pedestal {i} unreachable, removed.");
                    continue;
                }
                valid.Add(i); wings.Add(_pedestals[i].wing);
            }
            var pick = ChooseFrom(valid, wings, 3, seed);
            return pick ?? new List<int>(_backupLayout);
        }

        /// <summary>Choose count indices with distinct wings. Null if impossible.</summary>
        public static List<int> ChooseFrom(IList<int> ids, IList<int> wings, int count, int seed)
        {
            var rng = new System.Random(seed);
            var order = new List<int>();
            for (int i = 0; i < ids.Count; i++) order.Add(i);
            for (int i = order.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (order[i], order[j]) = (order[j], order[i]); }

            var result = new List<int>();
            var usedWings = new HashSet<int>();
            foreach (int k in order)
            {
                if (usedWings.Contains(wings[k])) continue;
                usedWings.Add(wings[k]);
                result.Add(ids[k]);
                if (result.Count == count) return result;
            }
            return null;
        }

        static bool IsReachable(Vector3 from, Vector3 to)
        {
            if (!NavMesh.SamplePosition(from, out var a, 2f, NavMesh.AllAreas)) return false;
            if (!NavMesh.SamplePosition(to, out var b, 2f, NavMesh.AllAreas)) return false;
            var path = new NavMeshPath();
            return NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path)
                   && path.status == NavMeshPathStatus.PathComplete;
        }

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            if (_pedestals == null) return;
            Color[] wc = { new Color(1f, .45f, .2f), new Color(.2f, .8f, .6f), new Color(.2f, .4f, 1f) };
            foreach (var p in _pedestals)
            {
                if (p?.point == null) continue;
                Gizmos.color = wc[Mathf.Clamp(p.wing, 0, 2)];
                Gizmos.DrawWireCube(p.point.position + Vector3.up * 0.5f, Vector3.one * 0.6f);
            }
        }
#endif
    }
}
