using MediaBrowser.Model.Plugins;

namespace Jellyfin.Plugin.SessionCleaner.Configuration;

/// <summary>
/// Plugin configuration.
/// </summary>
public class PluginConfiguration : BasePluginConfiguration
{
    /// <summary>
    /// Gets or sets the amount of days a device should be kept.
    /// </summary>
    public double Days { get; set; } = 30;

    /// <summary>
    /// Gets or sets a value indicating whether to delete expired devices.
    /// </summary>
    public bool DeleteDevices { get; set; }
}
