using System;

using Microsoft.Extensions.DependencyInjection;

using Scorpio.ObjectMapping.TestClasses;

using Shouldly;

using Xunit;

namespace Scorpio.ObjectMapping
{
    public sealed class ObjectMapperExtensionsTests : IDisposable
    {
        private readonly RecordingAutoObjectMappingProvider _autoProvider = new RecordingAutoObjectMappingProvider();
        private readonly ServiceProvider _rootProvider;
        private readonly IObjectMapper _mapper;

        public ObjectMapperExtensionsTests()
        {
            _rootProvider = new ServiceCollection().BuildServiceProvider();
            _mapper = new DefaultObjectMapper(_rootProvider, _autoProvider);
        }

        public void Dispose() => _rootProvider.Dispose();

        [Fact]
        public void Map_WithRuntimeTypes_ShouldInvokeCreatingOverloadAndReturnItsResult()
        {
            var source = new PlainSource { Value = "runtime" };
            var expected = new PlainDestination { Value = "mapped" };
            _autoProvider.NewResult = expected;

            var result = _mapper.Map(
                typeof(PlainSource),
                typeof(PlainDestination),
                source);

            result.ShouldBeSameAs(expected);
            _autoProvider.NewMapCallCount.ShouldBe(1);
            _autoProvider.NewSource.ShouldBeSameAs(source);
            _autoProvider.NewRequestTypes.ShouldBe((typeof(PlainSource), typeof(PlainDestination)));
            _autoProvider.ExistingMapCallCount.ShouldBe(0);
        }

        [Fact]
        public void Map_WithRuntimeTypes_ShouldInvokeExistingOverloadAndReturnItsResult()
        {
            var source = new PlainSource { Value = "runtime" };
            var destination = new PlainDestination { Value = "destination" };
            var expected = new PlainDestination { Value = "mapped" };
            _autoProvider.ExistingResult = expected;

            var result = _mapper.Map(
                typeof(PlainSource),
                typeof(PlainDestination),
                source,
                destination);

            result.ShouldBeSameAs(expected);
            _autoProvider.ExistingMapCallCount.ShouldBe(1);
            _autoProvider.ExistingSource.ShouldBeSameAs(source);
            _autoProvider.ExistingDestination.ShouldBeSameAs(destination);
            _autoProvider.ExistingRequestTypes.ShouldBe((typeof(PlainSource), typeof(PlainDestination)));
            _autoProvider.NewMapCallCount.ShouldBe(0);
        }

        [Fact]
        public void Map_WithRuntimeTypes_ShouldExposeMapToThroughCreatingContract()
        {
            var source = new MapToSource { Value = "runtime-MapTo" };

            var result = _mapper.Map(typeof(MapToSource), typeof(MapToDestination), source);

            result.ShouldBeOfType<MapToDestination>().Value.ShouldBe("runtime-MapTo");
            source.MapToNewCalls.ShouldBe(1);
            _autoProvider.NewMapCallCount.ShouldBe(0);
        }

        [Fact]
        public void Map_WithRuntimeTypes_ShouldExposeMapFromThroughExistingContract()
        {
            var source = new MapFromSource { Value = "runtime-MapFrom" };
            var destination = new MapFromDestinationWithDefaultConstructor();

            var result = _mapper.Map(
                typeof(MapFromSource),
                typeof(MapFromDestinationWithDefaultConstructor),
                source,
                destination);

            result.ShouldBeSameAs(destination);
            destination.Source.ShouldBeSameAs(source);
            destination.MapFromCalls.ShouldBe(1);
            _autoProvider.ExistingMapCallCount.ShouldBe(0);
        }
    }
}
