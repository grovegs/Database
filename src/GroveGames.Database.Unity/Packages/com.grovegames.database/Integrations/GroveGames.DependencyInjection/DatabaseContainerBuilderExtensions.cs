using System;
using GroveGames.DependencyInjection;
#if GROVEGAMES_DEVELOPERTOOLS
using GroveGames.Database.Unity.DeveloperTools;
using GroveGames.DeveloperTools.Unity;
#endif

namespace GroveGames.Database.Unity
{
    public static class DatabaseContainerBuilderExtensions
    {
        public static IContainerBuilder AddDatabase(this IContainerBuilder builder)
        {
            return builder.AddDatabase(_ => { });
        }

        public static IContainerBuilder AddDatabase(this IContainerBuilder builder, Action<IDatabaseBuilder> configure)
        {
            builder.AddSingleton<IDatabase>(resolver =>
            {
                var databaseBuilder = new DatabaseBuilder(UnityDatabaseSettings.GetOrCreate());
                databaseBuilder.SetServices(new ResolverServiceProvider(resolver));
                configure(databaseBuilder);
                return databaseBuilder.Build();
            });
#if GROVEGAMES_DEVELOPERTOOLS
            builder.AddDeveloperToolsPage<DatabasePage>(DatabasePage.PageOrder);
#endif
            return builder.AddSingleton(resolver => new DatabaseAutoSaveEntryPoint(resolver.Resolve<IDatabase>(), UnityDatabaseSettings.GetOrCreate().AutoSaveInterval));
        }
    }
}
