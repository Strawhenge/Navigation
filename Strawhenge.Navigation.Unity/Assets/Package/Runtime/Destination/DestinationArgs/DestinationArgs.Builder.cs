using System;

namespace Strawhenge.Navigation.Unity.Destination.DestinationArgs
{
    public partial class DestinationArgs
    {
        class ArgsBuilder : IDestinationArgsBuilder
        {
            readonly DestinationTarget _target;
            readonly bool _exact;

            float? _distance;
            bool _completePath;
            bool _leisurely;
            bool _strafe;
            float _speed = 1;
            Action<DestinationResult> _callback = _ => { };

            public ArgsBuilder(DestinationTarget target, bool exact)
            {
                _target = target;
                _exact = exact;
            }

            public IDestinationArgsBuilder WithSpeed(float speed)
            {
                _speed = speed;
                return this;
            }

            public IDestinationArgsBuilder WithinDistance(float distance)
            {
                _distance = distance;
                return this;
            }

            public IDestinationArgsBuilder RequireCompletePath()
            {
                _completePath = true;
                return this;
            }

            public IDestinationArgsBuilder Leisurely()
            {
                _leisurely = true;
                return this;
            }

            public IDestinationArgsBuilder Strafe()
            {
                _strafe = true;
                return this;
            }

            public IDestinationArgsBuilder Callback(Action<DestinationResult> callback)
            {
                _callback = callback;
                return this;
            }

            public IDestinationArgsBuilder Callback(Action callback)
            {
                _callback = _ => callback();
                return this;
            }

            public DestinationArgs Build()
            {
                return new DestinationArgs
                {
                    Target = _target,
                    Speed = _speed,
                    LocationMustBeExact = _exact,
                    MustHaveCompletePath = _exact || _completePath,
                    Leisurely = _leisurely,
                    Strafe = _strafe,
                    TargetDistance = _distance,
                    Callback = _callback
                };
            }
        }
    }
}