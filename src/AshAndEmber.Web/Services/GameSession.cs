using AshAndEmber.Core;

namespace AshAndEmber.Web.Services;

/// <summary>
/// Thin UI seam over <see cref="AppController"/>: components only talk to this,
/// never to the game controller directly. That keeps the web UI replaceable
/// (e.g. by a real HTTP API later) without touching Core or the CLI.
/// Scoped = one session per browser circuit (single-player, local saves).
/// </summary>
public sealed class GameSession
{
    private readonly AppController _app;
    private bool _initialized;

    public GameSession()
    {
        _app = new AppController();
        // A saved run loaded at startup needs an explicit Continue/Abandon
        // decision, mirroring the CLI resume prompt.
        ResumeNeeded = _app.HasActiveRun;
    }

    public bool ResumeNeeded { get; private set; }
    public List<Line> Log { get; } = new();

    public MetaState Meta => _app.Meta;
    public RunController? Run => _app.Run;
    public bool HasActiveRun => _app.HasActiveRun;
    public bool ShouldQuit => _app.ShouldQuit;

    public void Initialize()
    {
        if (_initialized) return;
        _initialized = true;
        Log.AddRange(_app.Banner());
    }

    public IReadOnlyList<Line> SendCommand(string raw)
    {
        var lines = _app.Execute(raw);
        Log.AddRange(lines);
        return lines;
    }

    public void ContinueRun() => ResumeNeeded = false;

    public void AbandonRun()
    {
        _app.AbandonRun();
        ResumeNeeded = false;
        Log.Add(new Line("You leave the saved descent to the dark. (Run abandoned.)", LineKind.Info));
    }
}
