using UnityEngine;
using PVVT.Core;

namespace PVVT.Environment
{
    /// <summary>
    /// Marks a drivable terrain/road collider with physical surface properties for HU-07.
    /// </summary>
    public sealed class SurfaceZone : MonoBehaviour
    {
        public SurfaceType Surface = SurfaceType.Asphalt;
        public float GripMultiplier = 1.0f;
        public float RollingDragMultiplier = 1.0f;
        public float BumpIntensity = 0.0f;

        public void Configure(SurfaceType surface, float grip, float rollingDrag, float bumpIntensity)
        {
            Surface = surface;
            GripMultiplier = grip;
            RollingDragMultiplier = rollingDrag;
            BumpIntensity = bumpIntensity;
        }
    }
}
