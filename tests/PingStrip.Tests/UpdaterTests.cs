using System;
using System.IO;
using System.Text;
using Xunit;

namespace PingStrip.Tests;

public class UpdaterTests
{
    [Theory]
    [InlineData("https://github.com/darajoukar/PingStrip/releases/tag/v1.10.2", "1.10.2")]
    [InlineData("https://github.com/darajoukar/PingStrip/releases/tag/v2.0.0-beta", null)]
    [InlineData("https://github.com/darajoukar/PingStrip/releases", null)]
    [InlineData("https://github.com/someone/PingStrip/releases/tag/v9.0.0", null)]
    [InlineData("https://example.com/darajoukar/PingStrip/releases/tag/v9.0.0", null)]
    [InlineData("http://github.com/darajoukar/PingStrip/releases/tag/v9.0.0", null)]
    [InlineData(null, null)]
    public void Only_a_release_of_this_project_counts(string? address, string? expected) =>
        Assert.Equal(expected, Updater.ParseRelease(address == null ? null : new Uri(address))?.ToString());

    [Theory]
    [InlineData("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad  PingStrip.exe\n", true)]
    [InlineData("BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD  PingStrip.exe\r\n", true)]
    [InlineData("aa7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad  PingStrip.exe\n", false)]
    [InlineData("<html>", false)]
    [InlineData("", false)]
    public void Download_has_to_match_its_checksum(string checksum, bool expected) =>
        Assert.Equal(expected, Updater.MatchesChecksum(Encoding.ASCII.GetBytes("abc"), checksum));

    [Fact]
    public void Rejected_download_is_reported_instead_of_ending_the_program() =>
        Assert.True(Updater.IsExpected(new InvalidDataException()));

    [Fact]
    public void Replacing_keeps_the_old_program_until_the_cleanup()
    {
        InFolder(program =>
        {
            File.WriteAllText(program + ".new", "new");
            using (new FileStream(program, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete))
            {
                Updater.Replace(program, program + ".new");
                Assert.Equal("new", File.ReadAllText(program));
            }
            Assert.Equal(2, Directory.GetFiles(Path.GetDirectoryName(program)!).Length);

            Assert.True(Updater.DeleteLeftovers(program));

            Assert.Equal(new[] { program }, Directory.GetFiles(Path.GetDirectoryName(program)!));
        });
    }

    [Fact]
    public void Failed_replacing_restores_the_old_program()
    {
        InFolder(program =>
        {
            Assert.Throws<FileNotFoundException>(() => Updater.Replace(program, program + ".missing"));
            Assert.Equal("old", File.ReadAllText(program));
        });
    }

    private static void InFolder(Action<string> test)
    {
        string folder = Path.Combine(Path.GetTempPath(), "PingStrip-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            string program = Path.Combine(folder, "PingStrip.exe");
            File.WriteAllText(program, "old");
            test(program);
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }
}
