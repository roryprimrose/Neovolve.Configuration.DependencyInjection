namespace Neovolve.Configuration.DependencyInjection.IntegrationTests;

using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

/// <summary>
///     Captures log entries written by the test host so integration tests can assert that configuration change logging
///     produces the expected output.
/// </summary>
public sealed class LogCapture : ILoggerProvider
{
    private readonly ConcurrentQueue<CapturedLogEntry> _entries = new();

    public ILogger CreateLogger(string categoryName)
    {
        return new Logger(categoryName, _entries);
    }

    public IReadOnlyList<CapturedLogEntry> GetEntries()
    {
        return _entries.ToArray();
    }

    public IReadOnlyList<CapturedLogEntry> GetEntriesSince(int previousCount)
    {
        return _entries.ToArray().Skip(previousCount).ToList();
    }

    public int Count => _entries.Count;

    public void Dispose()
    {
    }

    private sealed class Logger : ILogger
    {
        private readonly string _categoryName;
        private readonly ConcurrentQueue<CapturedLogEntry> _entries;

        public Logger(string categoryName, ConcurrentQueue<CapturedLogEntry> entries)
        {
            _categoryName = categoryName;
            _entries = entries;
        }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull
        {
            return null;
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            _entries.Enqueue(new CapturedLogEntry(_categoryName, logLevel, eventId, formatter(state, exception)));
        }
    }
}

public sealed record CapturedLogEntry(string Category, LogLevel LogLevel, EventId EventId, string Message);
