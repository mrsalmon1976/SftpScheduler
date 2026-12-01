using Microsoft.Extensions.Configuration;
using SftpSchedulerService.Config;

namespace SftpSchedulerService.Tests.Config
{
    [TestFixture]
    public class AppSettingsTests
    {
        [TestCase("60", 60)]
        [TestCase("15", 15)]
        [TestCase(null, AppSettings.DefaultUpdateCheckIntervalInMinutes)]
        [TestCase("", AppSettings.DefaultUpdateCheckIntervalInMinutes)]
        [TestCase("abc", AppSettings.DefaultUpdateCheckIntervalInMinutes)]
        [TestCase("0", AppSettings.DefaultUpdateCheckIntervalInMinutes)]
        [TestCase("-5", AppSettings.DefaultUpdateCheckIntervalInMinutes)]
        public void UpdateCheckIntervalInMinutes_ReturnsConfiguredValueOrDefault(string? configValue, int expected)
        {
            Dictionary<string, string?> settings = new Dictionary<string, string?>();
            if (configValue != null)
            {
                settings["AppSettings:UpdateCheckIntervalInMinutes"] = configValue;
            }
            IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();

            AppSettings appSettings = new AppSettings(configuration, AppDomain.CurrentDomain.BaseDirectory);

            Assert.That(appSettings.UpdateCheckIntervalInMinutes, Is.EqualTo(expected));
        }
    }
}
