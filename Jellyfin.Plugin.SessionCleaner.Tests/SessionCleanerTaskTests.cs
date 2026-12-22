using Jellyfin.Data.Queries;
using Jellyfin.Database.Implementations.Entities.Security;
using Jellyfin.Plugin.SessionCleaner.Configuration;
using MediaBrowser.Controller.Devices;
using MediaBrowser.Controller.Session;
using MediaBrowser.Model.Globalization;
using MediaBrowser.Model.Querying;
using Moq;
using Xunit;

namespace Jellyfin.Plugin.SessionCleaner.Tests;

public class SessionCleanerTaskTests
{
    [Fact]
    public void ConfigurationDefaultsToKeepingDevices()
    {
        var configuration = new PluginConfiguration();

        Assert.Equal(30d, configuration.Days);
        Assert.False(configuration.DeleteDevices);
    }

    [Fact]
    public async Task ExpiredDevicesAreDeletedOnlyWhenEnabled()
    {
        var expiredDevice = CreateDevice(DateTime.UtcNow.AddDays(-2));
        var activeDevice = CreateDevice(DateTime.UtcNow.AddHours(-1));
        var (task, deviceManager, sessionManager) = CreateTask(expiredDevice, activeDevice);
        var configuration = new PluginConfiguration { Days = 1, DeleteDevices = true };

        await task.CleanDevicesAsync(configuration);

        sessionManager.Verify(manager => manager.Logout(expiredDevice), Times.Once);
        sessionManager.Verify(manager => manager.Logout(activeDevice), Times.Never);
        deviceManager.Verify(manager => manager.DeleteDevice(expiredDevice), Times.Once);
        deviceManager.Verify(manager => manager.DeleteDevice(activeDevice), Times.Never);
    }

    [Fact]
    public async Task ExpiredDevicesAreKeptWhenDeletionIsDisabled()
    {
        var expiredDevice = CreateDevice(DateTime.UtcNow.AddDays(-2));
        var (task, deviceManager, sessionManager) = CreateTask(expiredDevice);
        var configuration = new PluginConfiguration { Days = 1 };

        await task.CleanDevicesAsync(configuration);

        sessionManager.Verify(manager => manager.Logout(expiredDevice), Times.Once);
        deviceManager.Verify(manager => manager.DeleteDevice(It.IsAny<Device>()), Times.Never);
    }

    [Fact]
    public async Task FractionalDaysAreUsedForExpiration()
    {
        var expiredDevice = CreateDevice(DateTime.UtcNow.AddHours(-13));
        var activeDevice = CreateDevice(DateTime.UtcNow.AddHours(-11));
        var (task, deviceManager, sessionManager) = CreateTask(expiredDevice, activeDevice);
        var configuration = new PluginConfiguration { Days = 0.5, DeleteDevices = true };

        await task.CleanDevicesAsync(configuration);

        sessionManager.Verify(manager => manager.Logout(expiredDevice), Times.Once);
        sessionManager.Verify(manager => manager.Logout(activeDevice), Times.Never);
        deviceManager.Verify(manager => manager.DeleteDevice(expiredDevice), Times.Once);
        deviceManager.Verify(manager => manager.DeleteDevice(activeDevice), Times.Never);
    }

    private static Device CreateDevice(DateTime lastActivity)
    {
        return new Device(Guid.Empty, "test-app", "1.0", "test-device", Guid.NewGuid().ToString())
        {
            DateLastActivity = lastActivity
        };
    }

    private static (SessionCleanerTask Task, Mock<IDeviceManager> DeviceManager, Mock<ISessionManager> SessionManager) CreateTask(params Device[] devices)
    {
        var deviceManager = new Mock<IDeviceManager>();
        deviceManager
            .Setup(manager => manager.GetDevices(It.IsAny<DeviceQuery>()))
            .Returns(new QueryResult<Device>(null, devices.Length, devices));

        var sessionManager = new Mock<ISessionManager>();
        sessionManager
            .Setup(manager => manager.Logout(It.IsAny<Device>()))
            .Returns(Task.CompletedTask);

        var task = new SessionCleanerTask(
            sessionManager.Object,
            Mock.Of<ILocalizationManager>(),
            deviceManager.Object);

        return (task, deviceManager, sessionManager);
    }
}
