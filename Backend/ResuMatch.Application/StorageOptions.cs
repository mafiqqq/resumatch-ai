namespace ResuMatch.Application
{
    /// <summary>
    /// Configuration options for local file storage.
    /// Bind from <c>appsettings.json</c> under the <c>"Storage"</c> section.
    /// </summary>
    public class StorageOptions
    {
        /// <summary>
        /// Root directory for all generated files.
        /// Can be absolute (e.g. <c>/var/tailrd/storage</c>) or relative to the
        /// application's working directory (e.g. <c>storage</c>).
        /// Default: <c>storage</c> (resolved relative to the working directory).
        /// </summary>
        public string BasePath { get; set; } = "storage";
    }
}
