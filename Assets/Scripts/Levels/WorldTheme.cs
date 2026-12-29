using UnityEngine;

namespace SkylineEscape
{
    /// <summary>Per-world assets and look. Create via Assets > Create > Skyline Escape > World Theme.</summary>
    [CreateAssetMenu(menuName = "Skyline Escape/World Theme", fileName = "World_")]
    public class WorldTheme : ScriptableObject
    {
        public string displayName;
        public GameObject groundPrefab;          // one chunk-long road/floor tile
        public GameObject[] sideDecorPrefabs;    // buildings, palms, pines, ruins...
        public GameObject[] lowObstacles;        // jump over (barriers, boxes)
        public GameObject[] highObstacles;       // slide under (signs, arches)
        public GameObject[] fullObstacles;       // must change lane (trains, cars)
        public Color skyColor = new Color(0.5f, 0.75f, 1f);
        public Color fogColor = new Color(0.7f, 0.85f, 1f);
        public float fogDensity = 0.012f;
        public AudioClip music;
    }
}
