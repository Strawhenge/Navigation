namespace Strawhenge.Navigation.Unity.Locomotion.Settings
{
    // Why settings can't use the profile: false if they can (see ProfileSources.Filter).
    delegate bool ProfileProblemFinder<in T>(T profile, out string problem);
}
