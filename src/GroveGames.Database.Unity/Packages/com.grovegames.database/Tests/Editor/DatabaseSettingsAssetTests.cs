using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build.Profile;
using UnityEngine;

namespace GroveGames.Database.Unity.Editor.Tests
{
    public sealed class DatabaseSettingsAssetTests
    {
        private BuildProfile _profile = null!;

        [SetUp]
        public void SetUp()
        {
            _profile = BuildProfile.CreateBuildProfile(BuildProfile.GetInstalledPlatformModules()[0].platformGuid, "DatabaseSettingsAssetTests", null);
        }

        [TearDown]
        public void TearDown()
        {
            AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(_profile));
            DatabaseSettingsAsset.GetOrCreate();
        }

        [Test]
        public void GetOrCreate_SettingsAsset_IsReturnedAtRuntime()
        {
            var asset = DatabaseSettingsAsset.GetOrCreate();

            var settings = UnityDatabaseSettings.GetOrCreate();

            Assert.AreSame(asset, settings);
        }

        [Test]
        public void GetOrCreate_SettingsAsset_IsPreloaded()
        {
            var asset = DatabaseSettingsAsset.GetOrCreate();

            var preloaded = PlayerSettings.GetPreloadedAssets();

            Assert.Contains(asset, preloaded);
        }

        [Test]
        public void GetOverride_NewProfile_ReturnsNull()
        {
            Assert.IsTrue(DatabaseSettingsAsset.GetOverride(_profile) == null);
        }

        [Test]
        public void AddOverride_Profile_StoresACopyOfTheSettingsInTheProfile()
        {
            var settings = DatabaseSettingsAsset.GetOrCreate();

            var profileSettings = DatabaseSettingsAsset.AddOverride(_profile);

            Assert.AreNotSame(settings, profileSettings);
            Assert.AreSame(profileSettings, DatabaseSettingsAsset.GetOverride(_profile));
            Assert.AreEqual(settings.FolderName, profileSettings.FolderName);
            Assert.AreEqual(settings.TamperProtection, profileSettings.TamperProtection);
            Assert.AreEqual(AssetDatabase.GetAssetPath(_profile), AssetDatabase.GetAssetPath(profileSettings));
        }

        [Test]
        public void RemoveOverride_ProfileWithOverride_LeavesNone()
        {
            DatabaseSettingsAsset.AddOverride(_profile);

            DatabaseSettingsAsset.RemoveOverride(_profile);

            Assert.IsTrue(DatabaseSettingsAsset.GetOverride(_profile) == null);
        }

        [Test]
        public void Preload_Override_ReplacesTheSettingsUntilGetOrCreate()
        {
            var settings = DatabaseSettingsAsset.GetOrCreate();
            var profileSettings = DatabaseSettingsAsset.AddOverride(_profile);

            DatabaseSettingsAsset.Preload(profileSettings);
            var duringBuild = FindPreloaded();
            DatabaseSettingsAsset.GetOrCreate();
            var afterBuild = FindPreloaded();

            Assert.AreSame(profileSettings, duringBuild);
            Assert.AreSame(settings, afterBuild);
        }

        private static UnityDatabaseSettings? FindPreloaded()
        {
            UnityDatabaseSettings? found = null;
            var count = 0;

            foreach (var asset in PlayerSettings.GetPreloadedAssets())
            {
                if (asset is UnityDatabaseSettings settings)
                {
                    found = settings;
                    count++;
                }
            }

            Assert.AreEqual(1, count);
            return found;
        }
    }
}
