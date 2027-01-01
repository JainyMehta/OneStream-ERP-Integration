namespace ERPIntegrationService.Interfaces;

public interface IParserFactory
{
    IFileParser GetParser(string fileFormat);
}