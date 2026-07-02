using System.Collections;
using UnityEngine;

namespace Soapbox.Builder.Juice
{
    /// <summary>
    /// Timing helpers for UI juice. Scene loads freeze the game for several frames
    /// (asset IO, shader warm-up); any unscaled tween started inside that window gets
    /// fast-forwarded and looks like a teleport. Entrance animations should wait for
    /// <see cref="WaitForStableFrames"/> before playing.
    /// </summary>
    public static class UIJuiceTime
    {
        /// <summary>
        /// Waits until the engine has delivered <paramref name="calmFrames"/> consecutive
        /// smooth frames (delta below 1/20s), or until <paramref name="maxWait"/> seconds
        /// of real time have passed — so the animation always ends up playing.
        /// </summary>
        public static IEnumerator WaitForStableFrames(int calmFrames = 2, float maxWait = 1.5f)
        {
            float waited = 0f;
            int calm = 0;

            while (calm < calmFrames && waited < maxWait)
            {
                yield return null;
                // Cap each frame's contribution: a single multi-second freeze frame must
                // not burn the whole budget, or we time out DURING the freeze and the
                // tween gets fast-forwarded anyway (the "teleport" bug). This effectively
                // counts the budget in frames (~45) rather than raw seconds.
                waited += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
                calm = Time.unscaledDeltaTime < 1f / 20f ? calm + 1 : 0;
            }
        }
    }
}
