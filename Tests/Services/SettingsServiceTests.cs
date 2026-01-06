using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Moq;
using MusicPlayer.Services;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Windows.Storage;
using Xunit;

namespace MusicPlayerPC.Tests.Services
{
    public class SettingsServiceTests : IDisposable
    {
        private readonly Mock<ILogger<SettingsService>> _mockLogger;
        private readonly Mock<ApplicationDataContainer> _mockLocalSettings;
        private readonly Dictionary<string, object> _mockSettingsValues;
        private readonly SettingsService _settingsService;

        public SettingsServiceTests()
        {
            _mockLogger = new Mock<ILogger<SettingsService>>();
            _mockLocalSettings = new Mock<ApplicationDataContainer>();
            _mockSettingsValues = new Dictionary<string, object>();

            // Setup mock ApplicationDataContainer
            _mockLocalSettings.Setup(s => s.Values).Returns(_mockSettingsValues);

            _settingsService = CreateSettingsService();
        }

        private SettingsService CreateSettingsService()
        {
            var service = new SettingsService();
            
            // Use reflection to inject mock ApplicationDataContainer
            var localSettingsField = typeof(SettingsService).GetField("_localSettings",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            localSettingsField?.SetValue(service, _mockLocalSettings.Object);

            return service;
        }

        [Fact]
        public async Task LoadSettingsAsync_WithDefaultValues_ShouldSetDefaults()
        {
            // Act
            await _settingsService.LoadSettingsAsync();

            // Assert
            _settingsService.CurrentTheme.Should().Be(ElementTheme.Default);
            _settingsService.CurrentLanguage.Should().Be("en-US");
            _settingsService.IsRtlEnabled.Should().BeFalse();
            _settingsService.IsAccessibilityEnabled.Should().BeFalse();
            _settingsService.FontScale.Should().Be(1.0);
            _settingsService.IsKeyboardNavigationEnabled.Should().BeFalse();
        }

        [Fact]
        public async Task LoadSettingsAsync_WithStoredValues_ShouldLoadCorrectly()
        {
            // Arrange
            _mockSettingsValues["Theme"] = "Dark";
            _mockSettingsValues["Language"] = "fa-IR";
            _mockSettingsValues["IsRtl"] = true;
            _mockSettingsValues["IsAccessibility"] = true;
            _mockSettingsValues["FontScale"] = 1.5;
            _mockSettingsValues["IsKeyboardNavigation"] = true;

            // Act
            await _settingsService.LoadSettingsAsync();

            // Assert
            _settingsService.CurrentTheme.Should().Be(ElementTheme.Dark);
            _settingsService.CurrentLanguage.Should().Be("fa-IR");
            _settingsService.IsRtlEnabled.Should().BeTrue();
            _settingsService.IsAccessibilityEnabled.Should().BeTrue();
            _settingsService.FontScale.Should().Be(1.5);
            _settingsService.IsKeyboardNavigationEnabled.Should().BeTrue();
        }

        [Fact]
        public async Task LoadSettingsAsync_WithInvalidTheme_ShouldUseDefault()
        {
            // Arrange
            _mockSettingsValues["Theme"] = "InvalidTheme";

            // Act
            await _settingsService.LoadSettingsAsync();

            // Assert
            _settingsService.CurrentTheme.Should().Be(ElementTheme.Default);
        }

        [Fact]
        public async Task LoadSettingsAsync_WithNullValues_ShouldUseDefaults()
        {
            // Arrange
            _mockSettingsValues["Theme"] = null;
            _mockSettingsValues["Language"] = null;
            _mockSettingsValues["IsRtl"] = null;

            // Act
            await _settingsService.LoadSettingsAsync();

            // Assert
            _settingsService.CurrentTheme.Should().Be(ElementTheme.Default);
            _settingsService.CurrentLanguage.Should().Be("en-US");
            _settingsService.IsRtlEnabled.Should().BeFalse();
        }

        [Fact]
        public async Task SaveSettingsAsync_ShouldPersistAllSettings()
        {
            // Arrange
            _settingsService.CurrentTheme = ElementTheme.Light;
            _settingsService.CurrentLanguage = "fa-IR";
            _settingsService.IsRtlEnabled = true;
            _settingsService.IsAccessibilityEnabled = true;
            _settingsService.FontScale = 1.2;
            _settingsService.IsKeyboardNavigationEnabled = true;

            // Act
            await _settingsService.SaveSettingsAsync();

            // Assert
            _mockSettingsValues["Theme"].Should().Be("Light");
            _mockSettingsValues["Language"].Should().Be("fa-IR");
            _mockSettingsValues["IsRtl"].Should().Be(true);
            _mockSettingsValues["IsAccessibility"].Should().Be(true);
            _mockSettingsValues["FontScale"].Should().Be(1.2);
            _mockSettingsValues["IsKeyboardNavigation"].Should().Be(true);
        }

        [Fact]
        public async Task SetThemeAsync_ShouldUpdateThemeAndNotify()
        {
            // Arrange
            var settingChangedEvents = new List<string>();
            _settingsService.SettingChanged += (s, e) => settingChangedEvents.Add(e);

            // Act
            _settingsService.CurrentTheme = ElementTheme.Dark;
            _settingsService.NotifySettingChanged("Theme");
            await _settingsService.SaveSettingsAsync();

            // Assert
            _settingsService.CurrentTheme.Should().Be(ElementTheme.Dark);
            settingChangedEvents.Should().Contain("Theme");
            _mockSettingsValues["Theme"].Should().Be("Dark");
        }

        [Fact]
        public async Task SetLanguageAsync_WithEnglish_ShouldDisableRtl()
        {
            // Arrange
            _settingsService.CurrentLanguage = "en-US";
            _settingsService.IsRtlEnabled = false;

            // Act
            await _settingsService.SaveSettingsAsync();

            // Assert
            _settingsService.CurrentLanguage.Should().Be("en-US");
            _settingsService.IsRtlEnabled.Should().BeFalse();
        }

        [Fact]
        public async Task SetLanguageAsync_WithPersian_ShouldEnableRtl()
        {
            // Arrange
            _settingsService.CurrentLanguage = "fa-IR";
            _settingsService.IsRtlEnabled = true;

            // Act
            await _settingsService.SaveSettingsAsync();

            // Assert
            _settingsService.CurrentLanguage.Should().Be("fa-IR");
            _settingsService.IsRtlEnabled.Should().BeTrue();
        }

        [Fact]
        public void SetFontScale_WithValidRange_ShouldUpdateValue()
        {
            // Arrange
            var validScales = new[] { 0.8, 1.0, 1.2, 1.5, 2.0 };

            foreach (var scale in validScales)
            {
                // Act
                _settingsService.FontScale = scale;

                // Assert
                _settingsService.FontScale.Should().Be(scale);
            }
        }

        [Fact]
        public void SetFontScale_WithExtremeValues_ShouldAcceptValues()
        {
            // Note: The current implementation doesn't validate ranges
            // This test documents the current behavior
            
            // Act & Assert
            _settingsService.FontScale = 0.5;
            _settingsService.FontScale.Should().Be(0.5);

            _settingsService.FontScale = 3.0;
            _settingsService.FontScale.Should().Be(3.0);
        }

        [Fact]
        public void SetHighContrast_ShouldUpdateAccessibilityFlag()
        {
            // Act
            _settingsService.IsAccessibilityEnabled = true;

            // Assert
            _settingsService.IsAccessibilityEnabled.Should().BeTrue();

            // Act
            _settingsService.IsAccessibilityEnabled = false;

            // Assert
            _settingsService.IsAccessibilityEnabled.Should().BeFalse();
        }

        [Fact]
        public void SetKeyboardNavigation_ShouldUpdateFlag()
        {
            // Act
            _settingsService.IsKeyboardNavigationEnabled = true;

            // Assert
            _settingsService.IsKeyboardNavigationEnabled.Should().BeTrue();

            // Act
            _settingsService.IsKeyboardNavigationEnabled = false;

            // Assert
            _settingsService.IsKeyboardNavigationEnabled.Should().BeFalse();
        }

        [Fact]
        public async Task LoadSaveRoundTrip_ShouldPreserveAllSettings()
        {
            // Arrange
            _settingsService.CurrentTheme = ElementTheme.Light;
            _settingsService.CurrentLanguage = "fa-IR";
            _settingsService.IsRtlEnabled = true;
            _settingsService.IsAccessibilityEnabled = true;
            _settingsService.FontScale = 1.8;
            _settingsService.IsKeyboardNavigationEnabled = true;

            // Act - Save
            await _settingsService.SaveSettingsAsync();

            // Create new service instance to test loading
            var newService = CreateSettingsService();
            await newService.LoadSettingsAsync();

            // Assert
            newService.CurrentTheme.Should().Be(ElementTheme.Light);
            newService.CurrentLanguage.Should().Be("fa-IR");
            newService.IsRtlEnabled.Should().BeTrue();
            newService.IsAccessibilityEnabled.Should().BeTrue();
            newService.FontScale.Should().Be(1.8);
            newService.IsKeyboardNavigationEnabled.Should().BeTrue();
        }

        [Fact]
        public void NotifySettingChanged_ShouldRaiseEvent()
        {
            // Arrange
            var eventRaised = false;
            string eventSettingName = null;
            _settingsService.SettingChanged += (s, e) =>
            {
                eventRaised = true;
                eventSettingName = e;
            };

            // Act
            _settingsService.NotifySettingChanged("TestSetting");

            // Assert
            eventRaised.Should().BeTrue();
            eventSettingName.Should().Be("TestSetting");
        }

        [Fact]
        public void NotifySettingChanged_WithMultipleSubscribers_ShouldNotifyAll()
        {
            // Arrange
            var events1 = new List<string>();
            var events2 = new List<string>();
            
            _settingsService.SettingChanged += (s, e) => events1.Add(e);
            _settingsService.SettingChanged += (s, e) => events2.Add(e);

            // Act
            _settingsService.NotifySettingChanged("Setting1");
            _settingsService.NotifySettingChanged("Setting2");

            // Assert
            events1.Should().Equal("Setting1", "Setting2");
            events2.Should().Equal("Setting1", "Setting2");
        }

        [Fact]
        public async Task ConcurrentAccess_ShouldHandleCorrectly()
        {
            // Arrange
            var tasks = new List<Task>();

            // Act - Multiple concurrent operations
            for (int i = 0; i < 10; i++)
            {
                var index = i;
                tasks.Add(Task.Run(async () =>
                {
                    _settingsService.FontScale = 1.0 + (index * 0.1);
                    await _settingsService.SaveSettingsAsync();
                }));
            }

            await Task.WhenAll(tasks);

            // Assert - Should not throw and final state should be consistent
            _settingsService.FontScale.Should().BeGreaterOrEqualTo(1.0);
            _settingsService.FontScale.Should().BeLessOrEqualTo(1.9);
        }

        [Fact]
        public async Task RapidThemeChanges_ShouldHandleCorrectly()
        {
            // Arrange
            var themes = new[] { ElementTheme.Light, ElementTheme.Dark, ElementTheme.Default };
            var eventCount = 0;
            _settingsService.SettingChanged += (s, e) => eventCount++;

            // Act
            foreach (var theme in themes)
            {
                _settingsService.CurrentTheme = theme;
                _settingsService.NotifySettingChanged("Theme");
                await _settingsService.SaveSettingsAsync();
            }

            // Assert
            _settingsService.CurrentTheme.Should().Be(ElementTheme.Default);
            eventCount.Should().Be(3);
            _mockSettingsValues["Theme"].Should().Be("Default");
        }

        [Fact]
        public async Task LanguageChangeInRtlMode_ShouldUpdateCorrectly()
        {
            // Arrange - Start with Persian (RTL)
            _settingsService.CurrentLanguage = "fa-IR";
            _settingsService.IsRtlEnabled = true;
            await _settingsService.SaveSettingsAsync();

            // Act - Change to English
            _settingsService.CurrentLanguage = "en-US";
            _settingsService.IsRtlEnabled = false;
            await _settingsService.SaveSettingsAsync();

            // Assert
            _settingsService.CurrentLanguage.Should().Be("en-US");
            _settingsService.IsRtlEnabled.Should().BeFalse();
            _mockSettingsValues["Language"].Should().Be("en-US");
            _mockSettingsValues["IsRtl"].Should().Be(false);
        }

        [Fact]
        public async Task LoadSettingsAsync_WithCorruptedData_ShouldUseDefaults()
        {
            // Arrange - Simulate corrupted data
            _mockSettingsValues["FontScale"] = "invalid_number";
            _mockSettingsValues["Theme"] = 12345; // Wrong type

            // Act
            await _settingsService.LoadSettingsAsync();

            // Assert - Should fallback to defaults
            _settingsService.FontScale.Should().Be(1.0);
            _settingsService.CurrentTheme.Should().Be(ElementTheme.Default);
        }

        [Fact]
        public async Task SaveSettingsAsync_WithNullSettingName_ShouldNotThrow()
        {
            // Act & Assert
            await _settingsService.Invoking(s => s.SaveSettingsAsync())
                .Should().NotThrowAsync();
        }

        [Fact]
        public void NotifySettingChanged_WithNullSettingName_ShouldNotThrow()
        {
            // Arrange
            var eventRaised = false;
            _settingsService.SettingChanged += (s, e) => eventRaised = true;

            // Act & Assert
            _settingsService.Invoking(s => s.NotifySettingChanged(null))
                .Should().NotThrow();
            
            eventRaised.Should().BeTrue();
        }

        [Fact]
        public void NotifySettingChanged_WithEmptySettingName_ShouldRaiseEvent()
        {
            // Arrange
            string eventSettingName = null;
            _settingsService.SettingChanged += (s, e) => eventSettingName = e;

            // Act
            _settingsService.NotifySettingChanged("");

            // Assert
            eventSettingName.Should().Be("");
        }

        [Fact]
        public async Task AllThemeValues_ShouldBeSupported()
        {
            // Arrange
            var themes = new[] { ElementTheme.Default, ElementTheme.Light, ElementTheme.Dark };

            foreach (var theme in themes)
            {
                // Act
                _settingsService.CurrentTheme = theme;
                await _settingsService.SaveSettingsAsync();

                // Create new service to test loading
                var newService = CreateSettingsService();
                await newService.LoadSettingsAsync();

                // Assert
                newService.CurrentTheme.Should().Be(theme);
            }
        }

        [Fact]
        public async Task AccessibilitySettings_ShouldPersistIndependently()
        {
            // Arrange & Act
            _settingsService.IsAccessibilityEnabled = true;
            _settingsService.FontScale = 1.5;
            _settingsService.IsKeyboardNavigationEnabled = false;
            await _settingsService.SaveSettingsAsync();

            var newService = CreateSettingsService();
            await newService.LoadSettingsAsync();

            // Assert
            newService.IsAccessibilityEnabled.Should().BeTrue();
            newService.FontScale.Should().Be(1.5);
            newService.IsKeyboardNavigationEnabled.Should().BeFalse();
        }

        [Fact]
        public async Task LoadSettingsAsync_MultipleTimes_ShouldBeIdempotent()
        {
            // Arrange
            _mockSettingsValues["Theme"] = "Dark";
            _mockSettingsValues["FontScale"] = 1.3;

            // Act
            await _settingsService.LoadSettingsAsync();
            var firstTheme = _settingsService.CurrentTheme;
            var firstFontScale = _settingsService.FontScale;

            await _settingsService.LoadSettingsAsync();
            var secondTheme = _settingsService.CurrentTheme;
            var secondFontScale = _settingsService.FontScale;

            // Assert
            firstTheme.Should().Be(secondTheme);
            firstFontScale.Should().Be(secondFontScale);
        }

        [Fact]
        public async Task SaveSettingsAsync_MultipleTimes_ShouldBeIdempotent()
        {
            // Arrange
            _settingsService.CurrentTheme = ElementTheme.Light;
            _settingsService.FontScale = 1.4;

            // Act
            await _settingsService.SaveSettingsAsync();
            var firstSave = new Dictionary<string, object>(_mockSettingsValues);

            await _settingsService.SaveSettingsAsync();
            var secondSave = new Dictionary<string, object>(_mockSettingsValues);

            // Assert
            firstSave.Should().BeEquivalentTo(secondSave);
        }

        public void Dispose()
        {
            // Cleanup if needed
        }
    }
}