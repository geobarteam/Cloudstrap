namespace Cloudstrap.Hangfire.Proxy.Tests
{
    using System.Text.Json;
    using System.Text.RegularExpressions;
    using Cloudstrap.Hangfire.Proxy.Tests.Infrastructure;
    using NUnit.Framework;

    /// <summary>
    /// AC-HP7 (AC-ASP2, AC-A3): tripwires on the vocabulary and the dependency closure of
    /// <c>Cloudstrap.Hangfire.Proxy</c>: no enterprise identifier in the package or its tests, and no Hangfire, Aspire
    /// or enterprise package in its resolved closure (the front door carries no LGPL Hangfire). The scans read the
    /// working tree (bin/obj excluded) and skip this file, which necessarily contains the words it forbids.
    /// </summary>
    [TestFixture]
    public sealed partial class RepositoryHygieneTests
    {
        private static readonly string[] _forbiddenClosurePrefixes = ["Hangfire.", "Aspire.", "Nihdi."];

        [Test]
        public void PackageAndTestFiles_CarryNoEnterpriseIdentifiers()
        {
            // Arrange
            string self = Path.Combine(RepositoryPaths.TestDirectory, nameof(RepositoryHygieneTests) + ".cs");
            string[] files = [.. SourceFiles(RepositoryPaths.PackageDirectory).Concat(SourceFiles(RepositoryPaths.TestDirectory))
                .Where(path => !string.Equals(path, self, StringComparison.OrdinalIgnoreCase))];

            // Act
            string[] offenders = [.. files
                .Select(path => (Path: path, Match: EnterpriseIdentifier().Match(File.ReadAllText(path))))
                .Where(hit => hit.Match.Success)
                .Select(hit => $"{Path.GetRelativePath(RepositoryPaths.Root, hit.Path)}: '{hit.Match.Value}'")];

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(files.Count(path => path.StartsWith(RepositoryPaths.PackageDirectory, StringComparison.OrdinalIgnoreCase)), Is.Positive, "the package directory was not scanned");
                Assert.That(offenders, Is.Empty);
            });
        }

        [Test]
        public void PackageClosure_HasNoHangfireAspireOrEnterprisePackage()
        {
            // Arrange: the restore output lists every package in the resolved closure under "libraries"
            string assetsPath = Path.Combine(RepositoryPaths.PackageDirectory, "obj", "project.assets.json");
            Assert.That(File.Exists(assetsPath), Is.True, $"{assetsPath} is missing; restore the solution first.");
            using JsonDocument assets = JsonDocument.Parse(File.ReadAllText(assetsPath));

            // Act
            string[] libraries = [.. assets.RootElement.GetProperty("libraries").EnumerateObject().Select(library => library.Name)];
            string[] forbidden = [.. libraries
                .Where(name => _forbiddenClosurePrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))];

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(libraries, Has.Some.StartsWith("Yarp.ReverseProxy/"), "the closure was not read");
                Assert.That(forbidden, Is.Empty);
            });
        }

        private static IEnumerable<string> SourceFiles(string directory)
        {
            return Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories)
                .Where(path => !path.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Any(segment => segment is "bin" or "obj"));
        }

        /// <summary>The enterprise vocabulary the De-NIHDI-fication checklist removes, in any case.</summary>
        [GeneratedRegex("nihdi|riziv|inami|wfe|cfe", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
        private static partial Regex EnterpriseIdentifier();
    }
}
