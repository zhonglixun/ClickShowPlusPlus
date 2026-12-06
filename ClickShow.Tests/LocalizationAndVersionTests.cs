using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Xunit;

namespace ClickShow.Tests
{
    public sealed class LocalizationAndVersionTests
    {
        [Fact]
        public void EveryLanguageHasTheSameCompleteKeySet()
        {
            var root = TestPaths.RepositoryRoot;
            var files = Directory.GetFiles(
                Path.Combine(root, "ClickShow", "Languages"),
                "*.xaml",
                SearchOption.TopDirectoryOnly);
            Assert.Equal(10, files.Length);

            var sets = files.ToDictionary(
                Path.GetFileName,
                file => ReadKeys(file));
            var referenceName = sets.Keys.First();
            var reference = sets[referenceName];
            Assert.NotEmpty(reference);

            foreach (var pair in sets)
            {
                var missing = reference.Except(pair.Value).OrderBy(x => x).ToArray();
                var extra = pair.Value.Except(reference).OrderBy(x => x).ToArray();
                Assert.True(
                    missing.Length == 0 && extra.Length == 0,
                    pair.Key + " missing=[" + string.Join(",", missing)
                    + "] extra=[" + string.Join(",", extra) + "]");
            }
        }

        [Fact]
        public void VersionFilesAndAssemblyVersionStayInSync()
        {
            var root = TestPaths.RepositoryRoot;
            var rootVersion = File.ReadAllText(Path.Combine(root, "version.txt")).Trim();
            var assemblyVersion = typeof(ClickShow.App).Assembly
                .GetName()
                .Version
                .ToString(3);
            var assemblyInfo = File.ReadAllText(
                Path.Combine(root, "ClickShow", "Properties", "AssemblyInfo.cs"));
            var installer = File.ReadAllText(
                Path.Combine(root, "installer", "ClickShow.iss"));

            Assert.Equal(rootVersion, assemblyVersion);
            Assert.Contains(
                "[assembly: AssemblyVersion(\"" + rootVersion + "\")]",
                assemblyInfo);
            Assert.Contains(
                "[assembly: AssemblyFileVersion(\"" + rootVersion + "\")]",
                assemblyInfo);
            Assert.Matches(
                new Regex(
                    "#define MyAppVersion \"" + Regex.Escape(rootVersion) + "\"",
                    RegexOptions.CultureInvariant),
                installer);
        }

        private static HashSet<string> ReadKeys(string file)
        {
            var document = XDocument.Load(file);
            var keys = document
                .Descendants()
                .Select(element => element.Attributes()
                    .FirstOrDefault(attribute => attribute.Name.LocalName == "Key"))
                .Where(attribute => attribute != null)
                .Select(attribute => attribute.Value)
                .ToHashSet(StringComparer.Ordinal);
            return keys;
        }
    }
}
