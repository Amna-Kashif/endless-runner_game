using UnityEngine;

namespace SkylineEscape
{
    public enum ObstacleKind { Low, High, Full }

    /// <summary>
    /// Put on any obstacle prefab (with a trigger collider). Low = jump over, High = slide under,
    /// Full = change lane. If moveSpeed > 0 it drives toward the player (traffic, trains).
    /// </summary>
    public class Obstacle : MonoBehaviour
    {
        public ObstacleKind kind = ObstacleKind.Low;
        [HideInInspector] public float moveSpeed;   // set by spawner, m/s along -Z

        void Update()
        {
            if (moveSpeed > 0f) transform.position += Vector3.back * (moveSpeed * Time.deltaTime);
        }
    }
}
