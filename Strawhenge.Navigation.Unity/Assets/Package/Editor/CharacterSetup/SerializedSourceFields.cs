namespace Strawhenge.Navigation.Unity.Editor
{
    // The fields inside Common's SerializedSource<,,>, which keeps their names internal (SerializedPropertyName and
    // the rest). For setting a settings asset through a SerializedProperty.
    static class SerializedSourceFields
    {
        public const string ScriptableObject = "_scriptableObject";
        public const string Type = "_type";

        // SerializedSourceType's values.
        public const int NoneType = 0;
        public const int ScriptableObjectType = 2;
    }
}
