using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Media;
using System.Xml.Linq;
using ClickShow.UI;
using ClickShow.Utility;
using Xunit;

namespace ClickShow.Tests
{
    public sealed class ThemePaletteTests
    {
        private static readonly XName Key = XNamespace.Get("http://schemas.microsoft.com/winfx/2006/xaml") + "Key";

        private static Dictionary<string, XElement> Theme(string name) =>
            XDocument.Load(Path.Combine(TestPaths.RepositoryRoot, "ClickShow", "Themes", name + ".xaml"))
                .Root.Elements().Where(e => e.Attribute(Key) != null)
                .ToDictionary(e => (string)e.Attribute(Key));

        [Fact]
        public void SwitchingThemesKeepsTheSameResourceTypes()
        {
            var light = Theme("Light");
            var dark = Theme("Dark");
            Assert.Equal(light.Keys.OrderBy(k => k), dark.Keys.OrderBy(k => k));
            foreach (var pair in light)
                Assert.Equal(pair.Value.Name, dark[pair.Key].Name);
        }

        [Theory]
        [InlineData(19045, true, false, false, "")]
        [InlineData(22000, true, false, true, "1029:1")]
        [InlineData(22000, false, false, false, "1029:0")]
        [InlineData(22621, true, false, true, "38:2")]
        [InlineData(26100, true, false, true, "38:2")]
        [InlineData(26100, false, false, false, "38:1")]
        [InlineData(26100, true, true, false, "38:1")]
        public void BackdropRespectsWindowsVersionAndPreferences(int build, bool transparency,
            bool highContrast, bool expected, string expectedCall)
        {
            var calls = new List<string>();
            var active = DwmHelper.SetBackdrop(build, transparency, highContrast, (attribute, value) =>
            {
                calls.Add($"{attribute}:{value}");
                return true;
            });
            Assert.Equal(expected, active);
            Assert.Equal(expectedCall, string.Join(",", calls));
        }

        [Fact]
        public void RejectedMicaKeepsAnOpaqueSurfaceWithoutTryingAcrylic()
        {
            var calls = new List<int>();
            var active = DwmHelper.SetBackdrop(22621, true, false, (attribute, value) =>
            {
                Assert.Equal(38, attribute);
                calls.Add(value);
                return false;
            });
            Assert.Equal(new[] { 2 }, calls);
            Assert.False(active);
            Assert.Equal("RestingSurface", DwmHelper.SurfaceKey(active, true, false));
        }

        [Fact]
        public void ReturningToTheWindowExposesOnlyAnAvailableBackdrop()
        {
            Assert.Equal("RestingSurface", DwmHelper.SurfaceKey(true, false, false));
            Assert.Equal("ShellSurface", DwmHelper.SurfaceKey(true, true, false));
            Assert.Equal("RestingSurface", DwmHelper.SurfaceKey(false, true, false));
            Assert.Equal("RestingSurface", DwmHelper.SurfaceKey(false, false, false));
            Assert.Equal("Bg", DwmHelper.SurfaceKey(true, true, true));
            Assert.Equal("Bg", DwmHelper.SurfaceKey(false, false, true));
        }

        [Theory]
        [InlineData("Light")]
        [InlineData("Dark")]
        public void RestingSurfaceIsOpaqueAndKeepsSecondaryTextLegible(string name)
        {
            var theme = Theme(name);
            var color = (Color)ColorConverter.ConvertFromString((string)theme["RestingSurface"].Attribute("Color"));
            Assert.Equal(255, color.A);
            Assert.Equal(color.R, color.G);
            Assert.Equal(color.G, color.B);
            foreach (var key in new[] { "TextPrimary", "TextSecondary", "TextTertiary" })
                CheckContrast((Color)ColorConverter.ConvertFromString((string)theme[key].Attribute("Color")), color);
        }

        [Theory]
        [InlineData("Light", "#EBF9E9", "#F9FDF8")]
        [InlineData("Dark", "#202020", "#2B2B2B")]
        public void OnlySettingsCardsTintTheBackdrop(string name, string backdrop, string expectedCard)
        {
            var theme = Theme(name);
            Color Brush(string key) => (Color)ColorConverter.ConvertFromString((string)theme[key].Attribute("Color"));
            Assert.Equal(0, Brush("ShellSurface").A);
            foreach (var key in new[] { "Bg", "CardSurface", "InputBg" })
                Assert.Equal(255, Brush(key).A);

            var card = Theme("FluentStyles")["Card"];
            Assert.Equal("{DynamicResource SettingsCardFill}", (string)card.Elements()
                .Single(e => (string)e.Attribute("Property") == "Background").Attribute("Value"));
            var fill = Brush("SettingsCardFill");
            var bg = (Color)ColorConverter.ConvertFromString(backdrop);
            byte Mix(byte under, byte over) => (byte)Math.Round(under + (over - under) * fill.A / 255d);
            var actual = Color.FromRgb(Mix(bg.R, fill.R), Mix(bg.G, fill.G), Mix(bg.B, fill.B));
            Assert.Equal((Color)ColorConverter.ConvertFromString(expectedCard), actual);
            CheckContrast(Brush("TextPrimary"), actual);
            CheckContrast(Brush("TextSecondary"), actual);
        }

        [Theory]
        [InlineData(true, "#3B82F6")]
        [InlineData(false, "#60A5FA")]
        public void TechBlueControlsMatchTheOriginalPreset(bool light, string expected)
        {
            var theme = Theme(light ? "Light" : "Dark");
            Color Surface(string key) => (Color)ColorConverter.ConvertFromString((string)theme[key].Attribute("Color"));
            var preset = AccentPalette.Find("TechBlue");
            var accent = light ? preset.Light : preset.Dark;
            var palette = AccentPalette.ForInterface(accent, Surface("Bg"), Surface("ControlFace"), light);
            Assert.Equal((Color)ColorConverter.ConvertFromString(expected), palette.Control);
            Assert.Equal(accent, Surface("Accent"));
            Assert.Equal(palette.Control, Surface("AccentControl"));
            Assert.Equal(palette.Action, Surface("AccentAction"));
            Assert.Equal(palette.Ink, Surface("AccentInk"));
            Assert.Equal(palette.Soft, Surface("AccentSoft"));
            Assert.Equal(palette.Wash, Surface("AccentWash"));
            Assert.Equal(palette.Hover, Surface("AccentHover"));
            Assert.Equal(light ? Colors.White : Colors.Black, Surface("AccentForeground"));
            Assert.Equal("AccentControl", NoticeVisuals.ColorResourceKey(NoticeSeverity.Info));
        }

        [Fact]
        public void PrimaryButtonsShareTheOriginalTypographyAndUseAReadableFill()
        {
            var styles = Theme("FluentStyles");
            string Setter(string style, string property) => (string)styles[style].Elements()
                .SingleOrDefault(e => (string)e.Attribute("Property") == property)?.Attribute("Value");
            Assert.Equal("{StaticResource FluentButtonBase}", (string)styles["PrimaryButton"].Attribute("BasedOn"));
            Assert.Equal("14", Setter("PrimaryButton", "FontSize") ?? Setter("FluentButtonBase", "FontSize"));
            Assert.Equal("SemiBold", Setter("PrimaryButton", "FontWeight"));
            Assert.Equal("{DynamicResource AccentAction}", Setter("PrimaryButton", "Background"));
            Assert.Equal("{DynamicResource AccentForeground}", Setter("PrimaryButton", "Foreground"));
        }

        [Fact]
        public void NavigationAndSegmentedChoicesShareTextAndGlyphColors()
        {
            var styles = Theme("FluentStyles");
            foreach (var key in new[] { "NavItem", "SegItem" })
                Assert.Equal("{StaticResource ChoiceItem}", (string)styles[key].Attribute("BasedOn"));

            var selected = styles["ChoiceItem"].Descendants()
                .Single(e => (string)e.Attribute("Property") == "IsChecked" && (string)e.Attribute("Value") == "True");
            string Brush(string property) => (string)selected.Elements()
                .Single(e => (string)e.Attribute("Property") == property).Attribute("Value");
            Assert.Equal("{DynamicResource AccentInk}", Brush("Foreground"));
            Assert.Equal("{DynamicResource AccentControl}", Brush("BorderBrush"));
            Assert.Equal("{DynamicResource AccentControl}", (string)Theme("Glyphs")["GlyphDetail"]
                .Elements().Single(e => (string)e.Attribute("Property") == "Stroke").Attribute("Value"));
        }

        [Theory]
        [InlineData("#00000000", false)]
        [InlineData("#FF151515", true)]
        [InlineData("#FF3B82F6", false)]
        [InlineData("#80FF00FF", false)]
        [InlineData("#E0000000", true)]
        public void PickerReadoutIncludesTheVisibleBacking(string value, bool white)
        {
            var color = (Color)ColorConverter.ConvertFromString(value);
            var ink = AccentPalette.PreviewForeground(color, Color.FromRgb(237, 237, 237));
            Assert.Equal(white ? Colors.White : Colors.Black, ink.Color);
        }

        [Fact]
        public void NearNeutralCustomColorsStayNeutralWhenMadeReadable()
        {
            var palette = AccentPalette.ForInterface(Color.FromRgb(255, 254, 254), Colors.White, Colors.White, true);
            Assert.InRange(Math.Abs(palette.Ink.R - palette.Ink.B), 0, 3);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void TextHasContrastOnSelectedAndNeutralSurfaces(bool light)
        {
            var theme = Theme(light ? "Light" : "Dark");
            Color Surface(string key) => (Color)ColorConverter.ConvertFromString((string)theme[key].Attribute("Color"));
            var samples = AccentPalette.All.Select(p => light ? p.Light : p.Dark)
                .Concat(new[] { Colors.Black, Colors.White, Colors.Yellow, Colors.Blue, Colors.Gray });
            foreach (var accent in samples)
            {
                var palette = AccentPalette.ForInterface(accent, Surface("Bg"), Surface("ControlFace"), light);
                CheckContrast(palette.Control, Surface("Bg"), 3);
                CheckContrast(palette.Control, Surface("ControlFace"), 3);
                CheckContrast(palette.Control, palette.Soft, 3);
                CheckContrast(palette.Hover, Surface("ControlFace"), 3);
                CheckContrast(palette.Action, Surface("ControlFace"));
                CheckContrast(palette.Action, Surface("AccentForeground"));
                foreach (var state in new[] { "ControlHover", "ControlPressed" })
                {
                    var tint = Surface(state);
                    byte Mix(byte channel, byte overlay) =>
                        (byte)Math.Round(channel + (overlay - channel) * tint.A / 255d);
                    var fill = palette.Action;
                    CheckContrast(Surface("AccentForeground"), Color.FromRgb(
                        Mix(fill.R, tint.R), Mix(fill.G, tint.G), Mix(fill.B, tint.B)));
                }
                CheckContrast(palette.Ink, palette.Soft);
                CheckContrast(palette.Ink, Surface("ControlFace"));
                CheckContrast(palette.Ink, Surface("CardSurface"));
            }
        }

        private static void CheckContrast(Color ink, Color surface, double minimum = 4.5)
        {
            var a = AccentPalette.Luminance(ink);
            var b = AccentPalette.Luminance(surface);
            var ratio = (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
            Assert.True(ratio >= minimum, $"{ink} on {surface} has contrast {ratio:0.00}");
        }
    }
}
