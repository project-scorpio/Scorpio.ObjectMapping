using System;

using Scorpio.ObjectMapping.TestClasses;

using Shouldly;

using Xunit;

namespace Scorpio.ObjectMapping
{
    public sealed class ObjectMappingRegistrationTests
    {
        [Fact]
        public void ServiceSelector_ShouldReturnImplementedMapperContractsOnly()
        {
            var selected = ObjectMappingServiceSelector.Instance.Select(typeof(SpecificObjectMapper));

            selected.ShouldBe(new[] { typeof(IObjectMapper<SpecificObjectMapperSource, SpecificObjectMapperDestination>) });
            ObjectMappingServiceSelector.Instance.Select(typeof(PlainSource)).ShouldBeEmpty();
        }

        [Fact]
        public void NotImplementedProvider_ShouldDescribeNewObjectRequest()
        {
            var provider = new NotImplementedAutoObjectMappingProvider<ObjectMappingContext>();
            var source = new PlainSource { Value = "sample" };

            var exception = Should.Throw<NotImplementedException>(
                () => provider.Map<PlainSource, PlainDestination>(source));

            exception.Message.ShouldBe(
                $"Can not map from given object ({source}) to {typeof(PlainDestination).AssemblyQualifiedName}.");
        }

        [Fact]
        public void NotImplementedProvider_ShouldDescribeExistingObjectRequest()
        {
            var provider = new NotImplementedAutoObjectMappingProvider<ObjectMappingContext>();

            var exception = Should.Throw<NotImplementedException>(
                () => provider.Map(new PlainSource(), new PlainDestination()));

            exception.Message.ShouldBe(
                $"Can not map from {typeof(PlainSource).AssemblyQualifiedName} to {typeof(PlainDestination).AssemblyQualifiedName}.");
        }
    }
}
