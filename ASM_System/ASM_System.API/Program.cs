using System.Text.Json.Serialization;
using ASM_System.API.Handlers;
using ASM_System.API.Services;
using ASM_System.Application.Interfaces.IRepositories;
using ASM_System.Application.Interfaces.IServices;
using ASM_System.Infrastructure;
using ASM_System.Infrastructure.DbContext;
using ASM_System.Infrastructure.Implement.Repositories;
using ASM_System.Infrastructure.Implement.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers(options =>
    {
        options.Filters.Add<LecturerModelStateValidationFilter>();
    })
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    })
    .ConfigureApiBehaviorOptions(options =>
    {
        // Let services validate inputs and return SRS-compliant MSG-* payloads (LecturerModelStateValidationFilter handles Lecturer binding errors).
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
builder.Services.AddExceptionHandler<ExceptionToApiResponseHandler>();
builder.Services.AddAuthentication("Bearer")
    .AddScheme<AuthenticationSchemeOptions, BearerJwtAuthenticationHandler>("Bearer", null);
builder.Services.AddAuthorization();

// Infrastructure (DbContext, Auth/Account, User repositories & services)
builder.Services.AddInfrastructure(builder.Configuration);

// Common Services
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddSingleton<IClock, ASM_System.Infrastructure.Implement.Services.SystemClock>();
builder.Services.AddSingleton<IFileStorage, DiskFileStorage>();

// Admin Module Repositories & Services (AnLN)
builder.Services.AddScoped<IAdminSettingRepository, AdminSettingRepository>();
builder.Services.AddScoped<IAdminSettingService, AdminSettingService>();
builder.Services.AddScoped<IAdminAssignmentTemplateRepository, AdminAssignmentTemplateRepository>();
builder.Services.AddScoped<IAdminAssignmentTemplateService, AdminAssignmentTemplateService>();
builder.Services.AddScoped<IAdminClassRepository, AdminClassRepository>();
builder.Services.AddScoped<IAdminClassService, AdminClassService>();

// Lecturer Module Repositories & Services (Thonghb)
builder.Services.AddScoped<ILecturerClassRepository, LecturerClassRepository>();
builder.Services.AddScoped<ILecturerStudentRepository, LecturerStudentRepository>();
builder.Services.AddScoped<ILecturerAssignmentRepository, LecturerAssignmentRepository>();
builder.Services.AddScoped<ILecturerGroupRepository, LecturerGroupRepository>();
builder.Services.AddScoped<ILecturerDashboardService, LecturerDashboardService>();
builder.Services.AddScoped<ILecturerClassService, LecturerClassService>();
builder.Services.AddScoped<ILecturerStudentService, LecturerStudentService>();
builder.Services.AddScoped<ILecturerAssignmentService, LecturerAssignmentService>();
builder.Services.AddScoped<ILecturerGroupService, LecturerGroupService>();

// Submission, Grading & Peer Evaluation Services (DatNX)
builder.Services.AddScoped<ISubmissionService, SubmissionService>();
builder.Services.AddScoped<IPeerVoteService, PeerVoteService>();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (db.Database.IsRelational())
        await db.Database.MigrateAsync();
}

app.UseExceptionHandler(_ => { });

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
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

public partial class Program;

internal sealed class LecturerModelStateValidationFilter : IActionFilter
{
    public void OnActionExecuting(ActionExecutingContext context)
    {
        var path = context.HttpContext.Request.Path;
        if (!path.StartsWithSegments("/api/v1/lecturer")
            || path.StartsWithSegments("/api/v1/lecturer/submissions")
            || context.ModelState.IsValid)
        {
            return;
        }

        var errorMessage = string.Join(" ", context.ModelState.Values
            .SelectMany(v => v.Errors)
            .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Invalid request parameter." : e.ErrorMessage));

        context.Result = new ContentResult
        {
            StatusCode = StatusCodes.Status400BadRequest,
            ContentType = "text/plain; charset=utf-8",
            Content = string.IsNullOrWhiteSpace(errorMessage) ? "Invalid request." : errorMessage
        };
    }

    public void OnActionExecuted(ActionExecutedContext context)
    {
    }
}
