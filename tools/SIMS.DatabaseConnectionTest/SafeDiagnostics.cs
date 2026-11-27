using Microsoft.Extensions.Logging;

namespace SIMS.DatabaseConnectionTest;

internal sealed class SafeDiagnostics : ILoggerProvider
{
    private readonly HashSet<string> _events = new(StringComparer.Ordinal);

    internal string[] Events
    {
        get { lock (_events) return _events.Order(StringComparer.Ordinal).ToArray(); }
    }

    public ILogger CreateLogger(string categoryName) => new SafeLogger(this, categoryName);
    public void Dispose() { }

    private sealed class SafeLogger(SafeDiagnostics owner, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel level) => level >= LogLevel.Warning;

        public void Log<TState>(LogLevel level, EventId eventId, TState state,
            Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(level)) return;
            lock (owner._events)
                owner._events.Add($"{category}:EventId={eventId.Id}:Level={level}");
            // Do not invoke formatter: state/exception can contain personal data.
        }
    }
}
