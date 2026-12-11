namespace Strawhenge.Navigation.Unity.Animation.ClipsSettings
{
    // Where Locomotion's walk and run cycle picks up after a pivot (0 to 1): the point in the cycle where the legs
    // are as the pivot's clip leaves them.
    public interface IPivotCycleOffset
    {
        // Null when no pivot asset is assigned; such entries are ignored.
        int? PivotId { get; }

        float CycleOffset { get; }
    }
}
