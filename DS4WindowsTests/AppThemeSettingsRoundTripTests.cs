#nullable enable
using System;
using System.IO;
using System.Xml.Serialization;
using DS4Windows.Core.Logging;
using DS4Windows.Core.Persistence.Dto;
using DS4Windows.Core.Platform;
using DS4Windows.Core.Settings;
using DS4Windows.UI.ViewModels;
using Xunit;

namespace DS4WindowsTests
{
    public class AppThemeSettingsRoundTripTests : IDisposable
    {
        private readonly string _tempDir;
        private readonly string _originalExeDirPath;
        private readonly string _profilesXml;

        public AppThemeSettingsRoundTripTests()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "ds4w_theme_roundtrip_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
            _originalExeDirPath = TestGlobals.ExeDirPath;
            TestGlobals.ExeDirPath = _tempDir;
            _profilesXml = Path.Combine(_tempDir, "Profiles.xml");
        }

        public void Dispose()
        {
            TestGlobals.ExeDirPath = _originalExeDirPath;
            try
            {
                Directory.Delete(_tempDir, true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Ignore temp cleanup failure on test teardown.
            }
        }

        [Theory]
        [InlineData(AppThemeChoice.ModernLight)]
        [InlineData(AppThemeChoice.ModernDark)]
        public void AppSettingsXmlSerializer_RoundTripsModernThemes(AppThemeChoice theme)
        {
            var writer = new BackingStore(new EnvironmentService()) { m_Profile = _profilesXml };
            writer.Appearance.useCurrentTheme = theme;
            Assert.True(TestRepositoryFactory.CreateAppSettingsXml(writer).Save());

            var reader = new BackingStore(new EnvironmentService()) { m_Profile = _profilesXml };
            Assert.True(TestRepositoryFactory.CreateAppSettingsXml(reader).Load());
            Assert.Equal(theme, reader.Appearance.useCurrentTheme);
        }

        [Theory]
        [InlineData(AppThemeChoice.ModernLight)]
        [InlineData(AppThemeChoice.ModernDark)]
        public void AppSettingsDto_RoundTripsModernThemes(AppThemeChoice theme)
        {
            var dto = new AppSettingsDTO { AppTheme = theme };
            var serializer = new XmlSerializer(typeof(AppSettingsDTO), new XmlRootAttribute("Profile"));

            using var sw = new StringWriter();
            serializer.Serialize(sw, dto);

            using var sr = new StringReader(sw.ToString());
            AppSettingsDTO roundTripped = Assert.IsType<AppSettingsDTO>(serializer.Deserialize(sr));
            Assert.Equal(theme, roundTripped.AppTheme);
            Assert.Equal(theme.ToString(), roundTripped.AppThemeString);
        }

        [Fact]
        public void SettingsViewModel_AppChoiceIndex_UpdatesModernThemes_AndIgnoresOutOfRangeValues()
        {
            var env = new EnvironmentService();
            var store = new BackingStore(env);
            var appearance = new AppearanceSettingsService(store);
            var appSettings = TestRepositoryFactory.CreateAppSettingsService(store: store);
            var vm = new SettingsViewModel(
                appSettings,
                appearance,
                env,
                new PathService(),
                new LogSettingsApplierProxy(),
                new FakeStartupEntryService());

            vm.AppChoiceIndex = 3;
            Assert.Equal(AppThemeChoice.ModernLight, appearance.UseCurrentTheme);
            Assert.Equal(3, vm.AppChoiceIndex);

            vm.AppChoiceIndex = 4;
            Assert.Equal(AppThemeChoice.ModernDark, appearance.UseCurrentTheme);
            Assert.Equal(4, vm.AppChoiceIndex);

            vm.AppChoiceIndex = -1;
            Assert.Equal(AppThemeChoice.ModernDark, appearance.UseCurrentTheme);
            Assert.Equal(4, vm.AppChoiceIndex);

            vm.AppChoiceIndex = 999;
            Assert.Equal(AppThemeChoice.ModernDark, appearance.UseCurrentTheme);
            Assert.Equal(4, vm.AppChoiceIndex);
        }
    }
}
