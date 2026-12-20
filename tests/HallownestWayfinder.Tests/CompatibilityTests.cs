using System;
using System.Globalization;
using System.Linq;
using System.Reflection;
using Xunit;

namespace HallownestWayfinder.Tests
{
    /// <summary>
    /// Guards the Hollow Knight 1.5.12620 / Modding API v78 runtime contract:
    /// the mod must bind the same assemblies the 1.5.12620 game ships.
    /// </summary>
    public sealed class CompatibilityTests
    {
        [Fact]
        public void ModAssemblyReferencesV78RuntimeAssemblies()
        {
            AssemblyName[] references = typeof(RouteDataLoader).Assembly.GetReferencedAssemblies();

            AssemblyName teamCherry = Assert.Single(references,
                name => name.Name == "TeamCherry.Localization");
            Assert.Equal(new Version(0, 0, 0, 0), teamCherry.Version);

            AssemblyName newtonsoft = Assert.Single(references,
                name => name.Name == "Newtonsoft.Json");
            Assert.Equal(new Version(13, 0, 0, 0), newtonsoft.Version);
            Assert.Equal("30ad4fe6b2a6aeed", TokenHex(newtonsoft));

            Assert.Contains(references, name => name.Name == "Assembly-CSharp");
            Assert.Contains(references, name => name.Name == "PlayMaker");
            Assert.Contains(references, name => name.Name == "UnityEngine.CoreModule");
            Assert.Contains(references, name => name.Name == "mscorlib");
        }

        [Fact]
        public void ModAssemblyDoesNotReferenceBuildOnlyOrLegacyAssemblies()
        {
            AssemblyName[] references = typeof(RouteDataLoader).Assembly.GetReferencedAssemblies();

            // v77 shipped its own weak-named Newtonsoft.Json 11; v78 relies on the
            // game's strong-named 13.0.0.0. Hook libraries are build-time only here.
            Assert.DoesNotContain(references,
                name => name.Name == "Newtonsoft.Json" &&
                    (name.Version != new Version(13, 0, 0, 0) || TokenHex(name) != "30ad4fe6b2a6aeed"));
            Assert.DoesNotContain(references, name => name.Name.StartsWith("MMHOOK_", StringComparison.Ordinal));
            Assert.DoesNotContain(references, name => name.Name.StartsWith("MonoMod", StringComparison.Ordinal));
            Assert.DoesNotContain(references, name => name.Name == "Mono.Cecil");
            Assert.DoesNotContain(references, name => name.Name == "HKBuildUtils");
        }

        [Fact]
        public void TeamCherryLocalizationDefinesPortugueseLanguageCode()
        {
            Assembly localization = Assembly.Load("TeamCherry.Localization");
            Type? languageCode = localization.GetType("TeamCherry.Localization.LanguageCode",
                throwOnError: false);

            Assert.NotNull(languageCode);
            Assert.True(languageCode!.IsEnum);
            Assert.True(Enum.IsDefined(languageCode, "PT"));
            Assert.True(Enum.IsDefined(languageCode, "PT_BR"));
        }

        private static string TokenHex(AssemblyName name)
        {
            byte[] token = name.GetPublicKeyToken() ?? Array.Empty<byte>();
            return string.Concat(token.Select(value => value.ToString("x2", CultureInfo.InvariantCulture)));
        }
    }
}
