namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Add
{
    // How the add tools name each foot's version of a pivot or jump, and how the checker recognises them.
    static class FootVariantNames
    {
        public const string RightPlantedSuffix = " Right Planted";
        public const string LeftPlantedSuffix = " Left Planted";

        public static string RightPlanted(string name) => name + RightPlantedSuffix;

        public static string LeftPlanted(string name) => name + LeftPlantedSuffix;
    }
}
