using System.Collections.Generic;
using UnityEditor.Animations;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Editor.Tools.AnimatorSetup.Create
{
    // The extras (GaitChildExtras) of a gait tree's children, for building it again: a child in the same place
    // (threshold, or position) with the same clip keeps them, whichever of a split Strafing tree's trees it was in.
    // A child given another clip starts from the defaults, and if the old one had extras, that's noted once.
    sealed class GaitChildCarryOver
    {
        const float PositionPrecision = 1000f;

        readonly Dictionary<(Vector2Int place, Motion motion), GaitChildExtras> _extras = new();
        readonly Dictionary<Vector2Int, (Motion motion, GaitChildExtras extras)> _anyAtPlace = new();
        readonly List<string> _notes = new();
        readonly HashSet<(Vector2Int place, Motion motion)> _noted = new();

        public static GaitChildCarryOver None => new();

        // From a tree's children, nested trees included. A 1D tree's threshold is its place.
        public static GaitChildCarryOver From(Motion motion)
        {
            var carryOver = new GaitChildCarryOver();
            carryOver.Add(motion);
            return carryOver;
        }

        public IReadOnlyList<string> Notes => _notes;

        // The extras for a child at this place and with this motion. description names the place, for the note.
        public GaitChildExtras For(Vector2 place, Motion motion, string description)
        {
            var key = Key(place);

            if (_extras.TryGetValue((key, motion), out var extras))
                return extras;

            if (_anyAtPlace.TryGetValue(key, out var old) && !old.extras.IsDefault && _noted.Add((key, motion)))
            {
                _notes.Add(
                    $"{description} plays '{NameOf(motion)}' in place of '{NameOf(old.motion)}', so its cycle " +
                    $"offset ({old.extras.CycleOffset}) and time scale ({old.extras.TimeScale}) start again from " +
                    "0 and 1. Set them for the new clip.");
            }

            return GaitChildExtras.Default;
        }

        void Add(Motion motion)
        {
            if (motion is not BlendTree tree)
                return;

            var is1D = tree.blendType == BlendTreeType.Simple1D;

            foreach (var child in tree.children)
            {
                if (child.motion is BlendTree)
                {
                    Add(child.motion);
                    continue;
                }

                var key = Key(is1D ? new Vector2(child.threshold, 0f) : child.position);
                var extras = new GaitChildExtras(child.cycleOffset, child.timeScale);

                _extras.TryAdd((key, child.motion), extras);
                _anyAtPlace.TryAdd(key, (child.motion, extras));
            }
        }

        static Vector2Int Key(Vector2 place) =>
            new(Mathf.RoundToInt(place.x * PositionPrecision), Mathf.RoundToInt(place.y * PositionPrecision));

        static string NameOf(Motion motion) => motion != null ? motion.name : "nothing";
    }
}
