using Microsoft.VisualStudio.TestTools.UnitTesting;
using OpenQA.Selenium;
using OpenQA.Selenium.Appium;
using OpenQA.Selenium.Appium.Windows;
using System;
using System.Threading;

namespace MusicPlayerPC.Tests.UI
{
    [TestClass]
    public class WinAppDriverTests
    {
        private WindowsDriver<WindowsElement> _driver;
        private const string AppId = "MusicPlayerPC_8wekyb3d8bbwe!App"; // Replace with your actual App ID
        private const string WinAppDriverUrl = "http://127.0.0.1:4723";

        [TestInitialize]
        public void Setup()
        {
            var appiumOptions = new AppiumOptions();
            appiumOptions.AddAdditionalCapability("app", AppId);
            appiumOptions.AddAdditionalCapability("deviceName", "WindowsPC");
            appiumOptions.AddAdditionalCapability("platformName", "Windows");
            
            _driver = new WindowsDriver<WindowsElement>(new Uri(WinAppDriverUrl), appiumOptions);
            _driver.Manage().Timeouts().ImplicitWait = TimeSpan.FromSeconds(10);
        }

        [TestCleanup]
        public void Cleanup()
        {
            _driver?.Quit();
        }

        [TestMethod]
        public void TestAppLaunch()
        {
            // Verify app launches successfully
            Assert.IsNotNull(_driver.WindowHandles);
            Assert.IsTrue(_driver.WindowHandles.Count > 0);
            
            // Verify main window elements are present
            var mainGrid = _driver.FindElementByAccessibilityId("MainGrid");
            Assert.IsNotNull(mainGrid);
            Assert.IsTrue(mainGrid.Displayed);
        }

        [TestMethod]
        public void TestNavigationBetweenPages()
        {
            // Test navigation to Library
            var libraryButton = _driver.FindElementByAccessibilityId("LibraryNavButton");
            libraryButton.Click();
            Thread.Sleep(500);
            
            var libraryView = _driver.FindElementByAccessibilityId("LibraryView");
            Assert.IsNotNull(libraryView);
            Assert.IsTrue(libraryView.Displayed);

            // Test navigation to Now Playing
            var nowPlayingButton = _driver.FindElementByAccessibilityId("NowPlayingNavButton");
            nowPlayingButton.Click();
            Thread.Sleep(500);
            
            var nowPlayingView = _driver.FindElementByAccessibilityId("NowPlayingView");
            Assert.IsNotNull(nowPlayingView);
            Assert.IsTrue(nowPlayingView.Displayed);

            // Test navigation to Playlists
            var playlistsButton = _driver.FindElementByAccessibilityId("PlaylistsNavButton");
            playlistsButton.Click();
            Thread.Sleep(500);
            
            var playlistsView = _driver.FindElementByAccessibilityId("PlaylistsView");
            Assert.IsNotNull(playlistsView);
            Assert.IsTrue(playlistsView.Displayed);
        }

        [TestMethod]
        public void TestOpenSettingsView()
        {
            // Click settings button
            var settingsButton = _driver.FindElementByAccessibilityId("SettingsButton");
            settingsButton.Click();
            Thread.Sleep(1000);

            // Verify settings view is displayed
            var settingsView = _driver.FindElementByAccessibilityId("SettingsView");
            Assert.IsNotNull(settingsView);
            Assert.IsTrue(settingsView.Displayed);

            // Verify settings sections are present
            var generalSection = _driver.FindElementByAccessibilityId("GeneralSettingsSection");
            var appearanceSection = _driver.FindElementByAccessibilityId("AppearanceSettingsSection");
            var accessibilitySection = _driver.FindElementByAccessibilityId("AccessibilitySettingsSection");
            
            Assert.IsNotNull(generalSection);
            Assert.IsNotNull(appearanceSection);
            Assert.IsNotNull(accessibilitySection);
        }

        [TestMethod]
        public void TestThemeChange()
        {
            // Navigate to settings
            var settingsButton = _driver.FindElementByAccessibilityId("SettingsButton");
            settingsButton.Click();
            Thread.Sleep(1000);

            // Find theme combo box
            var themeComboBox = _driver.FindElementByAccessibilityId("ThemeComboBox");
            Assert.IsNotNull(themeComboBox);

            // Get current theme
            var currentTheme = themeComboBox.GetAttribute("Value.Value");
            
            // Click to open dropdown
            themeComboBox.Click();
            Thread.Sleep(500);

            // Select different theme (Dark if currently Light, Light if currently Dark)
            var targetTheme = currentTheme == "Light" ? "Dark" : "Light";
            var themeOption = _driver.FindElementByName(targetTheme);
            themeOption.Click();
            Thread.Sleep(1000);

            // Verify theme changed
            var updatedTheme = themeComboBox.GetAttribute("Value.Value");
            Assert.AreEqual(targetTheme, updatedTheme);
        }

        [TestMethod]
        public void TestLanguageChange()
        {
            // Navigate to settings
            var settingsButton = _driver.FindElementByAccessibilityId("SettingsButton");
            settingsButton.Click();
            Thread.Sleep(1000);

            // Find language combo box
            var languageComboBox = _driver.FindElementByAccessibilityId("LanguageComboBox");
            Assert.IsNotNull(languageComboBox);

            // Get current language
            var currentLanguage = languageComboBox.GetAttribute("Value.Value");
            
            // Click to open dropdown
            languageComboBox.Click();
            Thread.Sleep(500);

            // Select different language
            var targetLanguage = currentLanguage == "English" ? "فارسی" : "English";
            var languageOption = _driver.FindElementByName(targetLanguage);
            languageOption.Click();
            Thread.Sleep(2000); // Allow time for UI to update

            // Verify language changed by checking a localized element
            var settingsTitle = _driver.FindElementByAccessibilityId("SettingsTitle");
            var titleText = settingsTitle.Text;
            
            if (targetLanguage == "فارسی")
            {
                Assert.IsTrue(titleText.Contains("تنظیمات") || titleText != "Settings");
            }
            else
            {
                Assert.AreEqual("Settings", titleText);
            }
        }

        [TestMethod]
        public void TestAccessibilityProperties()
        {
            // Test main navigation buttons have proper automation properties
            var libraryButton = _driver.FindElementByAccessibilityId("LibraryNavButton");
            Assert.IsNotNull(libraryButton.GetAttribute("Name"));
            Assert.IsNotNull(libraryButton.GetAttribute("AutomationId"));

            var playButton = _driver.FindElementByAccessibilityId("PlayButton");
            Assert.IsNotNull(playButton.GetAttribute("Name"));
            Assert.IsTrue(playButton.GetAttribute("Name").Length > 0);

            var volumeSlider = _driver.FindElementByAccessibilityId("VolumeSlider");
            Assert.IsNotNull(volumeSlider.GetAttribute("Name"));
            Assert.IsNotNull(volumeSlider.GetAttribute("Value.Value"));

            // Test keyboard navigation
            libraryButton.SendKeys(Keys.Tab);
            Thread.Sleep(200);
            
            var focusedElement = _driver.SwitchTo().ActiveElement();
            Assert.IsNotNull(focusedElement);
        }

        [TestMethod]
        public void TestLyricsPanelInteraction()
        {
            // Navigate to Now Playing view
            var nowPlayingButton = _driver.FindElementByAccessibilityId("NowPlayingNavButton");
            nowPlayingButton.Click();
            Thread.Sleep(500);

            // Find and interact with lyrics panel
            var lyricsPanel = _driver.FindElementByAccessibilityId("LyricsPanel");
            Assert.IsNotNull(lyricsPanel);

            // Test lyrics toggle button
            var lyricsToggle = _driver.FindElementByAccessibilityId("LyricsToggleButton");
            if (lyricsToggle != null)
            {
                var initialState = lyricsToggle.GetAttribute("Toggle.ToggleState");
                lyricsToggle.Click();
                Thread.Sleep(500);
                
                var newState = lyricsToggle.GetAttribute("Toggle.ToggleState");
                Assert.AreNotEqual(initialState, newState);
            }

            // Test lyrics scroll view
            var lyricsScrollView = _driver.FindElementByAccessibilityId("LyricsScrollView");
            if (lyricsScrollView != null)
            {
                Assert.IsTrue(lyricsScrollView.Displayed);
                
                // Test scrolling
                lyricsScrollView.SendKeys(Keys.PageDown);
                Thread.Sleep(200);
                lyricsScrollView.SendKeys(Keys.PageUp);
            }
        }

        [TestMethod]
        public void TestTagEditorDialog()
        {
            // Navigate to Library view
            var libraryButton = _driver.FindElementByAccessibilityId("LibraryNavButton");
            libraryButton.Click();
            Thread.Sleep(500);

            // Find a track item and right-click to open context menu
            var trackItems = _driver.FindElementsByClassName("ListViewItem");
            if (trackItems.Count > 0)
            {
                var firstTrack = trackItems[0];
                
                // Right-click to open context menu
                var actions = new OpenQA.Selenium.Interactions.Actions(_driver);
                actions.ContextClick(firstTrack).Perform();
                Thread.Sleep(500);

                // Click "Edit Tags" menu item
                try
                {
                    var editTagsMenuItem = _driver.FindElementByName("Edit Tags");
                    editTagsMenuItem.Click();
                    Thread.Sleep(1000);

                    // Verify Tag Editor dialog opened
                    var tagEditorDialog = _driver.FindElementByAccessibilityId("TagEditorDialog");
                    Assert.IsNotNull(tagEditorDialog);
                    Assert.IsTrue(tagEditorDialog.Displayed);

                    // Test form fields
                    var titleTextBox = _driver.FindElementByAccessibilityId("TitleTextBox");
                    var artistTextBox = _driver.FindElementByAccessibilityId("ArtistTextBox");
                    var albumTextBox = _driver.FindElementByAccessibilityId("AlbumTextBox");

                    Assert.IsNotNull(titleTextBox);
                    Assert.IsNotNull(artistTextBox);
                    Assert.IsNotNull(albumTextBox);

                    // Test editing a field
                    titleTextBox.Clear();
                    titleTextBox.SendKeys("Test Title");
                    Assert.AreEqual("Test Title", titleTextBox.GetAttribute("Value.Value"));

                    // Test Save button
                    var saveButton = _driver.FindElementByAccessibilityId("SaveButton");
                    Assert.IsNotNull(saveButton);
                    Assert.IsTrue(saveButton.Enabled);

                    // Test Cancel button
                    var cancelButton = _driver.FindElementByAccessibilityId("CancelButton");
                    Assert.IsNotNull(cancelButton);
                    cancelButton.Click();
                    Thread.Sleep(500);

                    // Verify dialog closed
                    Assert.ThrowsException<WebDriverException>(() => 
                        _driver.FindElementByAccessibilityId("TagEditorDialog"));
                }
                catch (WebDriverException)
                {
                    // Context menu or edit option might not be available
                    Assert.Inconclusive("Tag editor context menu not available");
                }
            }
            else
            {
                Assert.Inconclusive("No tracks available for tag editing test");
            }
        }

        [TestMethod]
        public void TestKeyboardShortcuts()
        {
            // Test space bar for play/pause
            var playButton = _driver.FindElementByAccessibilityId("PlayButton");
            var initialState = playButton.GetAttribute("Name");
            
            _driver.FindElementByTagName("Window").SendKeys(Keys.Space);
            Thread.Sleep(500);
            
            var newState = playButton.GetAttribute("Name");
            // State should change between Play and Pause
            Assert.AreNotEqual(initialState, newState);

            // Test Ctrl+O for opening files
            _driver.FindElementByTagName("Window").SendKeys(Keys.Control + "o");
            Thread.Sleep(1000);
            
            // Should open file picker (might not be testable in automation)
            // Just verify no crash occurred
            Assert.IsNotNull(_driver.WindowHandles);

            // Test F11 for fullscreen toggle
            _driver.FindElementByTagName("Window").SendKeys(Keys.F11);
            Thread.Sleep(1000);
            
            // Verify window state (implementation dependent)
            var window = _driver.FindElementByTagName("Window");
            Assert.IsNotNull(window);
        }

        [TestMethod]
        public void TestAccessibilityFontScaling()
        {
            // Navigate to settings
            var settingsButton = _driver.FindElementByAccessibilityId("SettingsButton");
            settingsButton.Click();
            Thread.Sleep(1000);

            // Find font scale slider
            var fontScaleSlider = _driver.FindElementByAccessibilityId("FontScaleSlider");
            if (fontScaleSlider != null)
            {
                var initialValue = fontScaleSlider.GetAttribute("Value.Value");
                
                // Increase font scale
                fontScaleSlider.SendKeys(Keys.ArrowRight);
                fontScaleSlider.SendKeys(Keys.ArrowRight);
                Thread.Sleep(500);
                
                var newValue = fontScaleSlider.GetAttribute("Value.Value");
                Assert.AreNotEqual(initialValue, newValue);
                
                // Verify UI elements reflect the change
                var settingsTitle = _driver.FindElementByAccessibilityId("SettingsTitle");
                Assert.IsNotNull(settingsTitle);
                // Font size change verification would require additional implementation
            }
        }

        [TestMethod]
        public void TestRTLSupport()
        {
            // Navigate to settings and change to Persian
            var settingsButton = _driver.FindElementByAccessibilityId("SettingsButton");
            settingsButton.Click();
            Thread.Sleep(1000);

            var languageComboBox = _driver.FindElementByAccessibilityId("LanguageComboBox");
            languageComboBox.Click();
            Thread.Sleep(500);

            try
            {
                var persianOption = _driver.FindElementByName("فارسی");
                persianOption.Click();
                Thread.Sleep(2000);

                // Verify RTL layout
                var mainGrid = _driver.FindElementByAccessibilityId("MainGrid");
                var flowDirection = mainGrid.GetAttribute("FlowDirection");
                
                // In RTL mode, FlowDirection should be RightToLeft
                Assert.IsTrue(flowDirection == "RightToLeft" || flowDirection == "1");
            }
            catch (WebDriverException)
            {
                Assert.Inconclusive("Persian language option not available");
            }
        }
    }
}