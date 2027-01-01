using ERPIntegrationService.Interfaces;
using ERPIntegrationService.Services;
using ERPIntegrationService.Parsers;
using ERPIntegrationService.Factories;

var builder = WebApplication.CreateBuilder(args);

// Register controllers and error handling.
builder.Services.AddControllers();
builder.Services.AddProblemDetails();

// Register file parsers.
builder.Services.AddScoped<IFileParser, CsvParser>();

// Register parser factory.
builder.Services.AddScoped<IParserFactory, ParserFactory>();

// Register mapping services.
builder.Services.AddScoped<IMappingProfileLoader, MappingProfileLoader>();
builder.Services.AddScoped<IMappingService, MappingService>();

// Register CSV export service.
builder.Services.AddScoped<ICsvExportService, CsvExportService>();

// Register conversion service.
builder.Services.AddScoped<IConversionService, ConversionService>();

var app = builder.Build();

// Configure HTTP request pipeline.
app.UseExceptionHandler();
app.UseStatusCodePages();

// app.UseHttpsRedirection(); // Disabled for local POC.

app.MapControllers();

app.Run();