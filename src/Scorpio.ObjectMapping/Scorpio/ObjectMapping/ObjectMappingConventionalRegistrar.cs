using System.Reflection;

using Scorpio.Conventional;
using Scorpio.DependencyInjection.Conventional;

namespace Scorpio.ObjectMapping
{
    internal sealed class ObjectMappingConventionalRegistrar : IConventionalRegistrar
    {
        public void Register(IConventionalRegistrationContext context) =>
            context.RegisterConventionalDependencyInject(config => config
                .Where(type => type.IsClass
                    && !type.IsAbstract
                    && type.IsAssignableToGenericType(typeof(IObjectMapper<,>)))
                .As(ObjectMappingServiceSelector.Instance));
    }
}
