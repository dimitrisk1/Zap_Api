using Zippopotam.Application;
using Zippopotam.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "Zippopotam API v1");
    });
}

app.UseExceptionHandler(errorApp => errorApp.Run(async context =>
{
    var problemDetailsService = context.RequestServices.GetRequiredService<IProblemDetailsService>();
    context.Response.StatusCode = StatusCodes.Status500InternalServerError;
    await problemDetailsService.WriteAsync(new ProblemDetailsContext { HttpContext = context });
}));

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
