using System;
using UnityEngine;

namespace Strawhenge.Navigation.Unity.Destination.DestinationArgs
{
    public partial class DestinationArgs
    {
        public static IDestinationArgsBuilder GoToExactly(Vector3 location) =>
            new ArgsBuilder(DestinationTarget.At(location), true);

        public static IDestinationArgsBuilder GoToApproximately(Vector3 location) =>
            new ArgsBuilder(DestinationTarget.At(location), false);

        // To a transform: goes to wherever it is, following it while it moves, and ends once it gets there (see
        // WithinDistance), or as TargetLost if it's destroyed on the way. Exactly ends as Inaccessible as soon as
        // there's no way all the way there; approximately goes as near as it can.
        public static IDestinationArgsBuilder GoToExactly(Transform target) =>
            new ArgsBuilder(DestinationTarget.At(target), true);

        public static IDestinationArgsBuilder GoToApproximately(Transform target) =>
            new ArgsBuilder(DestinationTarget.At(target), false);

        // As for a transform, for any moving point. Read every update, so it mustn't allocate, or throw. Null once
        // there's no target, which ends the trip as TargetLost.
        public static IDestinationArgsBuilder GoToExactly(Func<Vector3?> target) =>
            new ArgsBuilder(DestinationTarget.At(target), true);

        public static IDestinationArgsBuilder GoToApproximately(Func<Vector3?> target) =>
            new ArgsBuilder(DestinationTarget.At(target), false);

        internal DestinationArgs(
            Vector3 location,
            float speed,
            bool locationMustBeExact,
            bool leisurely,
            bool strafe,
            Action<DestinationResult> callback)
        {
            Target = DestinationTarget.At(location);
            Speed = speed;
            LocationMustBeExact = locationMustBeExact;
            Leisurely = leisurely;
            Strafe = strafe;
            Callback = callback;
        }

        DestinationArgs()
        {
        }

        internal DestinationTarget Target { get; private set; }

        internal float Speed { get; private set; }

        internal float? TargetDistance { get; private set; }

        internal bool LocationMustBeExact { get; private set; }

        internal bool Leisurely { get; private set; }
        
        internal bool Strafe { get; private set; }

        internal Action<DestinationResult> Callback { get; private set; }
    }
}