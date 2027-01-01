using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace ERPIntegrationService.Models;

public class ConversionRequest
{
    [Required]
    public IFormFile File { get; set; } = null!;

    [Required]
    public string ErpSystem { get; set; } = string.Empty;

    [Required]
    public string FileFormat { get; set; } = string.Empty;

    [Required]
    public string Entity { get; set; } = string.Empty;

    [Required]
    public string Scenario { get; set; } = string.Empty;

    [Required]
    public string Period { get; set; } = string.Empty;

    [Required]
    public string MappingProfile { get; set; } = string.Empty;

    [Required]
    public string OutputFormat { get; set; } = "CSV";

    public string? BatchId { get; set; }
}