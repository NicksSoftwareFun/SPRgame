using UnityEngine;

namespace SPR.Game
{
    public enum DialKind { Elevation, Windage, Parallax, Magnification }

    /// <summary>Marks a scope part the player can look at and adjust with the scroll wheel.</summary>
    public class Dial : MonoBehaviour
    {
        public DialKind Kind;
        public Rifle Rifle;
    }
}
