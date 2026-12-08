namespace RefineryAgent.Infrastructure.Claude;

/// <summary>Adds up token usage for one run of the app (registered as a singleton).</summary>
public sealed class ClaudeUsageTracker
{
    private long _calls, _input, _output;

    public long Calls => Interlocked.Read(ref _calls);
    public long InputTokens => Interlocked.Read(ref _input);
    public long OutputTokens => Interlocked.Read(ref _output);

    internal void Record(int? input, int? output)
    {
        Interlocked.Increment(ref _calls);
        Interlocked.Add(ref _input, input ?? 0);
        Interlocked.Add(ref _output, output ?? 0);
    }
}