using GroveGames.Serialization;

namespace GroveGames.Database.Tests;

public sealed class MigrationsTests
{
    [Fact]
    public void Register_NullFactory_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => Migrations.Register<NullFactory>(_ => new TestMigration<NullFactory>(1), null!));
    }

    [Fact]
    public void Register_Factories_AreReturnedInOrder()
    {
        Func<IServiceProvider?, IMigration<Valid>> first = _ => new TestMigration<Valid>(1);
        Func<IServiceProvider?, IMigration<Valid>> second = _ => new TestMigration<Valid>(2);

        Migrations.Register(first, second);

        Assert.Equal([first, second], Migrations.Get<Valid>());
    }

    [Fact]
    public void Register_SameFactoriesAgain_DoesNothing()
    {
        RegisterTwice();
        RegisterTwice();

        Assert.Single(Migrations.Get<RegisteredTwice>());
    }

    [Fact]
    public void Register_OtherFactories_ThrowsInvalidOperationException()
    {
        Migrations.Register<RegisteredWithOthers>(_ => new TestMigration<RegisteredWithOthers>(1));

        Assert.Throws<InvalidOperationException>(() => Migrations.Register<RegisteredWithOthers>(_ => new TestMigration<RegisteredWithOthers>(1)));
    }

    [Fact]
    public void Register_TypeAlreadyUsedWithoutMigrations_ThrowsInvalidOperationException()
    {
        Assert.Empty(Migrations.Get<UsedWithoutMigrations>());

        Assert.Throws<InvalidOperationException>(() => Migrations.Register<UsedWithoutMigrations>(_ => new TestMigration<UsedWithoutMigrations>(1)));
    }

    [Fact]
    public void Register_ChangedArrayAfterwards_KeepsRegisteredFactories()
    {
        Func<IServiceProvider?, IMigration<ChangedAfterwards>> first = _ => new TestMigration<ChangedAfterwards>(1);
        var factories = new[] { first };
        Migrations.Register(factories);

        factories[0] = _ => new TestMigration<ChangedAfterwards>(1);

        Assert.Same(first, Assert.Single(Migrations.Get<ChangedAfterwards>()));
    }

    [Fact]
    public void Resolve_NoServices_ThrowsInvalidOperationException()
    {
        Assert.Throws<InvalidOperationException>(() => Migrations.Resolve<TestMigration<Valid>, string>(null));
    }

    private static void RegisterTwice()
    {
        Migrations.Register<RegisteredTwice>(_ => new TestMigration<RegisteredTwice>(1));
    }

    private sealed class NullFactory;

    private sealed class Valid;

    private sealed class RegisteredTwice;

    private sealed class RegisteredWithOthers;

    private sealed class UsedWithoutMigrations;

    private sealed class ChangedAfterwards;

    private sealed class TestMigration<T> : IMigration<T>
    {
        public TestMigration(int fromVersion)
        {
            FromVersion = fromVersion;
        }

        public int FromVersion { get; }

        public void Apply(DataValue root)
        {
        }
    }
}
