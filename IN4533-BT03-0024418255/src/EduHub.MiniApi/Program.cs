using System.Threading.RateLimiting;
using EduHub.MiniApi;
using EduHub.MiniApi.Caching;
using EduHub.MiniApi.Data;
using EduHub.MiniApi.Rules;
using Microsoft.AspNetCore.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Missing ConnectionStrings:Default");
builder.Services.AddNpgsqlDataSource(connectionString);
builder.Services.AddScoped<IEduHubRepository, NpgsqlEduHubRepository>();

builder.Services.AddStackExchangeRedisCache(o =>
{
    o.Configuration = builder.Configuration.GetConnectionString("Redis");
    o.InstanceName = "eduhub:";
});
builder.Services.AddScoped<CourseService>();

const string CorsPolicy = "EduHubWeb";
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(o => o.AddPolicy(CorsPolicy, p => p
    .WithOrigins(allowedOrigins)
    .WithMethods("GET", "POST", "PATCH")
    .WithHeaders("Content-Type")
    .WithExposedHeaders("X-Cache")
    .SetPreflightMaxAge(TimeSpan.FromMinutes(10))));

builder.Services.AddProblemDetails();
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddFixedWindowLimiter("writes", l =>
    {
        l.PermitLimit = builder.Configuration.GetValue("RateLimiting:PermitLimit", 5);
        l.Window = TimeSpan.FromSeconds(builder.Configuration.GetValue("RateLimiting:WindowSeconds", 60));
        l.QueueLimit = 0;
    });
    o.OnRejected = async (context, _) =>
    {
        var http = context.HttpContext;
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
            http.Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString();

        await http.RequestServices.GetRequiredService<IProblemDetailsService>().WriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            ProblemDetails =
            {
                Type = "https://tools.ietf.org/html/rfc6585#section-4",
                Title = "Too Many Requests",
                Status = StatusCodes.Status429TooManyRequests,
                Detail = "Too many write requests. Please wait and try again.",
            },
        });
    };
});

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseCors(CorsPolicy);
app.UseRateLimiter();

var api = app.MapGroup("/api/v1");

// GET /api/v1/courses  ->  200 + header X-Cache: HIT | MISS
api.MapGet("/courses", async (CourseService courses, HttpContext http, CancellationToken ct) =>
{
    var result = await courses.GetCoursesAsync(ct);
    http.Response.Headers["X-Cache"] = result.FromCache ? "HIT" : "MISS";
    return Results.Ok(result.Courses);
});

// POST /api/v1/courses/{courseId}/registrations  ->  201 | 400 | 404 | 409 | 429
api.MapPost("/courses/{courseId:int}/registrations", async (int courseId, CreateRegistrationRequest body,
    IEduHubRepository repo, CourseService courses, CancellationToken ct) =>
{
    if (body.MemberId <= 0)
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["memberId"] = ["memberId must be a positive integer."],
        });

    var seats = await repo.GetSeatsAsync(courseId, ct);
    if (seats is null)
        return NotFound($"Course {courseId} does not exist.");
    if (!await repo.MemberExistsAsync(body.MemberId, ct))
        return NotFound($"Member {body.MemberId} does not exist.");
    if (!RegistrationRules.HasSeat(seats.Capacity, seats.Active))
        return Conflict("Course is full", $"Course {courseId} has no seats left.");

    var created = await repo.CreateRegistrationAsync(body.MemberId, courseId, ct);
    if (created is null)
        return Conflict("Duplicate registration",
            $"Member {body.MemberId} has already registered for course {courseId}.");

    await courses.InvalidateAsync(ct);
    return Results.Created($"/api/v1/registrations/{created.Id}", created);
}).RequireRateLimiting("writes");

// PATCH /api/v1/registrations/{id}  body {"status":"confirmed"|"cancelled"}  ->  200 | 400 | 404 | 409 | 429
api.MapPatch("/registrations/{id:int}", async (int id, UpdateStatusRequest body,
    IEduHubRepository repo, CourseService courses, CancellationToken ct) =>
{
    if (!RegistrationRules.IsValidTargetStatus(body.Status))
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["status"] = ["status must be 'confirmed' or 'cancelled'."],
        });

    var current = await repo.GetRegistrationAsync(id, ct);
    if (current is null)
        return NotFound($"Registration {id} does not exist.");
    if (!RegistrationRules.CanChangeStatus(current.Status, body.Status!))
        return Conflict("Invalid status change", $"Registration {id} cannot change from '{current.Status}' to '{body.Status}'.");

    await repo.UpdateStatusAsync(id, body.Status!, ct);
    await courses.InvalidateAsync(ct);
    return Results.Ok(current with { Status = body.Status! });
}).RequireRateLimiting("writes");

app.Run();

static IResult NotFound(string detail) =>
    Results.Problem(title: "Not Found", detail: detail, statusCode: StatusCodes.Status404NotFound,
        type: "https://tools.ietf.org/html/rfc9110#section-15.5.5");

static IResult Conflict(string title, string detail) =>
    Results.Problem(title: title, detail: detail, statusCode: StatusCodes.Status409Conflict,
        type: "https://tools.ietf.org/html/rfc9110#section-15.5.10");

// Lets the test project use WebApplicationFactory<Program>.
public partial class Program { }
