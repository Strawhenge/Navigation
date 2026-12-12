namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Checks
{
    // The ID (and left-foot ID) a pivot, jump or landing profile plays, and where it's from.
    sealed class ProfileId
    {
        public ProfileId(string source, int id, int? leftFootPlantedId = null)
        {
            Source = source;
            Id = id;
            LeftFootPlantedId = leftFootPlantedId;
        }

        // For messages: the settings and the list the profile is in.
        public string Source { get; }

        public int Id { get; }

        public int? LeftFootPlantedId { get; }
    }
}
