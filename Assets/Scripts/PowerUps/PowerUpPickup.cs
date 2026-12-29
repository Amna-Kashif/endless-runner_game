using UnityEngine;

namespace SkylineEscape
{
    public class PowerUpPickup : MonoBehaviour
    {
        public PowerUpType type;

        void Update() => transform.Rotate(0f, 120f * Time.deltaTime, 0f, Space.World);

        void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            if (PowerUpManager.Instance != null && PowerUpManager.Instance.Activate(type))
                gameObject.SetActive(false);
        }
    }
}
