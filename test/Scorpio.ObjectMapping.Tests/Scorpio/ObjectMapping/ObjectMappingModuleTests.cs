using System;

using Microsoft.Extensions.DependencyInjection;

using Scorpio.ObjectMapping.TestClasses;

using Shouldly;

using Xunit;

namespace Scorpio.ObjectMapping
{
    public sealed class ObjectMappingModuleTests : ObjectMappingTestBase
    {
        [Fact]
        public void Module_ShouldExposeConventionalDefaultMapperAndDefaultProvider()
        {
            var mapper = RootProvider.GetRequiredService<IObjectMapper>();
            var provider = RootProvider.GetRequiredService<IAutoObjectMappingProvider>();

            mapper.ShouldBeOfType<DefaultObjectMapper>();
            provider.ShouldBeOfType<NotImplementedAutoObjectMappingProvider>();
            mapper.AutoObjectMappingProvider.ShouldBeSameAs(provider);
        }

        [Fact]
        public void Module_ShouldKeepDefaultMapperTransientAndDefaultProviderSingleton()
        {
            var mapper1 = RootProvider.GetRequiredService<IObjectMapper>();
            var mapper2 = RootProvider.GetRequiredService<IObjectMapper>();
            var provider1 = RootProvider.GetRequiredService<IAutoObjectMappingProvider>();
            var provider2 = RootProvider.GetRequiredService<IAutoObjectMappingProvider>();
            var contextMapper1 = RootProvider.GetRequiredService<IObjectMapper<ObjectMappingContext>>();
            var contextMapper2 = RootProvider.GetRequiredService<IObjectMapper<ObjectMappingContext>>();
            var contextProvider1 = RootProvider.GetRequiredService<IAutoObjectMappingProvider<ObjectMappingContext>>();
            var contextProvider2 = RootProvider.GetRequiredService<IAutoObjectMappingProvider<ObjectMappingContext>>();

            mapper1.ShouldNotBeSameAs(mapper2);
            provider1.ShouldBeSameAs(provider2);
            contextMapper1.ShouldNotBeSameAs(contextMapper2);
            contextProvider1.ShouldBeSameAs(contextProvider2);
        }

        [Fact]
        public void Module_ShouldResolveConventionallyRegisteredSpecificMapper()
        {
            var specificMapper = RootProvider.GetRequiredService<IObjectMapper<SpecificObjectMapperSource, SpecificObjectMapperDestination>>();
            var mapper = RootProvider.GetRequiredService<IObjectMapper>();
            var source = new SpecificObjectMapperSource { Value = "via-module" };

            specificMapper.ShouldBeOfType<SpecificObjectMapper>();
            var created = mapper.Map<SpecificObjectMapperSource, SpecificObjectMapperDestination>(source);
            var existing = new SpecificObjectMapperDestination { RoutedBy = "original" };
            var updated = mapper.Map(source, existing);

            created.Value.ShouldBe("via-module");
            created.RoutedBy.ShouldBe("specific-new");
            updated.ShouldBeSameAs(existing);
            updated.Value.ShouldBe("via-module");
            updated.RoutedBy.ShouldBe("specific-existing");
        }

        [Fact]
        public void Module_ShouldUseReplacedAutoProviderForRootDefaultMapper()
        {
            var autoProvider = new RecordingAutoObjectMappingProvider();
            var source = new PlainSource { Value = "source" };
            var expected = new PlainDestination { Value = "replacement" };
            autoProvider.NewResult = expected;
            using var harness = new ProviderOverrideHarness(autoProvider);
            var mapper = harness.Provider.GetRequiredService<IObjectMapper>();

            var result = mapper.Map<PlainSource, PlainDestination>(source);

            mapper.AutoObjectMappingProvider.ShouldBeSameAs(autoProvider);
            result.ShouldBeSameAs(expected);
            autoProvider.NewMapCallCount.ShouldBe(1);
            autoProvider.NewSource.ShouldBeSameAs(source);
        }

        private sealed class ProviderOverrideHarness : ObjectMappingTestBase
        {
            public ProviderOverrideHarness(IAutoObjectMappingProvider provider)
                : base(services => services.AddSingleton(provider))
            {
            }

            public IServiceProvider Provider => RootProvider;
        }
    }
}
