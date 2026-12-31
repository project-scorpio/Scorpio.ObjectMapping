using System;
using System.Runtime.CompilerServices;

using Microsoft.Extensions.DependencyInjection;

using Scorpio.ObjectMapping.TestClasses;

using Shouldly;

using Xunit;

namespace Scorpio.ObjectMapping
{
    public sealed class DefaultObjectMapperTests : IDisposable
    {
        private readonly RecordingAutoObjectMappingProvider _autoProvider = new RecordingAutoObjectMappingProvider();
        private readonly ServiceProvider _rootProvider;
        private readonly DefaultObjectMapper _mapper;

        public DefaultObjectMapperTests()
        {
            _rootProvider = new ServiceCollection().BuildServiceProvider();
            _mapper = new DefaultObjectMapper(_rootProvider, _autoProvider);
        }

        public void Dispose() => _rootProvider.Dispose();

        [Fact]
        public void AutoObjectMappingProvider_ShouldExposeInjectedProvider()
        {
            _mapper.AutoObjectMappingProvider.ShouldBeSameAs(_autoProvider);
        }

        [Fact]
        public void Map_ShouldReturnDefaultWithoutCallingProvider_WhenSourceIsNull()
        {
            _mapper.Map<PlainSource, PlainDestination>(null).ShouldBeNull();
            _mapper.Map<MapFromSource, MapFromDestinationWithDefaultConstructor>(
                null, new MapFromDestinationWithDefaultConstructor()).ShouldBeNull();

            _autoProvider.NewMapCallCount.ShouldBe(0);
            _autoProvider.ExistingMapCallCount.ShouldBe(0);
        }

        [Fact]
        public void Map_ShouldDelegateNewPlainObjectToAutoProvider()
        {
            var source = new PlainSource { Value = "source" };
            var expected = new PlainDestination { Value = "auto" };
            _autoProvider.NewResult = expected;

            var result = _mapper.Map<PlainSource, PlainDestination>(source);

            result.ShouldBeSameAs(expected);
            _autoProvider.NewMapCallCount.ShouldBe(1);
            _autoProvider.NewSource.ShouldBeSameAs(source);
            _autoProvider.NewRequestTypes.ShouldBe((typeof(PlainSource), typeof(PlainDestination)));
            _autoProvider.ExistingMapCallCount.ShouldBe(0);
        }

        [Fact]
        public void Map_ShouldDelegateExistingPlainObjectToAutoProvider()
        {
            var source = new PlainSource { Value = "source" };
            var destination = new PlainDestination { Value = "original" };
            var expected = new PlainDestination { Value = "auto" };
            _autoProvider.ExistingResult = expected;

            var result = _mapper.Map(source, destination);

            result.ShouldBeSameAs(expected);
            _autoProvider.ExistingMapCallCount.ShouldBe(1);
            _autoProvider.ExistingSource.ShouldBeSameAs(source);
            _autoProvider.ExistingDestination.ShouldBeSameAs(destination);
            _autoProvider.ExistingRequestTypes.ShouldBe((typeof(PlainSource), typeof(PlainDestination)));
            _autoProvider.NewMapCallCount.ShouldBe(0);
        }

        [Fact]
        public void Map_ShouldCreateUsingMapTo_AndPreferItOverDestinationMapFrom()
        {
            var source = new MapToSource { Value = "source" };

            var result = _mapper.Map<MapToSource, MapToDestination>(source);

            result.Value.ShouldBe("source");
            result.RoutedBy.ShouldBe("MapTo()");
            result.MapFromCalls.ShouldBe(0);
            source.MapToNewCalls.ShouldBe(1);
            source.MapToExistingCalls.ShouldBe(0);
            _autoProvider.NewMapCallCount.ShouldBe(0);
        }

        [Fact]
        public void Map_ShouldPopulateExistingDestinationUsingMapTo_AndPreferItOverDestinationMapFrom()
        {
            var source = new MapToSource { Value = "source" };
            var destination = new MapToDestination { RoutedBy = "original" };

            var result = _mapper.Map(source, destination);

            result.ShouldBeSameAs(destination);
            result.Value.ShouldBe("source");
            result.RoutedBy.ShouldBe("MapTo(existing)");
            result.MapFromCalls.ShouldBe(0);
            source.MapToExistingCalls.ShouldBe(1);
            _autoProvider.ExistingMapCallCount.ShouldBe(0);
        }

        [Fact]
        public void Map_ShouldCreateUsingSingleSourceConstructorCandidate()
        {
            var source = new MapFromSource { Value = "constructor" };

            var result = _mapper.Map<MapFromSource, MapFromDestinationWithSourceConstructor>(source);

            result.Source.ShouldBeSameAs(source);
            result.UsedSourceConstructor.ShouldBeTrue();
            result.MapFromCalls.ShouldBe(0);
            _autoProvider.NewMapCallCount.ShouldBe(0);
        }

        [Fact]
        public void Map_ShouldRecognizeConstructorWhoseParameterAcceptsDerivedSource()
        {
            var source = new DerivedMapFromSource { Value = "derived" };

            var result = _mapper.Map<DerivedMapFromSource, MapFromDestinationWithBaseSourceConstructor>(source);

            result.Source.ShouldBeSameAs(source);
            _autoProvider.NewMapCallCount.ShouldBe(0);
        }

        [Fact]
        public void Map_ShouldCreateThenCallMapFrom_WhenNoSourceConstructorExists()
        {
            var source = new MapFromSource { Value = "MapFrom" };

            var result = _mapper.Map<MapFromSource, MapFromDestinationWithDefaultConstructor>(source);

            result.Source.ShouldBeSameAs(source);
            result.MapFromCalls.ShouldBe(1);
            _autoProvider.NewMapCallCount.ShouldBe(0);
        }

        [Fact]
        public void Map_ShouldIgnoreUnrelatedConstructors_AndUseDefaultConstructorWithMapFrom()
        {
            var source = new MapFromSource { Value = "MapFrom" };

            var result = _mapper.Map<MapFromSource, MapFromDestinationWithUnrelatedConstructor>(source);

            result.Source.ShouldBeSameAs(source);
            result.ConstructorValue.ShouldBeNull();
            result.MapFromCalls.ShouldBe(1);
            _autoProvider.NewMapCallCount.ShouldBe(0);
        }

        [Fact]
        public void Map_ShouldUseDefaultConstructorWithMapFrom_WhenSeveralConstructorsAcceptSource()
        {
            var source = new MapFromSource { Value = "MapFrom" };

            var result = _mapper.Map<MapFromSource, MapFromDestinationWithMultipleCompatibleConstructors>(source);

            result.SelectedConstructor.ShouldBe("default");
            result.MapFromCalls.ShouldBe(1);
            _autoProvider.NewMapCallCount.ShouldBe(0);
        }

        [Fact]
        public void Map_ShouldFallBackToAutoProvider_WhenDestinationConstructorThrows()
        {
            var source = new MapFromSource();
            var expected = (MapFromDestinationWithThrowingConstructor)
                RuntimeHelpers.GetUninitializedObject(typeof(MapFromDestinationWithThrowingConstructor));
            _autoProvider.NewResult = expected;

            var result = _mapper.Map<MapFromSource, MapFromDestinationWithThrowingConstructor>(source);

            result.ShouldBeSameAs(expected);
            _autoProvider.NewMapCallCount.ShouldBe(1);
            _autoProvider.NewSource.ShouldBeSameAs(source);
            _autoProvider.NewRequestTypes.ShouldBe((typeof(MapFromSource), typeof(MapFromDestinationWithThrowingConstructor)));
        }

        [Fact]
        public void Map_ShouldFallBackToAutoProvider_WhenMapFromThrows()
        {
            var source = new MapFromSource();
            var expected = new MapFromDestinationThatThrows();
            _autoProvider.NewResult = expected;

            var result = _mapper.Map<MapFromSource, MapFromDestinationThatThrows>(source);

            result.ShouldBeSameAs(expected);
            _autoProvider.NewMapCallCount.ShouldBe(1);
            _autoProvider.NewSource.ShouldBeSameAs(source);
        }

        [Fact]
        public void Map_ShouldFallBackToAutoProvider_WhenNoUsableConstructorExists()
        {
            var source = new MapFromSource();
            var expected = new MapFromDestinationWithoutUsableConstructor("expected");
            _autoProvider.NewResult = expected;

            var result = _mapper.Map<MapFromSource, MapFromDestinationWithoutUsableConstructor>(source);

            result.ShouldBeSameAs(expected);
            _autoProvider.NewMapCallCount.ShouldBe(1);
            _autoProvider.NewSource.ShouldBeSameAs(source);
        }

        [Fact]
        public void Map_ShouldPropagateAutoProviderException_WhenConventionMappingFailed()
        {
            var source = new MapFromSource();
            var expected = new InvalidOperationException("Auto mapper failed.");
            _autoProvider.NewException = expected;

            var actual = Should.Throw<InvalidOperationException>(
                () => _mapper.Map<MapFromSource, MapFromDestinationThatThrows>(source));

            actual.ShouldBeSameAs(expected);
            _autoProvider.NewMapCallCount.ShouldBe(1);
        }

        [Fact]
        public void Map_ShouldPopulateExistingDestinationUsingMapFrom()
        {
            var source = new MapFromSource { Value = "source" };
            var destination = new MapFromDestinationWithDefaultConstructor();

            var result = _mapper.Map(source, destination);

            result.ShouldBeSameAs(destination);
            result.Source.ShouldBeSameAs(source);
            result.MapFromCalls.ShouldBe(1);
            _autoProvider.ExistingMapCallCount.ShouldBe(0);
        }

        [Fact]
        public void Map_ShouldPropagateMapFromException_WhenUpdatingExistingDestination()
        {
            var destination = new MapFromDestinationThatThrows();

            var exception = Should.Throw<InvalidOperationException>(
                () => _mapper.Map(new MapFromSource(), destination));

            exception.Message.ShouldBe("MapFrom failed.");
            _autoProvider.ExistingMapCallCount.ShouldBe(0);
        }

        [Fact]
        public void Map_ShouldPropagateAutoProviderException_WhenUpdatingExistingPlainObject()
        {
            var source = new PlainSource();
            var destination = new PlainDestination();
            var expected = new InvalidOperationException("Auto mapper failed.");
            _autoProvider.ExistingException = expected;

            var actual = Should.Throw<InvalidOperationException>(
                () => _mapper.Map(source, destination));

            actual.ShouldBeSameAs(expected);
            _autoProvider.ExistingMapCallCount.ShouldBe(1);
        }

        [Fact]
        public void Map_ShouldDelegateNewObjectToSpecificMapperResolvedFromScope()
        {
            var services = new ServiceCollection()
                .AddTransient<IObjectMapper<SpecificObjectMapperSource, SpecificObjectMapperDestination>, SpecificObjectMapper>()
                .BuildServiceProvider();
            try
            {
                var mapper = new DefaultObjectMapper(services, _autoProvider);
                var source = new SpecificObjectMapperSource { Value = "specific" };

                var result = mapper.Map<SpecificObjectMapperSource, SpecificObjectMapperDestination>(source);

                result.Value.ShouldBe("specific");
                result.RoutedBy.ShouldBe("specific-new");
                _autoProvider.NewMapCallCount.ShouldBe(0);
            }
            finally
            {
                services.Dispose();
            }
        }

        [Fact]
        public void Map_ShouldDelegateExistingObjectToSpecificMapperResolvedFromScope()
        {
            var services = new ServiceCollection()
                .AddTransient<IObjectMapper<SpecificObjectMapperSource, SpecificObjectMapperDestination>, SpecificObjectMapper>()
                .BuildServiceProvider();
            try
            {
                var mapper = new DefaultObjectMapper(services, _autoProvider);
                var source = new SpecificObjectMapperSource { Value = "specific" };
                var destination = new SpecificObjectMapperDestination { RoutedBy = "original" };

                var result = mapper.Map(source, destination);

                result.ShouldBeSameAs(destination);
                result.Value.ShouldBe("specific");
                result.RoutedBy.ShouldBe("specific-existing");
                _autoProvider.ExistingMapCallCount.ShouldBe(0);
            }
            finally
            {
                services.Dispose();
            }
        }
    }
}
