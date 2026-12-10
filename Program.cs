
var builder = WebApplication.CreateBuilder(args);

// Register controller-based APIs.
builder.Services.AddControllers();

// Register standardized API error responses.
builder.Services.AddProblemDetails();

var app = builder.Build();

// Global exception handling.
app.UseExceptionHandler();

// Generate problem details for empty error responses.
app.UseStatusCodePages();

// Enable HTTPS redirection.
app.UseHttpsRedirection();

// Register controller endpoints.
app.MapControllers();

// Start the application.
app.Run();

/* var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/", () => "Hello World!");

app.Run(); */

