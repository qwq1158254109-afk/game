using UnityEngine;

namespace StudentGrowth
{
    // The two NPCs reuse the project's owned character sheet, not new copies of its pixels.
    public sealed class SummerWorldArt : ScriptableObject
    {
        public Texture2D people;
        // The exact game sprite used by Player_Idle_Down64, not the HUD portrait.
        public Sprite frontIdle;
    }
}
