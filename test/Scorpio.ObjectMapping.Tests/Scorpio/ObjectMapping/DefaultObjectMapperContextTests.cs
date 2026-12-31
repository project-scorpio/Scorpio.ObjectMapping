using System;

using Microsoft.Extensions.DependencyInjection;

using Scorpio.ObjectMapping.TestClasses;

using Shouldly;

using Xunit;

namespace Scorpio.ObjectMapping
{
    public sealed class DefaultObjectMapperContextTests : ObjectMappingTestBase
    {
        [Fact]
        public void ContextMapper_ShouldUseItsContextProviderForNewObjects()
        {
            var provider = new RecordingAutoObjectMappingProvider<ObjectMappingContext>();
            var source = new PlainSource { Value = "source" };
            var expected = new PlainDestination { Value = "context" };
            provider.NewResult = expected;
            var mapper = new DefaultObjectMapper<ObjectMappingContext>(RootProvider, provider);

            var result = mapper.Map<PlainSource, PlainDestination>(source);

            mapper.AutoObjectMappingProvider.ShouldBeSameAs(provider);
            result.ShouldBeSameAs(expected);
            provider.NewMapCallCount.ShouldBe(1);
            provider.NewSource.ShouldBeSameAs(source);
            provider.NewRequestTypes.ShouldBe((typeof(PlainSource), typeof(PlainDestination)));
        }

        [Fact]
        public void ContextMapper_ShouldUseItsContextProviderForExistingObjects()
        {
            var provider = new RecordingAutoObjectMappingProvider<ObjectMappingContext>();
            var source = new PlainSource { Value = "source" };
            var destination = new PlainDestination { Value = "destination" };
            var expected = new PlainDestination { Value = "context" };
            provider.ExistingResult = expected;
            var mapper = new DefaultObjectMapper<ObjectMappingContext>(RootProvider, provider);

            var result = mapper.Map(source, destination);

            result.ShouldBeSameAs(expected);
            provider.ExistingMapCallCount.ShouldBe(1);
            provider.ExistingSource.ShouldBeSameAs(source);
            provider.ExistingDestination.ShouldBeSameAs(destination);
            provider.ExistingRequestTypes.ShouldBe((typeof(PlainSource), typeof(PlainDestination)));
        }

        [Fact]
        public void Module_ShouldResolveContextMapperWithItsNotImplementedProvider()
        {
            var mapper = RootProvider.GetRequiredService<IObjectMapper<ObjectMappingContext>>();
            var provider = RootProvider.GetRequiredService<IAutoObjectMappingProvider<ObjectMappingContext>>();

            mapper.ShouldBeOfType<DefaultObjectMapper<ObjectMappingContext>>();
            provider.ShouldBeOfType<NotImplementedAutoObjectMappingProvider<ObjectMappingContext>>();
            mapper.AutoObjectMappingProvider.ShouldBeSameAs(provider);
        }

        [Fact]
        public void ContextMapper_ShouldReportDestinationForNewObjectWhenNoAutoProviderIsConfigured()
        {
            var mapper = RootProvider.GetRequiredService<IObjectMapper<ObjectMappingContext>>();

            var exception = Should.Throw<NotImplementedException>(
                () => mapper.Map<PlainSource, PlainDestination>(new PlainSource { Value = "source" }));

            exception.Message.ShouldBe(
                $"Can not map from given object ({typeof(PlainSource)}) to {typeof(PlainDestination).AssemblyQualifiedName}.");
        }

        [Fact]
        public void ContextMapper_ShouldReportTypesWhenNoAutoProviderIsConfigured()
        {
            var mapper = RootProvider.GetRequiredService<IObjectMapper<ObjectMappingContext>>();

            var exception = Should.Throw<NotImplementedException>(
                () => mapper.Map(
                    new PlainSource { Value = "source" },
                    new PlainDestination { Value = "destination" }));

            exception.Message.ShouldBe(
                $"Can not map from {typeof(PlainSource).AssemblyQualifiedName} to {typeof(PlainDestination).AssemblyQualifiedName}.");
        }
    }
}
