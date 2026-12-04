using ASM_System.API.Services;
using ASM_System.Application.DTOs.Common;
using ASM_System.Application.Interfaces.IRepositories;
using ASM_System.Application.Interfaces.IServices;
using ASM_System.Infrastructure.Implement.Repositories;
using ASM_System.Infrastructure.Implement.Services;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.OpenApi;
using ASM_System.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        // Let services validate inputs and return SRS-compliant MSG-* ApiResponse payloads.
        options.SuppressModelStateInvalidFilter = true;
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

// Common Services
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddInfrastructure(builder.Configuration);

// Admin Module Repositories & Services (AnLN)
builder.Services.AddScoped<IAdminSettingRepository, AdminSettingRepository>();
builder.Services.AddScoped<IAdminSettingService, AdminSettingService>();
builder.Services.AddScoped<IAdminAssignmentTemplateRepository, AdminAssignmentTemplateRepository>();
builder.Services.AddScoped<IAdminAssignmentTemplateService, AdminAssignmentTemplateService>();
builder.Services.AddScoped<IAdminClassRepository, AdminClassRepository>();
builder.Services.AddScoped<IAdminClassService, AdminClassService>();

// Lecturer Module Repositories & Services
builder.Services.AddScoped<ILecturerClassRepository, LecturerClassRepository>();
builder.Services.AddScoped<ILecturerStudentRepository, LecturerStudentRepository>();
builder.Services.AddScoped<ILecturerAssignmentRepository, LecturerAssignmentRepository>();
builder.Services.AddScoped<ILecturerGroupRepository, LecturerGroupRepository>();
builder.Services.AddScoped<ILecturerDashboardService, LecturerDashboardService>();
builder.Services.AddScoped<ILecturerClassService, LecturerClassService>();
builder.Services.AddScoped<ILecturerStudentService, LecturerStudentService>();
builder.Services.AddScoped<ILecturerAssignmentService, LecturerAssignmentService>();
builder.Services.AddScoped<ILecturerGroupService, LecturerGroupService>();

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
