
using Microsoft.AspNetCore.Mvc;

namespace ERPIntegrationService.Controllers;

[ApiController]
[Route("api/files")]
public class FileController : ControllerBase
{
    [HttpPost("echo")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(10 * 1024 * 1024)]
    public async Task<IActionResult> Echo(
        [FromForm] IFormFile file,
        CancellationToken cancellationToken)
    {
        // Step 1: Check whether a file was uploaded.
        if (file == null || file.Length == 0)
        {
            return BadRequest(new
            {
                message = "Please upload a valid non-empty file."
            });
        }

        // Step 2: Read the uploaded file into memory.
        using var memoryStream = new MemoryStream();

        await file.CopyToAsync(
            memoryStream,
            cancellationToken);

        // Step 3: Convert the stream into a byte array.
        byte[] fileBytes = memoryStream.ToArray();

        // Step 4: Extract a safe download filename.
        string fileName = Path.GetFileName(
            file.FileName.Replace('\\', '/'));

        // Step 5: Return the original file.
        return File(
            fileBytes,
            "application/octet-stream",
            fileName);
    }
}
