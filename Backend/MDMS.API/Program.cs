using System.Text.Json;
using MDMS.API.Middleware;

var builder = WebApplication.CreateBuilder(args);

// ConnectionStrings:DefaultConnection is loaded automatically from
// User Secrets (in Development) and environment variables (ConnectionStrings__DefaultConnection).
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseStatusCodePages(async statusCodeContext =>
{
    var response = statusCodeContext.HttpContext.Response;
    if (response.StatusCode == StatusCodes.Status404NotFound && !response.HasStarted)
    {
        response.ContentType = "application/json";
        var payload = JsonSerializer.Serialize(new
        {
            status = StatusCodes.Status404NotFound,
            title = "Not Found",
            detail = "The requested endpoint was not found.",
            traceId = statusCodeContext.HttpContext.TraceIdentifier
        });
        await response.WriteAsync(payload);
    }
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
