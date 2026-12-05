namespace Cloudstrap.Hangfire.Proxy.Tests.Infrastructure
{
    /// <summary>Locates the repository on disk for the file-reading tripwires.</summary>
    internal static class RepositoryPaths
    {
        private static readonly Lazy<string> _root = new(FindRoot);

        /// <summary>Gets the repository root: the directory that contains <c>src/Cloudstrap.sln</c>.</summary>
        public static string Root => _root.Value;

        /// <summary>Gets the package's source directory.</summary>
        public static string PackageDirectory => Path.Combine(Root, "src", "Cloudstrap.Hangfire.Proxy");

        /// <summary>Gets the test project's source directory.</summary>
        public static string TestDirectory => Path.Combine(Root, "src", "Test", "UnitTest", "Cloudstrap.Hangfire.Proxy.Tests");

        private static string FindRoot()
        {
            DirectoryInfo? current = new(AppContext.BaseDirectory);
            while (current is not null)
            {
                if (File.Exists(Path.Combine(current.FullName, "src", "Cloudstrap.sln")))
                {
                    return current.FullName;
                }

                current = current.Parent;
            }

            throw new DirectoryNotFoundException(
                $"Could not locate the repository root (a directory containing src/Cloudstrap.sln) above '{AppContext.BaseDirectory}'.");
        }
    }
}
