using System.Text;
using Avalonia.Logging;
using Serilog.Events;
using AvaloniaLogEventLevel = Avalonia.Logging.LogEventLevel;
using SerilogLogEventLevel = Serilog.Events.LogEventLevel;

namespace OLEDSaver.Logging;

internal sealed class SerilogAvaloniaSink : ILogSink
{
    public bool IsEnabled(AvaloniaLogEventLevel level, string area) =>
        level is AvaloniaLogEventLevel.Warning or AvaloniaLogEventLevel.Error or AvaloniaLogEventLevel.Fatal;

    public void Log(AvaloniaLogEventLevel level, string area, object? source, string messageTemplate)
    {
        if (IsEnabled(level, area))
            Write(level, area, source, messageTemplate, []);
    }

    public void Log(
        AvaloniaLogEventLevel level,
        string area,
        object? source,
        string messageTemplate,
        params object?[] propertyValues)
    {
        if (IsEnabled(level, area))
            Write(level, area, source, messageTemplate, propertyValues);
    }

    private static void Write(
        AvaloniaLogEventLevel level,
        string area,
        object? source,
        string messageTemplate,
        object?[] propertyValues)
    {
        var logger = Serilog.Log.ForContext(source?.GetType() ?? typeof(SerilogAvaloniaSink))
            .ForContext("AvaloniaArea", area);
        logger.Write(MapLevel(level), "{AvaloniaMessage}", FormatMessage(messageTemplate, propertyValues));
    }

    private static SerilogLogEventLevel MapLevel(AvaloniaLogEventLevel level) => level switch
    {
        AvaloniaLogEventLevel.Warning => SerilogLogEventLevel.Warning,
        AvaloniaLogEventLevel.Error => SerilogLogEventLevel.Error,
        AvaloniaLogEventLevel.Fatal => SerilogLogEventLevel.Fatal,
        _ => SerilogLogEventLevel.Information,
    };

    private static string FormatMessage(string messageTemplate, object?[] propertyValues)
    {
        var message = new StringBuilder(messageTemplate.Length);
        var valueIndex = 0;

        for (var index = 0; index < messageTemplate.Length; index++)
        {
            var character = messageTemplate[index];
            if (character == '{' && index + 1 < messageTemplate.Length && messageTemplate[index + 1] == '{')
            {
                message.Append('{');
                index++;
            }
            else if (character == '{')
            {
                var closingBrace = messageTemplate.IndexOf('}', index + 1);
                if (closingBrace < 0)
                {
                    message.Append(character);
                    continue;
                }

                message.Append(valueIndex < propertyValues.Length ? propertyValues[valueIndex]?.ToString() : null);
                valueIndex++;
                index = closingBrace;
            }
            else if (character == '}' && index + 1 < messageTemplate.Length && messageTemplate[index + 1] == '}')
            {
                message.Append('}');
                index++;
            }
            else
                message.Append(character);
        }

        return message.ToString();
    }
}