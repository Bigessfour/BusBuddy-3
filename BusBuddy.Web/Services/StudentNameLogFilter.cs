using Serilog.Core;
using Serilog.Events;

namespace BusBuddy.Web.Services;

/// <summary>Redacts likely student-name fragments from log output.</summary>
public sealed class StudentNameLogFilter : ILogEventFilter
{
    public bool IsEnabled(LogEvent logEvent)
    {
        var rendered = logEvent.RenderMessage();
        if (rendered.Contains("StudentName", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return true;
    }
}