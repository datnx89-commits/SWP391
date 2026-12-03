using ASM_System.API.Services;
using ASM_System.Application.DTOs.Common;
using ASM_System.Application.Interfaces.IRepositories;
using ASM_System.Application.Interfaces.IServices;
using ASM_System.Infrastructure.DbContext;
using ASM_System.Infrastructure.Implement.Repositories;
using ASM_System.Infrastructure.Implement.Services;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        // Let services validate inputs and return SRS-compliant MSG-* ApiResponse payloads.
        options.SuppressModelStateInvalidFilter = true;
    });
builder.Services.AddOpenApi();
builder.Services.AddHttpContextAccessor();

// Database Context
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Common Services
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();

// Admin Module Repositories & Services (AnLN)
builder.Services.AddScoped<IAdminSettingRepository, AdminSettingRepository>();
builder.Services.AddScoped<IAdminSettingService, AdminSettingService>();
builder.Services.AddScoped<IAdminAssignmentTemplateRepository, AdminAssignmentTemplateRepository>();
builder.Services.AddScoped<IAdminAssignmentTemplateService, AdminAssignmentTemplateService>();
builder.Services.AddScoped<IAdminClassRepository, AdminClassRepository>();
builder.Services.AddScoped<IAdminClassService, AdminClassService>();

var app = builder.Build();

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var feature = context.Features.Get<IExceptionHandlerFeature>();
        var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
        if (feature?.Error is not null)
        {
            logger.LogError(feature.Error, "Unhandled exception on {Method} {Path}", context.Request.Method, context.Request.Path);
        }

        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(
            ApiResponse<object?>.Fail(
                StatusCodes.Status500InternalServerError,
                "MSG-SYS-01",
                "An unexpected error occurred. Please try again later."));
    });
});

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
