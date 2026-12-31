using System;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Scorpio.Conventional;
using Scorpio.Modularity;

namespace Scorpio.ObjectMapping
{
    /// <summary>
    /// Boots ObjectMappingModule without a host, using the real convention
    /// registrars and the module's own service registrations.
    /// </summary>
    public abstract class ObjectMappingTestBase : IDisposable
    {
        protected ServiceProvider RootProvider { get; }

        protected ObjectMappingTestBase(Action<IServiceCollection> configure = null)
        {
            var services = new ServiceCollection();
            var context = new TestConfigureServicesContext(
                services, new ConfigurationBuilder().Build());
            var module = new ObjectMappingModule();

            module.PreConfigureServices(context);
            var basicRegistrar = typeof(ScorpioModule).Assembly.GetType(
                "Scorpio.DependencyInjection.Conventional.BasicConventionalRegistrar")!;
            services.AddConventionalRegistrar(
                (IConventionalRegistrar)Activator.CreateInstance(basicRegistrar)!);
            services.RegisterAssemblyByConvention(typeof(ObjectMappingModule).Assembly);
            services.RegisterAssemblyByConvention(typeof(ObjectMappingTestBase).Assembly);
            module.ConfigureServices(context);
            configure?.Invoke(services);

            RootProvider = services.BuildServiceProvider();
        }

        public void Dispose()
        {
            RootProvider.Dispose();
            GC.SuppressFinalize(this);
        }

        private sealed class TestConfigureServicesContext : ConfigureServicesContext
        {
            public TestConfigureServicesContext(
                IServiceCollection services, IConfiguration configuration)
                : base(null, services, configuration)
            {
            }
        }
    }
}
