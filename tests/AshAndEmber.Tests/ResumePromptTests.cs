using AshAndEmber.Cli;
using Xunit;

namespace AshAndEmber.Tests;

/// <summary>
/// Resume-prompt safety: only an explicit refusal may abandon a saved run.
/// Background: five playtest runs were silently deleted when piped input
/// (e.g. "quit", EOF) answered the "Continue? (yes/no)" prompt as "not yes".
/// Answers arrive already trimmed + lowercased by the caller.
/// </summary>
public class ResumePromptTests
{
    [Theory]
    [InlineData("n")]
    [InlineData("no")]
    [InlineData("abandon")]
    public void ExplicitRefusalsAbandon(string answer)
    {
        Assert.True(Program.ShouldAbandonRun(answer));
    }

    [Theory]
    [InlineData("y")]
    [InlineData("yes")]
    public void ClearContinuationsDoNotAbandon(string answer)
    {
        Assert.False(Program.ShouldAbandonRun(answer));
    }

    [Theory]
    [InlineData(null)]          // EOF at the prompt.
    [InlineData("")]            // Empty line.
    [InlineData("quit")]        // A game command meant for the play loop.
    [InlineData("look")]
    [InlineData("maybe")]
    [InlineData("nah")]         // Slang, but not explicit enough to delete a run.
    [InlineData("no thanks")]
    public void EverythingElseContinues(string? answer)
    {
        Assert.False(Program.ShouldAbandonRun(answer));
    }

    [Theory]
    [InlineData("--quiet")]
    [InlineData("-q")]
    [InlineData("--QUIET")]
    [InlineData("-Q")]
    public void QuietFlagRecognized(string flag)
    {
        Assert.True(Program.QuietRequested(new[] { flag }));
    }

    [Fact]
    public void QuietFlagIsPositionIndependent()
    {
        Assert.True(Program.QuietRequested(new[] { "look", "--quiet" }));
    }

    [Theory]
    [InlineData("-qq")]              // prefix, not the flag
    [InlineData("--quieter")]
    [InlineData("")]
    public void QuietAbsentByDefault(string flag)
    {
        Assert.False(Program.QuietRequested(new[] { flag }));
    }

    [Fact]
    public void QuietAbsentWithNoArgsOrOtherFlags()
    {
        Assert.False(Program.QuietRequested(System.Array.Empty<string>()));
        Assert.False(Program.QuietRequested(new[] { "--simulate", "300" }));
    }
}