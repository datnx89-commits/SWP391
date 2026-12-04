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
using Microsoft.OpenApi;
using ASM_System.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        // Let services validate inputs and return SRS-compliant MSG-* ApiResponse payloads.
        options.SuppressModelStateInvalidFilter = true;
    });
builder.Services.AddOpenApi();
        options.InvalidModelStateResponseFactory = context =>
        {
            var errorMessage = string.Join(" ", context.ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Invalid request parameter." : e.ErrorMessage));

            return new ContentResult
            {
                StatusCode = StatusCodes.Status400BadRequest,
                ContentType = "text/plain; charset=utf-8",
                Content = string.IsNullOrWhiteSpace(errorMessage) ? "Invalid request." : errorMessage
            };
        };
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "ASM System API",
        Version = "v1",
        Description = "Assignment Management System RESTful API"
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter your JWT token (without 'Bearer ' prefix)."
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});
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
// Repositories
builder.Services.AddScoped<ILecturerClassRepository, LecturerClassRepository>();
builder.Services.AddScoped<ILecturerStudentRepository, LecturerStudentRepository>();
builder.Services.AddScoped<ILecturerAssignmentRepository, LecturerAssignmentRepository>();
builder.Services.AddScoped<ILecturerGroupRepository, LecturerGroupRepository>();

// Services
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddScoped<ILecturerDashboardService, LecturerDashboardService>();
builder.Services.AddScoped<ILecturerClassService, LecturerClassService>();
builder.Services.AddScoped<ILecturerStudentService, LecturerStudentService>();
builder.Services.AddScoped<ILecturerAssignmentService, LecturerAssignmentService>();
builder.Services.AddScoped<ILecturerGroupService, LecturerGroupService>();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler(exceptionApp =>
{
    exceptionApp.Run(async context =>
    {
        var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;
        var message = exception?.InnerException?.Message
            ?? exception?.Message
            ?? "An unexpected error occurred.";

        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "text/plain; charset=utf-8";
        await context.Response.WriteAsync(message);
    });
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "ASM System API v1");
        options.RoutePrefix = "swagger";
    });
    app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
