namespace Cloudstrap.Hangfire.Proxy.Tests
{
    using System.Reflection;
    using System.Xml.Linq;
    using Cloudstrap.Hangfire.Proxy.Tests.Infrastructure;
    using NUnit.Framework;

    /// <summary>
    /// AC-HP7: tripwires on the shipped surface of <c>Cloudstrap.Hangfire.Proxy</c>: exactly the intended public types
    /// and members, sealed or static, the configuration section pinned, MIT metadata, and a README that gives the
    /// front-door / dashboard-host split with the read-only (Q-2) and <c>client_id</c> (Q-4) guidance.
    /// </summary>
    [TestFixture]
    public sealed class PackageSurfaceTests
    {
        private const BindingFlags _declaredPublic = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

        private static readonly Assembly _assembly = typeof(HangfireDashboardProxyOptions).Assembly;

        private static readonly string[] _approvedPublicMembers =
        [
            "HangfireDashboardProxyOptions..ctor",
            "HangfireDashboardProxyOptions.AuthorizationPolicy",
            "HangfireDashboardProxyOptions.Destination",
            "HangfireDashboardProxyOptions.Path",
            "HangfireDashboardProxyOptions.RequiredRole",
            "HangfireDashboardProxyOptions.SectionName",
            "HostApplicationBuilderExtensions.AddCloudstrapHangfireDashboardProxy",
        ];

        private static readonly string[] _onlyProxyReference = ["Cloudstrap.Proxy.csproj"];

        private static readonly string[] _readmeTerms =
        [
            "## Front door", "## Dashboard host", "AddCloudstrapProxy", "AddCloudstrapHangfireDashboardProxy",
            "MapCloudstrapProxy", "Cloudstrap:Hangfire:Proxy", "Destination", "RequiredRole", "AuthorizationPolicy",
            "Cloudstrap:Proxy:Clusters:Cloudstrap.HangfireDashboard:TokenRequestParameters", "ReadOnly", "IAntiforgery",
            "client_id", "RunServer", "LGPL",
        ];

        [Test]
        public void PublicMembers_AreExactlyTheIntendedSurface()
        {
            // Act: properties are listed once (not their accessors)
            string[] members = [.. _assembly.GetExportedTypes()
                .SelectMany(type => type.GetMembers(_declaredPublic)
                    .Where(member => member is not MethodInfo { IsSpecialName: true })
                    .Select(member => $"{type.Name}.{member.Name}"))
                .Distinct(StringComparer.Ordinal)];

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(members, Is.EquivalentTo(_approvedPublicMembers));
                Assert.That(_assembly.GetExportedTypes().Where(type => type.Namespace != "Cloudstrap.Hangfire.Proxy"), Is.Empty);
                Assert.That(_assembly.GetExportedTypes().Where(type => type.IsClass && !type.IsSealed), Is.Empty);
                Assert.That(HangfireDashboardProxyOptions.SectionName, Is.EqualTo("Cloudstrap:Hangfire:Proxy"));
            });
        }

        [Test]
        public void ProjectFile_ReferencesTheProxyOnly_AndPacksWithMitMetadata()
        {
            // Arrange
            XDocument project = XDocument.Load(Path.Combine(RepositoryPaths.PackageDirectory, "Cloudstrap.Hangfire.Proxy.csproj"));

            // Act
            string[] projectReferences = [.. project.Descendants("ProjectReference").Select(reference => Path.GetFileName((string)reference.Attribute("Include")!))];
            string[] packageReferences = [.. project.Descendants("PackageReference").Select(reference => (string)reference.Attribute("Include")!)];

            // Assert: the license, icon and repository metadata come from src/Directory.Build.props
            Assert.Multiple(() =>
            {
                Assert.That(projectReferences, Is.EqualTo(_onlyProxyReference));
                Assert.That(packageReferences, Is.Empty);
                Assert.That(project.Descendants("GeneratePackageOnBuild").Single().Value, Is.EqualTo("true"));
                Assert.That(project.Descendants("PackageReadmeFile").Single().Value, Is.EqualTo("README.md"));
                Assert.That(project.Descendants("PackageLicenseExpression"), Is.Empty, "the MIT expression is inherited, never overridden");
            });
        }

        [Test]
        public void PackageReadme_GivesTheSplitAndTheProxiedPosture()
        {
            // Arrange
            string readme = File.ReadAllText(Path.Combine(RepositoryPaths.PackageDirectory, "README.md"));

            // Act
            string[] missing = [.. _readmeTerms.Where(term => !readme.Contains(term, StringComparison.Ordinal))];

            // Assert
            Assert.That(missing, Is.Empty);
        }
    }
}
