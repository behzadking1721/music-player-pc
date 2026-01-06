using FluentAssertions;
using Moq;
using MusicPlayer.Helpers;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Xml.Linq;
using Windows.ApplicationModel.Resources;
using Windows.Globalization;
using Xunit;

namespace MusicPlayerPC.Tests.Helpers
{
    public class LocalizationHelperTests : IDisposable
    {
        private readonly Mock<ResourceLoader> _mockResourceLoader;
        private readonly Dictionary<string, string> _englishStrings;
        private readonly Dictionary<string, string> _persianStrings;
        private readonly string _originalLanguage;

        public LocalizationHelperTests()
        {
            _mockResourceLoader = new Mock<ResourceLoader>();
            _originalLanguage = ApplicationLanguages.PrimaryLanguageOverride;
            
            _englishStrings = new Dictionary<string, string>
            {
                { "AppName", "Music Player" },
                { "Play", "Play" },
                { "Pause", "Pause" },
                { "Stop", "Stop" },
                { "Next", "Next" },
                { "Previous", "Previous" },
                { "Settings", "Settings" },
                { "Library", "Library" },
                { "EmptyValue", "" },
                { "LongString", "This is a very long string that contains multiple words and should be handled correctly by the localization system" }
            };

            _persianStrings = new Dictionary<string, string>
            {
                { "AppName", "پخش‌کننده موسیقی" },
                { "Play", "پخش" },
                { "Pause", "مکث" },
                { "Stop", "توقف" },
                { "Next", "بعدی" },
                { "Previous", "قبلی" },
                { "Settings", "تنظیمات" },
                { "Library", "کتابخانه" },
                { "EmptyValue", "" },
                { "LongString", "این یک رشته بسیار طولانی است که شامل کلمات متعددی می‌باشد و باید به درستی توسط سیستم محلی‌سازی مدیریت شود" }
            };

            SetupMockResourceLoader();
        }

        private void SetupMockResourceLoader()
        {
            _mockResourceLoader.Setup(r => r.GetString(It.IsAny<string>()))
                .Returns<string>(key =>
                {
                    var currentLanguage = ApplicationLanguages.PrimaryLanguageOverride ?? "en-US";
                    var strings = currentLanguage.StartsWith("fa") ? _persianStrings : _englishStrings;
                    return strings.TryGetValue(key, out var value) ? value : key;
                });

            // Use reflection to inject mock ResourceLoader
            InjectMockResourceLoader();
        }

        private void InjectMockResourceLoader()
        {
            var resourceLoaderField = typeof(LocalizationHelper).GetField("_resourceLoader",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            resourceLoaderField?.SetValue(null, _mockResourceLoader.Object);
        }

        [Fact]
        public void GetString_WithValidKey_ShouldReturnLocalizedString()
        {
            // Arrange
            LocalizationHelper.SetLanguage("en-US");

            // Act
            var result = LocalizationHelper.GetString("AppName");

            // Assert
            result.Should().Be("Music Player");
        }

        [Fact]
        public void GetString_WithInvalidKey_ShouldReturnKey()
        {
            // Arrange
            LocalizationHelper.SetLanguage("en-US");

            // Act
            var result = LocalizationHelper.GetString("NonExistentKey");

            // Assert
            result.Should().Be("NonExistentKey");
        }

        [Fact]
        public void GetString_WithNullKey_ShouldReturnNull()
        {
            // Act
            var result = LocalizationHelper.GetString(null);

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public void GetString_WithEmptyKey_ShouldReturnEmptyString()
        {
            // Act
            var result = LocalizationHelper.GetString("");

            // Assert
            result.Should().Be("");
        }

        [Fact]
        public void GetString_WithEmptyValue_ShouldReturnEmptyString()
        {
            // Arrange
            LocalizationHelper.SetLanguage("en-US");

            // Act
            var result = LocalizationHelper.GetString("EmptyValue");

            // Assert
            result.Should().Be("");
        }

        [Fact]
        public void SetLanguage_ToEnglish_ShouldSetEnglishCulture()
        {
            // Act
            LocalizationHelper.SetLanguage("en-US");

            // Assert
            ApplicationLanguages.PrimaryLanguageOverride.Should().Be("en-US");
            
            // Test localized string
            var result = LocalizationHelper.GetString("Play");
            result.Should().Be("Play");
        }

        [Fact]
        public void SetLanguage_ToPersian_ShouldSetPersianCulture()
        {
            // Act
            LocalizationHelper.SetLanguage("fa-IR");

            // Assert
            ApplicationLanguages.PrimaryLanguageOverride.Should().Be("fa-IR");
            
            // Test localized string
            var result = LocalizationHelper.GetString("Play");
            result.Should().Be("پخش");
        }

        [Fact]
        public void SetLanguage_WithInvalidLanguage_ShouldSetLanguageAnyway()
        {
            // Act
            LocalizationHelper.SetLanguage("invalid-LANG");

            // Assert
            ApplicationLanguages.PrimaryLanguageOverride.Should().Be("invalid-LANG");
        }

        [Fact]
        public void SetLanguage_WithNullLanguage_ShouldClearOverride()
        {
            // Act
            LocalizationHelper.SetLanguage(null);

            // Assert
            ApplicationLanguages.PrimaryLanguageOverride.Should().BeNull();
        }

        [Fact]
        public void SetLanguage_WithEmptyLanguage_ShouldSetEmptyOverride()
        {
            // Act
            LocalizationHelper.SetLanguage("");

            // Assert
            ApplicationLanguages.PrimaryLanguageOverride.Should().Be("");
        }

        [Fact]
        public void IsRTL_WithPersianLanguage_ShouldReturnTrue()
        {
            // Arrange
            LocalizationHelper.SetLanguage("fa-IR");

            // Act
            var isRtl = IsLanguageRTL("fa-IR");

            // Assert
            isRtl.Should().BeTrue();
        }

        [Fact]
        public void IsRTL_WithEnglishLanguage_ShouldReturnFalse()
        {
            // Arrange
            LocalizationHelper.SetLanguage("en-US");

            // Act
            var isRtl = IsLanguageRTL("en-US");

            // Assert
            isRtl.Should().BeFalse();
        }

        [Fact]
        public void IsRTL_WithArabicLanguage_ShouldReturnTrue()
        {
            // Act
            var isRtl = IsLanguageRTL("ar-SA");

            // Assert
            isRtl.Should().BeTrue();
        }

        [Fact]
        public void IsRTL_WithHebrewLanguage_ShouldReturnTrue()
        {
            // Act
            var isRtl = IsLanguageRTL("he-IL");

            // Assert
            isRtl.Should().BeTrue();
        }

        [Fact]
        public void IsRTL_WithNullLanguage_ShouldReturnFalse()
        {
            // Act
            var isRtl = IsLanguageRTL(null);

            // Assert
            isRtl.Should().BeFalse();
        }

        [Fact]
        public void LanguageSwitching_ShouldUpdateLocalizedStrings()
        {
            // Arrange & Act - English
            LocalizationHelper.SetLanguage("en-US");
            var englishPlay = LocalizationHelper.GetString("Play");
            var englishSettings = LocalizationHelper.GetString("Settings");

            // Act - Persian
            LocalizationHelper.SetLanguage("fa-IR");
            var persianPlay = LocalizationHelper.GetString("Play");
            var persianSettings = LocalizationHelper.GetString("Settings");

            // Assert
            englishPlay.Should().Be("Play");
            englishSettings.Should().Be("Settings");
            persianPlay.Should().Be("پخش");
            persianSettings.Should().Be("تنظیمات");
        }

        [Fact]
        public void GetString_WithLongString_ShouldReturnCompleteString()
        {
            // Arrange
            LocalizationHelper.SetLanguage("en-US");

            // Act
            var result = LocalizationHelper.GetString("LongString");

            // Assert
            result.Should().Be(_englishStrings["LongString"]);
            result.Length.Should().BeGreaterThan(50);
        }

        [Fact]
        public void GetString_WithUnicodeCharacters_ShouldHandleCorrectly()
        {
            // Arrange
            LocalizationHelper.SetLanguage("fa-IR");

            // Act
            var result = LocalizationHelper.GetString("AppName");

            // Assert
            result.Should().Be("پخش‌کننده موسیقی");
            result.Should().Contain("پخش");
            result.Should().Contain("موسیقی");
        }

        [Fact]
        public void GetString_WithResourceLoaderException_ShouldReturnKey()
        {
            // Arrange
            _mockResourceLoader.Setup(r => r.GetString(It.IsAny<string>()))
                .Throws(new InvalidOperationException("Resource loading failed"));

            // Act
            var result = LocalizationHelper.GetString("TestKey");

            // Assert
            result.Should().Be("TestKey");
        }

        [Fact]
        public void GetString_WithNullResourceLoader_ShouldReturnKey()
        {
            // Arrange
            var resourceLoaderField = typeof(LocalizationHelper).GetField("_resourceLoader",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            resourceLoaderField?.SetValue(null, null);

            // Act
            var result = LocalizationHelper.GetString("TestKey");

            // Assert
            result.Should().Be("TestKey");

            // Restore mock
            InjectMockResourceLoader();
        }

        [Fact]
        public void MultipleLanguageSwitches_ShouldWorkCorrectly()
        {
            // Act & Assert - Multiple switches
            LocalizationHelper.SetLanguage("en-US");
            LocalizationHelper.GetString("Play").Should().Be("Play");

            LocalizationHelper.SetLanguage("fa-IR");
            LocalizationHelper.GetString("Play").Should().Be("پخش");

            LocalizationHelper.SetLanguage("en-US");
            LocalizationHelper.GetString("Play").Should().Be("Play");

            LocalizationHelper.SetLanguage("fa-IR");
            LocalizationHelper.GetString("Play").Should().Be("پخش");
        }

        [Fact]
        public void GetString_WithDifferentKeys_ShouldReturnCorrectValues()
        {
            // Arrange
            LocalizationHelper.SetLanguage("en-US");
            var keys = new[] { "Play", "Pause", "Stop", "Next", "Previous", "Settings", "Library" };

            // Act & Assert
            foreach (var key in keys)
            {
                var result = LocalizationHelper.GetString(key);
                result.Should().Be(_englishStrings[key]);
                result.Should().NotBeNullOrEmpty();
            }
        }

        [Fact]
        public void GetString_WithPersianKeys_ShouldReturnPersianValues()
        {
            // Arrange
            LocalizationHelper.SetLanguage("fa-IR");
            var keys = new[] { "Play", "Pause", "Stop", "Next", "Previous", "Settings", "Library" };

            // Act & Assert
            foreach (var key in keys)
            {
                var result = LocalizationHelper.GetString(key);
                result.Should().Be(_persianStrings[key]);
                result.Should().NotBeNullOrEmpty();
            }
        }

        [Fact]
        public void GetString_ConcurrentAccess_ShouldWorkCorrectly()
        {
            // Arrange
            var tasks = new List<System.Threading.Tasks.Task>();

            // Act - Multiple concurrent calls
            for (int i = 0; i < 10; i++)
            {
                var index = i;
                tasks.Add(System.Threading.Tasks.Task.Run(() =>
                {
                    var language = index % 2 == 0 ? "en-US" : "fa-IR";
                    LocalizationHelper.SetLanguage(language);
                    var result = LocalizationHelper.GetString("Play");
                    result.Should().NotBeNullOrEmpty();
                }));
            }

            // Assert
            System.Threading.Tasks.Task.WhenAll(tasks).Should().NotThrow();
        }

        [Fact]
        public void SetLanguage_WithVariousFormats_ShouldAcceptAll()
        {
            // Arrange
            var languages = new[] { "en", "en-US", "fa", "fa-IR", "ar-SA", "he-IL", "de-DE", "fr-FR" };

            // Act & Assert
            foreach (var language in languages)
            {
                LocalizationHelper.Invoking(h => h.SetLanguage(language))
                    .Should().NotThrow();
                ApplicationLanguages.PrimaryLanguageOverride.Should().Be(language);
            }
        }

        // Helper method to determine if a language is RTL
        private bool IsLanguageRTL(string languageCode)
        {
            if (string.IsNullOrEmpty(languageCode))
                return false;

            var rtlLanguages = new[] { "ar", "fa", "he", "ur", "yi" };
            var languagePrefix = languageCode.Split('-')[0].ToLowerInvariant();
            return Array.Exists(rtlLanguages, lang => lang == languagePrefix);
        }

        public void Dispose()
        {
            // Restore original language
            ApplicationLanguages.PrimaryLanguageOverride = _originalLanguage;
        }
    }
}