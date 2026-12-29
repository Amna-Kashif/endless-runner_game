using UnityEngine;

namespace SkylineEscape
{
    public enum PickupKind { Coin, Gem }

    /// <summary>Coin / gem pickup. Spins, gets pulled in by the Coin Magnet, and fires events on collect.</summary>
    public class Coin : MonoBehaviour
    {
        public PickupKind kind = PickupKind.Coin;
        public int value = 1;
        [SerializeField] float spinSpeed = 180f;
        [SerializeField] float magnetPullSpeed = 30f;

        Transform player;

        void OnEnable() => player = null;

        void Update()
        {
            transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);

            var pu = PowerUpManager.Instance;
            if (kind != PickupKind.Coin || pu == null || !pu.IsActive(PowerUpType.CoinMagnet)) return;

            if (!player)
            {
                var go = GameObject.FindWithTag("Player");
                if (!go) return;
                player = go.transform;
            }

            Vector3 to = player.position + Vector3.up - transform.position;
            if (to.sqrMagnitude < pu.magnetRadius * pu.magnetRadius)
                transform.position += to.normalized * (magnetPullSpeed * Time.deltaTime);
        }

        void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            if (kind == PickupKind.Coin) GameEvents.RaiseCoins(value);
            else GameEvents.RaiseGems(value);
            gameObject.SetActive(false); // spawner reclaims inactive objects
        }
    }
}
