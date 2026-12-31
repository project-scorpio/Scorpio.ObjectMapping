using System;

namespace Scorpio.ObjectMapping.TestClasses
{
    public class RecordingAutoObjectMappingProvider : IAutoObjectMappingProvider
    {
        public int NewMapCallCount { get; private set; }

        public int ExistingMapCallCount { get; private set; }

        public object NewSource { get; private set; }

        public object ExistingSource { get; private set; }

        public object ExistingDestination { get; private set; }

        public (Type Source, Type Destination) NewRequestTypes { get; private set; }

        public (Type Source, Type Destination) ExistingRequestTypes { get; private set; }

        public object NewResult { get; set; }

        public object ExistingResult { get; set; }

        public Exception NewException { get; set; }

        public Exception ExistingException { get; set; }

        public TDestination Map<TSource, TDestination>(object source)
        {
            NewMapCallCount++;
            NewSource = source;
            NewRequestTypes = (typeof(TSource), typeof(TDestination));
            if (NewException is not null)
            {
                throw NewException;
            }

            return (TDestination)NewResult;
        }

        public TDestination Map<TSource, TDestination>(TSource source, TDestination destination)
        {
            ExistingMapCallCount++;
            ExistingSource = source;
            ExistingDestination = destination;
            ExistingRequestTypes = (typeof(TSource), typeof(TDestination));
            if (ExistingException is not null)
            {
                throw ExistingException;
            }

            return (TDestination)ExistingResult;
        }
    }

    public sealed class RecordingAutoObjectMappingProvider<TContext> : RecordingAutoObjectMappingProvider, IAutoObjectMappingProvider<TContext>
    {
    }
}
