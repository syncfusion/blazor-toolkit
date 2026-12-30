using Microsoft.Extensions.Logging;

namespace Syncfusion.Blazor.Toolkit.Tests.Popup
{
    /// <summary>Records the event ids and messages SfPopup writes, so tests can assert diagnostics 7100–7110.</summary>
    public sealed class PopupTestLogger : ILogger<SfPopup>
    {
        public List<(int EventId, string Message)> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
        {
            return null;
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            ArgumentNullException.ThrowIfNull(formatter);
            Entries.Add((eventId.Id, formatter(state, exception)));
        }
    }
}
