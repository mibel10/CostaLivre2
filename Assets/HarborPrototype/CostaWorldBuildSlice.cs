using UnityEngine;

namespace CostaLivre
{
    // Cooperative time-slicing at safe boundaries between building groups.
    // Unity object creation remains on the main thread.
    internal sealed class CostaWorldBuildSlice
    {
        private readonly double budgetSeconds;
        private double deadline;

        internal CostaWorldBuildSlice(bool lean)
        {
            budgetSeconds = lean ? .0030 : .0045;
            BeginFrame();
        }

        internal bool Exhausted => Time.realtimeSinceStartupAsDouble >= deadline;
        internal void BeginFrame() => deadline = Time.realtimeSinceStartupAsDouble + budgetSeconds;
    }
}
