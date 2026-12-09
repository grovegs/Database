using GroveGames.Serialization;

namespace GroveGames.Database.Tests;

public sealed class MigrationsTests
{
    [Fact]
    public void Register_FirstNotFromVersionOne_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => Migrations.Register(new TestMigration<StartsAtTwo>(2)));
    }

    [Fact]
    public void Register_OutOfOrder_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => Migrations.Register(new TestMigration<OutOfOrder>(2), new TestMigration<OutOfOrder>(1)));
    }

    [Fact]
    public void Register_SameVersionTwice_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => Migrations.Register(new TestMigration<SameVersionTwice>(1), new TestMigration<SameVersionTwice>(1)));
    }

    [Fact]
    public void Register_MissingVersion_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => Migrations.Register(new TestMigration<MissingVersion>(1), new TestMigration<MissingVersion>(3)));
    }

    [Fact]
    public void Register_NullMigration_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => Migrations.Register<NullMigration>(new TestMigration<NullMigration>(1), null!));
    }

    [Fact]
    public void Register_ValidMigrations_AreReturnedInOrder()
    {
        var first = new TestMigration<Valid>(1);
        var second = new OtherTestMigration<Valid>(2);

        Migrations.Register<Valid>(first, second);

        Assert.Equal([first, second], Migrations.Get<Valid>());
    }

    [Fact]
    public void Register_SameMigrationsAgain_KeepsFirst()
    {
        var first = new TestMigration<RegisteredTwice>(1);
        Migrations.Register(first);

        Migrations.Register(new TestMigration<RegisteredTwice>(1));

        Assert.Same(first, Assert.Single(Migrations.Get<RegisteredTwice>()));
    }

    [Fact]
    public void Register_OtherMigrations_ThrowsInvalidOperationException()
    {
        Migrations.Register(new TestMigration<RegisteredWithOthers>(1));

        Assert.Throws<InvalidOperationException>(() => Migrations.Register(new OtherTestMigration<RegisteredWithOthers>(1)));
    }

    [Fact]
    public void Register_TypeAlreadyUsedWithoutMigrations_ThrowsInvalidOperationException()
    {
        Assert.Empty(Migrations.Get<UsedWithoutMigrations>());

        Assert.Throws<InvalidOperationException>(() => Migrations.Register(new TestMigration<UsedWithoutMigrations>(1)));
    }

    [Fact]
    public void Register_ChangedArrayAfterwards_KeepsRegisteredMigrations()
    {
        var migrations = new IMigration<ChangedAfterwards>[] { new TestMigration<ChangedAfterwards>(1) };
        Migrations.Register(migrations);

        migrations[0] = new OtherTestMigration<ChangedAfterwards>(1);

        Assert.IsType<TestMigration<ChangedAfterwards>>(Assert.Single(Migrations.Get<ChangedAfterwards>()));
    }

    private sealed class StartsAtTwo;

    private sealed class OutOfOrder;

    private sealed class SameVersionTwice;

    private sealed class MissingVersion;

    private sealed class NullMigration;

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

    private sealed class OtherTestMigration<T> : IMigration<T>
    {
        public OtherTestMigration(int fromVersion)
        {
            FromVersion = fromVersion;
        }

        public int FromVersion { get; }

        public void Apply(DataValue root)
        {
        }
    }
}
