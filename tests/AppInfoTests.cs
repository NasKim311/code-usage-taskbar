using System.Reflection;
using System.Text.RegularExpressions;

namespace UsageBar.Tests
{
    public static class AppInfoTests
    {
        [Test]
        public static void VersionIsSemVer()
        {
            Assert.True(Regex.IsMatch(AppInfo.Version, @"^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)$"), "주.부.수");
        }

        [Test]
        public static void AssemblyVersionsMatch()
        {
            Assembly asm = typeof(AppInfo).Assembly;
            Assert.Equal(AppInfo.Version + ".0", asm.GetName().Version.ToString(), "AssemblyVersion");
            var file = (AssemblyFileVersionAttribute)asm.GetCustomAttributes(typeof(AssemblyFileVersionAttribute), false)[0];
            Assert.Equal(AppInfo.Version + ".0", file.Version, "FileVersion");
            var info = (AssemblyInformationalVersionAttribute)asm.GetCustomAttributes(typeof(AssemblyInformationalVersionAttribute), false)[0];
            Assert.Equal(AppInfo.Version, info.InformationalVersion, "InformationalVersion");
        }

        [Test]
        public static void AboutShowsVersionAndRepo()
        {
            foreach (Strings t in new[] { Strings.Ko, Strings.En })
            {
                Assert.True(t.AboutContent.Contains(AppInfo.Version), "version");
                Assert.True(t.AboutContent.Contains(AppInfo.RepoUrl), "repo url");
            }
        }
    }
}
