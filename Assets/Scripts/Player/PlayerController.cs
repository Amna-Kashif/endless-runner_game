using UnityEngine;

namespace SkylineEscape
{
    /// <summary>
    /// Three-lane runner. Moves along +Z, lane-switches smoothly, jumps and slides.
    /// Collision is physics-based: the capsule shrinks while sliding so "high" obstacles
    /// pass over it, and low obstacles are cleared by jump height. Character visuals/animation
    /// live on a child so any character prefab works with this controller.
    /// Needs: kinematic Rigidbody + CapsuleCollider on this object, tag "Player".
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Lanes")]
        public float laneWidth = 2.5f;
        public float laneSwitchSpeed = 18f;

        [Header("Jump / Slide")]
        public float jumpHeight = 2.2f;
        public float jumpDuration = 0.65f;
        public float slideDuration = 0.8f;
        public float slideColliderHeight = 0.8f;

        [Header("Refs")]
        [SerializeField] SwipeInput input;
        [SerializeField] Animator animator;   // optional; params: Jump, Slide, Crash (triggers), Speed (float)

        public bool Invulnerable { get; set; }   // Hoverboard / post-shield grace

        int lane;                 // -1, 0, 1
        float jumpT = -1f;        // 0..1 while airborne, -1 when grounded
        float slideTimer;
        bool dead;
        float invulnTimer;

        CapsuleCollider col;
        float standHeight;
        Vector3 standCenter;

        static readonly int HashJump = Animator.StringToHash("Jump");
        static readonly int HashSlide = Animator.StringToHash("Slide");
        static readonly int HashCrash = Animator.StringToHash("Crash");
        static readonly int HashSpeed = Animator.StringToHash("Speed");

        public bool IsJumping => jumpT >= 0f;
        public bool IsSliding => slideTimer > 0f;

        void Awake()
        {
            col = GetComponent<CapsuleCollider>();
            col.isTrigger = true;
            standHeight = col.height;
            standCenter = col.center;
            var rb = GetComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            if (!input) input = FindFirstObjectByType<SwipeInput>();
        }

        void OnEnable() { if (input) input.Swiped += OnSwipe; }
        void OnDisable() { if (input) input.Swiped -= OnSwipe; }

        void OnSwipe(SwipeDir dir)
        {
            var gm = GameManager.Instance;
            if (dead || gm == null || gm.State != GameState.Running) return;

            switch (dir)
            {
                case SwipeDir.Left: if (lane > -1) { lane--; GameEvents.RaiseLane(); } break;
                case SwipeDir.Right: if (lane < 1) { lane++; GameEvents.RaiseLane(); } break;
                case SwipeDir.Up: Jump(); break;
                case SwipeDir.Down: Slide(); break;
            }
        }

        void Jump()
        {
            if (IsJumping) return;
            EndSlide();
            jumpT = 0f;
            if (animator) animator.SetTrigger(HashJump);
            GameEvents.RaiseJump();
        }

        void Slide()
        {
            if (IsJumping) { jumpT = Mathf.Max(jumpT, 0.5f); } // fast-fall to slide, like genre standard
            slideTimer = slideDuration;
            col.height = slideColliderHeight;
            col.center = new Vector3(standCenter.x, slideColliderHeight * 0.5f, standCenter.z);
            if (animator) animator.SetTrigger(HashSlide);
            GameEvents.RaiseSlide();
        }

        void EndSlide()
        {
            slideTimer = 0f;
            col.height = standHeight;
            col.center = standCenter;
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (dead || gm == null || gm.State != GameState.Running) return;

            float dt = Time.deltaTime;
            Vector3 p = transform.position;

            p.z += gm.EffectiveSpeed * dt;
            p.x = Mathf.MoveTowards(p.x, lane * laneWidth, laneSwitchSpeed * dt);

            if (IsJumping)
            {
                jumpT += dt / jumpDuration;
                if (jumpT >= 1f) { jumpT = -1f; p.y = 0f; }
                else p.y = 4f * jumpHeight * jumpT * (1f - jumpT); // parabola, peak = jumpHeight
            }

            if (slideTimer > 0f)
            {
                slideTimer -= dt;
                if (slideTimer <= 0f) EndSlide();
            }

            if (invulnTimer > 0f) invulnTimer -= dt;

            transform.position = p;
            if (animator) animator.SetFloat(HashSpeed, gm.EffectiveSpeed);
        }

        void OnTriggerEnter(Collider other)
        {
            if (dead) return;
            if (other.TryGetComponent(out Obstacle _)) Hit();
        }

        void Hit()
        {
            if (Invulnerable || invulnTimer > 0f) return;

            var pu = PowerUpManager.Instance;
            if (pu != null && pu.ConsumeShield())
            {
                invulnTimer = 1.2f; // grace so we don't pop through a train and die on the next frame
                GameEvents.RaiseShieldBroken();
                return;
            }

            dead = true;
            if (animator) animator.SetTrigger(HashCrash);
            GameEvents.RaiseCrash();
        }
    }
}
