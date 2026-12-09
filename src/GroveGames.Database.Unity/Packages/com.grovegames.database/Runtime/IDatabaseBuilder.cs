using System;

namespace GroveGames.Database.Unity
{
    public interface IDatabaseBuilder
    {
        IDatabaseBuilder SetFolderName(string folderName);
        IDatabaseBuilder SetTamperProtection(bool enabled);
        IDatabaseBuilder SetServices(IServiceProvider services);
    }
}
