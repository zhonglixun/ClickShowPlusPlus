using System;
using System.IO;

namespace ClickShow.Tests
{
    internal static class TestPaths
    {
        public static string RepositoryRoot
        {
            get
            {
                var directory = new DirectoryInfo(AppContext.BaseDirectory);
                while (directory != null)
                {
                    if (File.Exists(Path.Combine(directory.FullName, "ClickShow.sln")))
                    {
                        return directory.FullName;
                    }
                    directory = directory.Parent;
                }
                throw new DirectoryNotFoundException("Could not locate ClickShow.sln.");
            }
        }

        public static string TempDirectory(string name)
        {
            var path = Path.Combine(
                Path.GetTempPath(),
                "ClickShow.Tests",
                name + "-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            return path;
        }
    }
}
