using UnityEngine;
using UnityEngine.InputSystem;

namespace SkylineEscape
{
    /// <summary>
    /// Keyboard shortcuts for editor/desktop testing. Touch controls are untouched (see SwipeInput).
    /// R = restart, P or Esc = pause/resume, N = next level (after completing one),
    /// Enter = restart after game over.
    /// </summary>
    public class RunShortcuts : MonoBehaviour
    {
        void Update()
        {
            var k = Keyboard.current;
            var gm = GameManager.Instance;
            if (k == null || gm == null) return;

            if (k.rKey.wasPressedThisFrame) gm.Replay();

            if (k.pKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame)
            {
                if (gm.State == GameState.Running) gm.Pause();
                else if (gm.State == GameState.Paused) gm.Resume();
            }

            bool enter = k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame;
            if (enter && gm.State == GameState.GameOver) gm.Replay();
            if ((k.nKey.wasPressedThisFrame || enter) && gm.State == GameState.LevelComplete) gm.NextLevel();
        }
    }
}
