using System;

namespace Strawhenge.Navigation.Unity.Destination.DestinationArgs
{
    public interface IDestinationArgsBuilder
    {
        DestinationArgs Build();

        IDestinationArgsBuilder WithSpeed(float speed);

        IDestinationArgsBuilder WithinDistance(float distance);

        // Ends an approximate trip as Inaccessible when there's no way all the way there, at the start or later on,
        // rather than going as near as it can. Exact trips always do.
        IDestinationArgsBuilder RequireCompletePath();

        IDestinationArgsBuilder Leisurely();
        
        IDestinationArgsBuilder Strafe();

        IDestinationArgsBuilder Callback(Action callback);

        IDestinationArgsBuilder Callback(Action<DestinationResult> callback);
    }
}