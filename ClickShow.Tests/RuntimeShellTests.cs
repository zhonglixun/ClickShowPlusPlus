using ClickShow.Utility;
using Xunit;

namespace ClickShow.Tests
{
    public sealed class RuntimeShellTests
    {
        [Theory]
        [InlineData("  \"D:\\My Apps\\ClickShow.exe\" --silent", @"D:\My Apps\ClickShow.exe")]
        [InlineData(@"D:\My Apps\ClickShow.exe --SILENT ", @"D:\My Apps\ClickShow.exe")]
        [InlineData("ClickShow.exe", "ClickShow.exe")]
        [InlineData("\"unterminated", null)]
        [InlineData("  ", null)]
        public void StartupCommandAcceptsCurrentAndLegacyFormats(string command, string expected)
        {
            Assert.Equal(expected, AutoStartStore.Executable(command));
        }

        [Fact]
        public void TrayLimitPreservesShortTextAndDoesNotSplitASurrogatePair()
        {
            var prefix = new string('a', 125);
            Assert.Equal(prefix + "🔍", ClickShowRuntime.LimitTrayText(prefix + "🔍"));
            Assert.Equal(prefix + "…", ClickShowRuntime.LimitTrayText(prefix + "🔍 more"));
            Assert.Equal(127, ClickShowRuntime.LimitTrayText(new string('a', 128)).Length);
        }
    }
}
