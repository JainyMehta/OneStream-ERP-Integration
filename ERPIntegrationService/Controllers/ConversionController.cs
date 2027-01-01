using ERPIntegrationService.Interfaces;
using ERPIntegrationService.Models;
using Microsoft.AspNetCore.Mvc;

namespace ERPIntegrationService.Controllers;

[ApiController]
[Route("api/files")]
public class ConversionController : ControllerBase
{
    private readonly IConversionService _conversionService;

    public ConversionController(
        IConversionService conversionService)
    {
        _conversionService = conversionService;
    }

    [HttpPost("convert")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(10 * 1024 * 1024)]
    public async Task<IActionResult> Convert(
        [FromForm] ConversionRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            // 1. Execute the complete conversion.
            ConversionResult result =
                await _conversionService.ConvertAsync(
                    request,
                    cancellationToken);

            // 2. Return conversion metadata.
            Response.Headers["X-Batch-Id"] =
                result.BatchId;

            Response.Headers["X-Source-Record-Count"] =
                result.SourceRecordCount.ToString(
                    System.Globalization.CultureInfo.InvariantCulture);

            Response.Headers["X-Converted-Record-Count"] =
                result.ConvertedRecordCount.ToString(
                    System.Globalization.CultureInfo.InvariantCulture);

            // 3. Return the generated CSV file.
            return File(
                result.FileContent,
                result.ContentType,
                result.FileName);
        }
        catch (ArgumentException)
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid conversion request",
                detail: "One or more conversion parameters are invalid.");
        }
        catch (InvalidDataException)
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid conversion data",
                detail: "The uploaded data or mapping configuration is invalid.");
        }
        catch (NotSupportedException)
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Unsupported file format",
                detail: "The requested input or output format is not supported.");
        }
        catch (FileNotFoundException)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Mapping profile not found",
                detail: "The requested mapping profile could not be located.");
        }
    }
}