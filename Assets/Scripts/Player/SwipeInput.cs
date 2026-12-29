using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SkylineEscape
{
    public enum SwipeDir { Left, Right, Up, Down }

    /// <summary>
    /// Detects one swipe per touch. Fires as soon as the finger passes the threshold
    /// (responsive) and then locks until release (no multi-fire). Mouse and keyboard work in the editor.
    /// </summary>
    public class SwipeInput : MonoBehaviour
    {
        public event Action<SwipeDir> Swiped;

        [Tooltip("Swipe distance as a fraction of screen height.")]
        [SerializeField] float thresholdFraction = 0.05f;

        Vector2 start;
        bool tracking;

        void Update()
        {
            var p = Pointer.current;
            if (p != null)
            {
                if (p.press.wasPressedThisFrame) { start = p.position.ReadValue(); tracking = true; }
                else if (p.press.wasReleasedThisFrame) tracking = false;
                else if (tracking && p.press.isPressed) TryFire(p.position.ReadValue());
            }

            var k = Keyboard.current;
            if (k != null)
            {
                if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) Swiped?.Invoke(SwipeDir.Left);
                if (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) Swiped?.Invoke(SwipeDir.Right);
                if (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame) Swiped?.Invoke(SwipeDir.Up);
                if (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame) Swiped?.Invoke(SwipeDir.Down);
            }
        }

        void TryFire(Vector2 now)
        {
            Vector2 d = now - start;
            float min = Screen.height * thresholdFraction;
            if (d.magnitude < min) return;

            SwipeDir dir = Mathf.Abs(d.x) > Mathf.Abs(d.y)
                ? (d.x > 0 ? SwipeDir.Right : SwipeDir.Left)
                : (d.y > 0 ? SwipeDir.Up : SwipeDir.Down);

            tracking = false; // lock until the finger lifts
            Swiped?.Invoke(dir);
        }
    }
}
