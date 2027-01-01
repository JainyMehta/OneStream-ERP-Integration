using ERPIntegrationService.Interfaces;

namespace ERPIntegrationService.Factories;

public class ParserFactory : IParserFactory
{
    private readonly Dictionary<string, IFileParser> _parsers;

    public ParserFactory(IEnumerable<IFileParser> parsers)
    {
        _parsers = new Dictionary<string, IFileParser>(
            StringComparer.OrdinalIgnoreCase);

        foreach (var parser in parsers)
        {
            if (string.IsNullOrWhiteSpace(parser.SupportedFormat))
            {
                throw new InvalidOperationException(
                    "Parser supported format is missing.");
            }

            if (!_parsers.TryAdd(
                parser.SupportedFormat.Trim(), parser))
            {
                throw new InvalidOperationException(
                    $"Duplicate parser registration for format " +
                    $"'{parser.SupportedFormat}'.");
            }
        }
    }

    public IFileParser GetParser(string fileFormat)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileFormat);

        if (_parsers.TryGetValue(
            fileFormat.Trim(), out var parser))
        {
            return parser;
        }

        throw new NotSupportedException(
            $"File format '{fileFormat}' is not supported.");
    }
}