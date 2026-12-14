namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Create
{
    // What a gait tree's child holds besides its clip and place, which updating the tree keeps.
    readonly struct GaitChildExtras
    {
        public static GaitChildExtras Default => new(cycleOffset: 0f, timeScale: 1f);

        public GaitChildExtras(float cycleOffset, float timeScale)
        {
            CycleOffset = cycleOffset;
            TimeScale = timeScale;
        }

        public float CycleOffset { get; }

        public float TimeScale { get; }

        public bool IsDefault => CycleOffset == 0f && TimeScale == 1f;
    }
}
