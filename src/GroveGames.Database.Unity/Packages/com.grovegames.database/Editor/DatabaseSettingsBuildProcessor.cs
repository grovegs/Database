using UnityEditor.Build;
using UnityEditor.Build.Profile;
using UnityEditor.Build.Reporting;

namespace GroveGames.Database.Unity.Editor
{
    internal sealed class DatabaseSettingsBuildProcessor : IPreprocessBuildWithReport, IPostprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            DatabaseSettingsAsset.GetOrCreate();
            var profileSettings = BuildProfile.GetActiveComponent<UnityDatabaseSettings>();

            if (profileSettings != null)
            {
                DatabaseSettingsAsset.Preload(profileSettings);
            }
        }

        public void OnPostprocessBuild(BuildReport report)
        {
            DatabaseSettingsAsset.GetOrCreate();
        }
    }
}
