using System;
using GroveGames.DependencyInjection;

namespace GroveGames.Database.Unity
{
    internal sealed class ResolverServiceProvider : IServiceProvider
    {
        private readonly IObjectResolver _resolver;

        public ResolverServiceProvider(IObjectResolver resolver)
        {
            _resolver = resolver;
        }

        public object GetService(Type serviceType)
        {
            return _resolver.TryResolve(serviceType, out var instance) ? instance : null;
        }
    }
}
