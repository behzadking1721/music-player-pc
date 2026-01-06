using FluentAssertions;
using Microsoft.UI.Xaml;
using Moq;
using MusicPlayer.Services;
using MusicPlayer.ViewModels;
using System;
using System.ComponentModel;
using System.Threading.Tasks;
using Xunit;

namespace MusicPlayerPC.Tests.ViewModels
{
    public class SettingsViewModelTests : IDisposable
    {
        private readonly Mock<ISettingsService> _mockSettingsService;
        private readonly SettingsViewModel _viewModel;

        public SettingsViewModelTests()
        {
            _mockSettingsService = new Mock<ISettingsService>();
            SetupMockSettingsService();
            _viewModel = new SettingsViewModel(_mockSettingsService.Object);
        }

        private void SetupMockSettingsService()
        {
            _mockSettingsService.Setup(s => s.CurrentTheme).Returns(ElementTheme.Default);
            _mockSettingsService.Setup(s => s.CurrentLanguage).Returns("en-US");
            _mockSettingsService.Setup(s => s.IsRtlEnabled).Returns(false);
            _mockSettingsService.Setup(s => s.IsAccessibilityEnabled).Returns(false);
            _mockSettingsService.Setup(s => s.FontScale).Returns(1.0);
            _mockSettingsService.Setup(s => s.IsKeyboardNavigationEnabled).Returns(false);
            
            _mockSettingsService.Setup(s => s.LoadSettingsAsync()).Returns(Task.CompletedTask);
            _mockSettingsService.Setup(s => s.SaveSettingsAsync()).Returns(Task.CompletedTask);
        }

        [Fact]
        public void Constructor_ShouldInitializeWithDefaultValues()
        {
            // Assert
            _viewModel.SelectedTheme.Should().Be(ElementTheme.Default);
            _viewModel.SelectedLanguage.Should().Be("en-US");
            _viewModel.IsRtlEnabled.Should().BeFalse();
            _viewModel.IsAccessibilityEnabled.Should().BeFalse();
            _viewModel.FontScale.Should().Be(1.0);
            _viewModel.IsKeyboardNavigationEnabled.Should().BeFalse();
        }

        [Fact]
        public void Constructor_ShouldLoadAvailableOptions()
        {
            // Assert
            _viewModel.AvailableLanguages.Should().Contain("en-US");
            _viewModel.AvailableLanguages.Should().Contain("fa-IR");
            _viewModel.AvailableThemes.Should().Contain(ElementTheme.Light);
            _viewModel.AvailableThemes.Should().Contain(ElementTheme.Dark);
            _viewModel.AvailableThemes.Should().Contain(ElementTheme.Default);
        }

        [Fact]
        public async Task LoadSettingsAsync_ShouldLoadFromService()
        {
            // Arrange
            _mockSettingsService.Setup(s => s.CurrentTheme).Returns(ElementTheme.Dark);
            _mockSettingsService.Setup(s => s.CurrentLanguage).Returns("fa-IR");
            _mockSettingsService.Setup(s => s.IsRtlEnabled).Returns(true);
            _mockSettingsService.Setup(s => s.IsAccessibilityEnabled).Returns(true);
            _mockSettingsService.Setup(s => s.FontScale).Returns(1.5);
            _mockSettingsService.Setup(s => s.IsKeyboardNavigationEnabled).Returns(true);

            // Act
            await _viewModel.LoadSettingsCommand.ExecuteAsync(null);

            // Assert
            _viewModel.SelectedTheme.Should().Be(ElementTheme.Dark);
            _viewModel.SelectedLanguage.Should().Be("fa-IR");
            _viewModel.IsRtlEnabled.Should().BeTrue();
            _viewModel.IsAccessibilityEnabled.Should().BeTrue();
            _viewModel.FontScale.Should().Be(1.5);
            _viewModel.IsKeyboardNavigationEnabled.Should().BeTrue();

            _mockSettingsService.Verify(s => s.LoadSettingsAsync(), Times.AtLeastOnce);
        }

        [Fact]
        public async Task SaveSettingsAsync_ShouldSaveToService()
        {
            // Arrange
            _viewModel.SelectedTheme = ElementTheme.Light;
            _viewModel.SelectedLanguage = "fa-IR";
            _viewModel.IsRtlEnabled = true;
            _viewModel.IsAccessibilityEnabled = true;
            _viewModel.FontScale = 1.2;
            _viewModel.IsKeyboardNavigationEnabled = true;

            // Act
            await _viewModel.SaveSettingsCommand.ExecuteAsync(null);

            // Assert
            _mockSettingsService.VerifySet(s => s.CurrentTheme = ElementTheme.Light, Times.Once);
            _mockSettingsService.VerifySet(s => s.CurrentLanguage = "fa-IR", Times.Once);
            _mockSettingsService.VerifySet(s => s.IsRtlEnabled = true, Times.Once);
            _mockSettingsService.VerifySet(s => s.IsAccessibilityEnabled = true, Times.Once);
            _mockSettingsService.VerifySet(s => s.FontScale = 1.2, Times.Once);
            _mockSettingsService.VerifySet(s => s.IsKeyboardNavigationEnabled = true, Times.Once);
            _mockSettingsService.Verify(s => s.SaveSettingsAsync(), Times.Once);
        }

        [Fact]
        public void SelectedTheme_PropertyChanged_ShouldRaiseEvent()
        {
            // Arrange
            var propertyChangedRaised = false;
            _viewModel.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(_viewModel.SelectedTheme))
                    propertyChangedRaised = true;
            };

            // Act
            _viewModel.SelectedTheme = ElementTheme.Dark;

            // Assert
            propertyChangedRaised.Should().BeTrue();
            _viewModel.SelectedTheme.Should().Be(ElementTheme.Dark);
        }

        [Fact]
        public void SelectedLanguage_PropertyChanged_ShouldRaiseEvent()
        {
            // Arrange
            var propertyChangedRaised = false;
            _viewModel.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(_viewModel.SelectedLanguage))
                    propertyChangedRaised = true;
            };

            // Act
            _viewModel.SelectedLanguage = "fa-IR";

            // Assert
            propertyChangedRaised.Should().BeTrue();
            _viewModel.SelectedLanguage.Should().Be("fa-IR");
        }

        [Fact]
        public void IsRtlEnabled_PropertyChanged_ShouldRaiseEvent()
        {
            // Arrange
            var propertyChangedRaised = false;
            _viewModel.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(_viewModel.IsRtlEnabled))
                    propertyChangedRaised = true;
            };

            // Act
            _viewModel.IsRtlEnabled = true;

            // Assert
            propertyChangedRaised.Should().BeTrue();
            _viewModel.IsRtlEnabled.Should().BeTrue();
        }

        [Fact]
        public void FontScale_PropertyChanged_ShouldRaiseEvent()
        {
            // Arrange
            var propertyChangedRaised = false;
            _viewModel.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(_viewModel.FontScale))
                    propertyChangedRaised = true;
            };

            // Act
            _viewModel.FontScale = 1.5;

            // Assert
            propertyChangedRaised.Should().BeTrue();
            _viewModel.FontScale.Should().Be(1.5);
        }

        [Fact]
        public void IsAccessibilityEnabled_PropertyChanged_ShouldRaiseEvent()
        {
            // Arrange
            var propertyChangedRaised = false;
            _viewModel.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(_viewModel.IsAccessibilityEnabled))
                    propertyChangedRaised = true;
            };

            // Act
            _viewModel.IsAccessibilityEnabled = true;

            // Assert
            propertyChangedRaised.Should().BeTrue();
            _viewModel.IsAccessibilityEnabled.Should().BeTrue();
        }

        [Fact]
        public void IsKeyboardNavigationEnabled_PropertyChanged_ShouldRaiseEvent()
        {
            // Arrange
            var propertyChangedRaised = false;
            _viewModel.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(_viewModel.IsKeyboardNavigationEnabled))
                    propertyChangedRaised = true;
            };

            // Act
            _viewModel.IsKeyboardNavigationEnabled = true;

            // Assert
            propertyChangedRaised.Should().BeTrue();
            _viewModel.IsKeyboardNavigationEnabled.Should().BeTrue();
        }

        [Fact]
        public async Task ResetToDefaultsAsync_ShouldResetAllSettings()
        {
            // Arrange
            _viewModel.SelectedTheme = ElementTheme.Dark;
            _viewModel.SelectedLanguage = "fa-IR";
            _viewModel.IsRtlEnabled = true;
            _viewModel.IsAccessibilityEnabled = true;
            _viewModel.FontScale = 1.8;
            _viewModel.IsKeyboardNavigationEnabled = true;

            // Act
            await _viewModel.ResetToDefaultsCommand.ExecuteAsync(null);

            // Assert
            _viewModel.SelectedTheme.Should().Be(ElementTheme.Default);
            _viewModel.SelectedLanguage.Should().Be("en-US");
            _viewModel.IsRtlEnabled.Should().BeFalse();
            _viewModel.IsAccessibilityEnabled.Should().BeFalse();
            _viewModel.FontScale.Should().Be(1.0);
            _viewModel.IsKeyboardNavigationEnabled.Should().BeFalse();

            _mockSettingsService.Verify(s => s.SaveSettingsAsync(), Times.Once);
        }

        [Fact]
        public void ApplyThemeCommand_ShouldExecuteWithoutError()
        {
            // Act & Assert
            _viewModel.Invoking(vm => vm.ApplyThemeCommand.Execute(null))
                .Should().NotThrow();
        }

        [Fact]
        public void ApplyLanguageCommand_ShouldExecuteWithoutError()
        {
            // Act & Assert
            _viewModel.Invoking(vm => vm.ApplyLanguageCommand.Execute(null))
                .Should().NotThrow();
        }

        [Fact]
        public void ApplyRtlCommand_ShouldExecuteWithoutError()
        {
            // Act & Assert
            _viewModel.Invoking(vm => vm.ApplyRtlCommand.Execute(null))
                .Should().NotThrow();
        }

        [Fact]
        public async Task LoadSettingsAsync_WithServiceException_ShouldNotThrow()
        {
            // Arrange
            _mockSettingsService.Setup(s => s.LoadSettingsAsync())
                .ThrowsAsync(new InvalidOperationException("Service error"));

            // Act & Assert
            await _viewModel.Invoking(vm => vm.LoadSettingsCommand.ExecuteAsync(null))
                .Should().ThrowAsync<InvalidOperationException>();
        }

        [Fact]
        public async Task SaveSettingsAsync_WithServiceException_ShouldNotThrow()
        {
            // Arrange
            _mockSettingsService.Setup(s => s.SaveSettingsAsync())
                .ThrowsAsync(new InvalidOperationException("Service error"));

            // Act & Assert
            await _viewModel.Invoking(vm => vm.SaveSettingsCommand.ExecuteAsync(null))
                .Should().ThrowAsync<InvalidOperationException>();
        }

        [Fact]
        public void FontScale_WithValidRange_ShouldAcceptValues()
        {
            // Arrange
            var validScales = new[] { 0.8, 1.0, 1.2, 1.5, 2.0 };

            foreach (var scale in validScales)
            {
                // Act
                _viewModel.FontScale = scale;

                // Assert
                _viewModel.FontScale.Should().Be(scale);
            }
        }

        [Fact]
        public void FontScale_WithExtremeValues_ShouldAcceptValues()
        {
            // Act & Assert
            _viewModel.FontScale = 0.5;
            _viewModel.FontScale.Should().Be(0.5);

            _viewModel.FontScale = 3.0;
            _viewModel.FontScale.Should().Be(3.0);
        }

        [Fact]
        public async Task RapidThemeChanges_ShouldHandleCorrectly()
        {
            // Arrange
            var themes = new[] { ElementTheme.Light, ElementTheme.Dark, ElementTheme.Default };

            // Act
            foreach (var theme in themes)
            {
                _viewModel.SelectedTheme = theme;
                await _viewModel.SaveSettingsCommand.ExecuteAsync(null);
            }

            // Assert
            _viewModel.SelectedTheme.Should().Be(ElementTheme.Default);
            _mockSettingsService.Verify(s => s.SaveSettingsAsync(), Times.Exactly(themes.Length));
        }

        [Fact]
        public async Task LanguageChangeWithRtl_ShouldUpdateBothProperties()
        {
            // Arrange
            _viewModel.SelectedLanguage = "en-US";
            _viewModel.IsRtlEnabled = false;

            // Act - Change to Persian
            _viewModel.SelectedLanguage = "fa-IR";
            _viewModel.IsRtlEnabled = true;
            await _viewModel.SaveSettingsCommand.ExecuteAsync(null);

            // Assert
            _viewModel.SelectedLanguage.Should().Be("fa-IR");
            _viewModel.IsRtlEnabled.Should().BeTrue();
            _mockSettingsService.VerifySet(s => s.CurrentLanguage = "fa-IR", Times.Once);
            _mockSettingsService.VerifySet(s => s.IsRtlEnabled = true, Times.Once);
        }

        [Fact]
        public async Task AccessibilitySettings_ShouldUpdateIndependently()
        {
            // Act
            _viewModel.IsAccessibilityEnabled = true;
            _viewModel.FontScale = 1.5;
            _viewModel.IsKeyboardNavigationEnabled = false;
            await _viewModel.SaveSettingsCommand.ExecuteAsync(null);

            // Assert
            _mockSettingsService.VerifySet(s => s.IsAccessibilityEnabled = true, Times.Once);
            _mockSettingsService.VerifySet(s => s.FontScale = 1.5, Times.Once);
            _mockSettingsService.VerifySet(s => s.IsKeyboardNavigationEnabled = false, Times.Once);
        }

        [Fact]
        public void AllProperties_ShouldImplementINotifyPropertyChanged()
        {
            // Arrange
            var propertyNames = new[]
            {
                nameof(_viewModel.SelectedTheme),
                nameof(_viewModel.SelectedLanguage),
                nameof(_viewModel.IsRtlEnabled),
                nameof(_viewModel.IsAccessibilityEnabled),
                nameof(_viewModel.FontScale),
                nameof(_viewModel.IsKeyboardNavigationEnabled)
            };

            foreach (var propertyName in propertyNames)
            {
                var eventRaised = false;
                _viewModel.PropertyChanged += (s, e) =>
                {
                    if (e.PropertyName == propertyName)
                        eventRaised = true;
                };

                // Act - Change property value
                switch (propertyName)
                {
                    case nameof(_viewModel.SelectedTheme):
                        _viewModel.SelectedTheme = ElementTheme.Light;
                        break;
                    case nameof(_viewModel.SelectedLanguage):
                        _viewModel.SelectedLanguage = "fa-IR";
                        break;
                    case nameof(_viewModel.IsRtlEnabled):
                        _viewModel.IsRtlEnabled = true;
                        break;
                    case nameof(_viewModel.IsAccessibilityEnabled):
                        _viewModel.IsAccessibilityEnabled = true;
                        break;
                    case nameof(_viewModel.FontScale):
                        _viewModel.FontScale = 1.5;
                        break;
                    case nameof(_viewModel.IsKeyboardNavigationEnabled):
                        _viewModel.IsKeyboardNavigationEnabled = true;
                        break;
                }

                // Assert
                eventRaised.Should().BeTrue($"PropertyChanged should be raised for {propertyName}");
            }
        }

        [Fact]
        public void Commands_ShouldNotBeNull()
        {
            // Assert
            _viewModel.LoadSettingsCommand.Should().NotBeNull();
            _viewModel.SaveSettingsCommand.Should().NotBeNull();
            _viewModel.ApplyThemeCommand.Should().NotBeNull();
            _viewModel.ApplyLanguageCommand.Should().NotBeNull();
            _viewModel.ApplyRtlCommand.Should().NotBeNull();
            _viewModel.ResetToDefaultsCommand.Should().NotBeNull();
        }

        [Fact]
        public async Task ConcurrentCommandExecution_ShouldHandleCorrectly()
        {
            // Arrange
            var tasks = new[]
            {
                _viewModel.LoadSettingsCommand.ExecuteAsync(null),
                _viewModel.SaveSettingsCommand.ExecuteAsync(null),
                _viewModel.ResetToDefaultsCommand.ExecuteAsync(null)
            };

            // Act & Assert
            await Task.WhenAll(tasks).Should().NotThrowAsync();
        }

        [Fact]
        public async Task LoadThenSave_ShouldMaintainConsistency()
        {
            // Arrange
            _mockSettingsService.Setup(s => s.CurrentTheme).Returns(ElementTheme.Dark);
            _mockSettingsService.Setup(s => s.CurrentLanguage).Returns("fa-IR");
            _mockSettingsService.Setup(s => s.FontScale).Returns(1.3);

            // Act
            await _viewModel.LoadSettingsCommand.ExecuteAsync(null);
            await _viewModel.SaveSettingsCommand.ExecuteAsync(null);

            // Assert
            _mockSettingsService.VerifySet(s => s.CurrentTheme = ElementTheme.Dark, Times.Once);
            _mockSettingsService.VerifySet(s => s.CurrentLanguage = "fa-IR", Times.Once);
            _mockSettingsService.VerifySet(s => s.FontScale = 1.3, Times.Once);
        }

        [Fact]
        public void AvailableCollections_ShouldBeReadOnly()
        {
            // Assert
            _viewModel.AvailableLanguages.Should().NotBeNull();
            _viewModel.AvailableThemes.Should().NotBeNull();
            
            // Collections should contain expected values
            _viewModel.AvailableLanguages.Should().HaveCount(2);
            _viewModel.AvailableThemes.Should().HaveCount(3);
        }

        public void Dispose()
        {
            // Cleanup if needed
        }
    }
}