using UnityEngine;

namespace SkylineEscape
{
    /// <summary>Third-person chase camera with lane-follow smoothing, jump bob, speed FOV and crash shake.</summary>
    public class FollowCamera : MonoBehaviour
    {
        [SerializeField] Transform target;
        [SerializeField] Vector3 offset = new Vector3(0f, 4.2f, -7f);
        [SerializeField] float lookAhead = 6f;
        [SerializeField] float followSharpness = 8f;
        [Range(0f, 1f)] [SerializeField] float lateralFollow = 0.6f;
        [Range(0f, 1f)] [SerializeField] float verticalFollow = 0.35f;
        [SerializeField] float baseFov = 60f;
        [SerializeField] float maxFovBoost = 12f;

        Camera cam;
        float shakeTime;

        void Awake() => cam = GetComponent<Camera>();
        void OnEnable() => GameEvents.PlayerCrashed += OnCrash;
        void OnDisable() => GameEvents.PlayerCrashed -= OnCrash;
        void OnCrash() => shakeTime = 0.35f;

        void LateUpdate()
        {
            if (!target) return;

            Vector3 t = target.position;
            Vector3 desired = new Vector3(
                t.x * lateralFollow + offset.x,
                offset.y + t.y * verticalFollow,
                t.z + offset.z);

            transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-followSharpness * Time.deltaTime));

            if (shakeTime > 0f)
            {
                shakeTime -= Time.deltaTime;
                transform.position += Random.insideUnitSphere * (shakeTime * 0.6f);
            }

            transform.LookAt(new Vector3(t.x * 0.8f, 1.2f + t.y * 0.5f, t.z + lookAhead));

            if (cam && GameManager.Instance != null && GameManager.Instance.Level != null)
            {
                var lv = GameManager.Instance.Level;
                float k = Mathf.InverseLerp(lv.baseSpeed, lv.maxSpeed * 1.5f, GameManager.Instance.EffectiveSpeed);
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, baseFov + maxFovBoost * k, Time.deltaTime * 3f);
            }
        }
    }
}
