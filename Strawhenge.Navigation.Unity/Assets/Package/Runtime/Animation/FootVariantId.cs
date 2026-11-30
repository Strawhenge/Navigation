namespace Strawhenge.Navigation.Unity
{
    // The ID of a pivot or jump animation, with the ID of its version for when the left foot is planted, if the
    // profile has one (such as a mirrored copy). Movement sources request both; MovementAnimationSyncScript plays the
    // one for the planted foot.
    public readonly struct FootVariantId
    {
        public FootVariantId(int id, int? leftFootPlantedId = null)
        {
            Id = id;
            LeftFootPlantedId = leftFootPlantedId;
        }

        // Plays when the right foot is planted, or for either foot when there's no left-foot version.
        public int Id { get; }

        public int? LeftFootPlantedId { get; }

        // The ID to play: the left-foot version when the left foot is known to be planted and there is one, else
        // Id. rightFootPlanted is null when the planted foot isn't known (no foot bones, or not decided yet).
        public int For(bool? rightFootPlanted) =>
            rightFootPlanted == false && LeftFootPlantedId is int leftFootPlantedId
                ? leftFootPlantedId
                : Id;

        // A profile's IDs: its asset's, and its left-foot asset's if set. Null without an asset. Not pivot?.Id: '?.'
        // skips Unity's null check, so a missing asset could count as assigned.
        internal static FootVariantId? From(PivotScriptableObject pivot, PivotScriptableObject leftFootPlanted) =>
            pivot != null
                ? new FootVariantId(pivot.Id, leftFootPlanted != null ? leftFootPlanted.Id : null)
                : null;

        internal static FootVariantId? From(JumpScriptableObject jump, JumpScriptableObject leftFootPlanted) =>
            jump != null
                ? new FootVariantId(jump.Id, leftFootPlanted != null ? leftFootPlanted.Id : null)
                : null;

        public override string ToString() =>
            LeftFootPlantedId is int leftFootPlantedId
                ? $"{Id} (left foot planted: {leftFootPlantedId})"
                : Id.ToString();
    }
}
