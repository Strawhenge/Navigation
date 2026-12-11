namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup
{
    // A state or state machine, with the index of the layer it's on.
    sealed class LayerItem<T>
    {
        public LayerItem(int layerIndex, T item)
        {
            LayerIndex = layerIndex;
            Item = item;
        }

        public int LayerIndex { get; }

        public T Item { get; }
    }
}
