using System.Collections.Generic;
using UnityEngine;

namespace SkylineEscape
{
    /// <summary>
    /// Endless, data-driven level generation. Streams ground tiles, side decor and obstacle rows
    /// ahead of the player and recycles everything behind it through object pools.
    /// Every obstacle row always leaves at least one lane free, so a level is never impassable.
    /// </summary>
    public class LevelSpawner : MonoBehaviour
    {
        [SerializeField] Transform player;
        [SerializeField] WorldTheme[] worlds;          // index matches LevelDefinition.world
        [SerializeField] GameObject coinPrefab;
        [SerializeField] GameObject gemPrefab;
        [SerializeField] GameObject[] powerUpPrefabs;  // each has PowerUpPickup
        [SerializeField] float tileLength = 20f;
        [SerializeField] float rowSpacing = 16f;
        [SerializeField] float spawnAhead = 140f;
        [SerializeField] float despawnBehind = 25f;
        [SerializeField] float laneWidth = 2.5f;
        [SerializeField] float firstRowZ = 40f;        // safe run-up at start
        [SerializeField, Range(0f, 1f)] float powerUpChance = 0.06f;
        [SerializeField, Range(0f, 1f)] float gemChance = 0.04f;

        struct Live { public GameObject go; public ObjectPool pool; public float z; }

        readonly Dictionary<GameObject, ObjectPool> pools = new Dictionary<GameObject, ObjectPool>();
        readonly List<Live> live = new List<Live>(128);
        WorldTheme theme;
        LevelDefinition level;
        float nextTileZ, nextRowZ;
        bool ready;

        void OnEnable() => GameEvents.StateChanged += OnState;
        void OnDisable() => GameEvents.StateChanged -= OnState;

        void OnState(GameState s)
        {
            if (s != GameState.Running || ready) return;
            level = GameManager.Instance.Level;
            theme = worlds != null && worlds.Length > 0 ? worlds[Mathf.Clamp(level.world, 0, worlds.Length - 1)] : null;
            if (theme == null) { Debug.LogError("LevelSpawner: assign WorldTheme assets."); return; }

            RenderSettings.fog = true;
            RenderSettings.fogColor = theme.fogColor;
            RenderSettings.fogDensity = theme.fogDensity;
            if (Camera.main) { Camera.main.clearFlags = CameraClearFlags.SolidColor; Camera.main.backgroundColor = theme.skyColor; }

            nextTileZ = -tileLength; // one tile behind start
            nextRowZ = firstRowZ;
            ready = true;
        }

        void Update()
        {
            if (!ready || !player) return;
            float pz = player.position.z;

            while (nextTileZ < pz + spawnAhead) { SpawnTile(nextTileZ); nextTileZ += tileLength; }
            while (nextRowZ < pz + spawnAhead) { SpawnRow(nextRowZ); nextRowZ += rowSpacing; }

            for (int i = live.Count - 1; i >= 0; i--)
            {
                var l = live[i];
                bool gone = !l.go.activeSelf;                                  // collected coin etc.
                float z = l.go.transform.position.z;                           // moving obstacles drift
                if (gone || z < pz - despawnBehind)
                {
                    l.pool.Release(l.go);
                    live.RemoveAt(i);                                          // swap-free; list is small
                }
            }
        }

        ObjectPool PoolFor(GameObject prefab)
        {
            if (!pools.TryGetValue(prefab, out var p))
            {
                p = new ObjectPool(prefab, transform, 2);
                pools[prefab] = p;
            }
            return p;
        }

        GameObject Spawn(GameObject prefab, Vector3 pos)
        {
            if (!prefab) return null;
            var pool = PoolFor(prefab);
            var go = pool.Get(pos, prefab.transform.rotation);
            live.Add(new Live { go = go, pool = pool, z = pos.z });
            return go;
        }

        void SpawnTile(float z)
        {
            Spawn(theme.groundPrefab, new Vector3(0f, 0f, z));
            if (theme.sideDecorPrefabs == null || theme.sideDecorPrefabs.Length == 0) return;
            for (int side = -1; side <= 1; side += 2)
                Spawn(Pick(theme.sideDecorPrefabs), new Vector3(side * (laneWidth * 3f + Random.Range(2f, 8f)), 0f, z + Random.Range(0f, tileLength)));
        }

        void SpawnRow(float z)
        {
            int free = Random.Range(-1, 2); // lane guaranteed clear

            if (Random.value < level.obstacleDensity)
            {
                // Block 1 or 2 other lanes (2 only once the level is hard enough).
                int blocks = (level.obstacleDensity > 0.5f && Random.value < 0.5f) ? 2 : 1;
                int placed = 0;
                for (int lane = -1; lane <= 1 && placed < blocks; lane++)
                {
                    if (lane == free) continue;
                    PlaceObstacle(lane, z);
                    placed++;
                }
            }

            // Coins: a line down the free lane, plus the occasional pickup.
            if (Random.value < level.coinDensity)
            {
                for (int i = 0; i < 5; i++)
                    Spawn(coinPrefab, new Vector3(free * laneWidth, 1f, z - rowSpacing * 0.4f + i * 1.6f));
            }
            if (gemPrefab && Random.value < gemChance)
                Spawn(gemPrefab, new Vector3(free * laneWidth, 1.2f, z + rowSpacing * 0.3f));
            if (powerUpPrefabs != null && powerUpPrefabs.Length > 0 && Random.value < powerUpChance)
                Spawn(Pick(powerUpPrefabs), new Vector3(free * laneWidth, 1.2f, z - rowSpacing * 0.6f));
        }

        void PlaceObstacle(int lane, float z)
        {
            // Full obstacles appear more as difficulty rises.
            float r = Random.value;
            GameObject[] set =
                r < 0.25f + level.obstacleDensity * 0.3f ? theme.fullObstacles :
                r < 0.70f ? theme.lowObstacles : theme.highObstacles;
            if (set == null || set.Length == 0) set = theme.lowObstacles;
            if (set == null || set.Length == 0) return;

            var go = Spawn(Pick(set), new Vector3(lane * laneWidth, 0f, z));
            if (go && go.TryGetComponent(out Obstacle ob))
                ob.moveSpeed = (ob.kind == ObstacleKind.Full && Random.value < level.movingChance)
                    ? Random.Range(6f, 12f) : 0f;
        }

        static GameObject Pick(GameObject[] a) => a[Random.Range(0, a.Length)];
    }
}
