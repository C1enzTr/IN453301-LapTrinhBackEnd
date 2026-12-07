using System.Net;
using System.Net.Http.Json;
using EduHub.MiniApi.Tests.Support;

namespace EduHub.MiniApi.Tests.Integration;

/// <summary>Integration tests through HTTP with ApiFactory (no real PostgreSQL or Redis).</summary>
public class ApiTests
{
    private static HttpRequestMessage BuildPreflight(string origin) =>
        new(HttpMethod.Options, "/api/v1/courses/1/registrations")
        {
            Headers =
            {
                { "Origin", origin },
                { "Access-Control-Request-Method", "POST" },
                { "Access-Control-Request-Headers", "content-type" },
            },
        };

    [Fact]
    public async Task GetCourses_DocHaiLan_LanDauMissLanHaiHitVaChiTruyVanDbMotLan()
    {
        // Arrange
        await using var factory = new ApiFactory();
        var client = factory.CreateClient();

        // Act
        var first = await client.GetAsync("/api/v1/courses");
        var second = await client.GetAsync("/api/v1/courses");

        // Assert
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal("MISS", first.Headers.GetValues("X-Cache").Single());
        Assert.Equal("HIT", second.Headers.GetValues("X-Cache").Single());
        Assert.Equal(1, factory.Repository.CoursesQueryCount);
    }

    [Fact]
    public async Task PostRegistration_ThanhCong_XoaCacheVaCapNhatSoDangKy()
    {
        // Arrange
        await using var factory = new ApiFactory();
        var client = factory.CreateClient();
        var before = await client.GetFromJsonAsync<List<CourseDto>>("/api/v1/courses");

        // Act
        var post = await client.PostAsJsonAsync("/api/v1/courses/4/registrations", new { memberId = 5 });
        var after = await client.GetAsync("/api/v1/courses");

        // Assert
        Assert.Equal(HttpStatusCode.Created, post.StatusCode);
        Assert.Equal("MISS", after.Headers.GetValues("X-Cache").Single());
        var courses = await after.Content.ReadFromJsonAsync<List<CourseDto>>();
        Assert.Equal(before!.Single(c => c.Id == 4).Registered + 1, courses!.Single(c => c.Id == 4).Registered);
    }

    [Fact]
    public async Task PatchRegistration_ChuyenSangCancelled_XoaCache()
    {
        // Arrange
        await using var factory = new ApiFactory();
        var client = factory.CreateClient();
        var post = await client.PostAsJsonAsync("/api/v1/courses/4/registrations", new { memberId = 5 });
        var created = await post.Content.ReadFromJsonAsync<RegistrationDto>();
        await client.GetAsync("/api/v1/courses"); // warm cache

        // Act
        var patch = await client.PatchAsJsonAsync($"/api/v1/registrations/{created!.Id}", new { status = "cancelled" });
        var after = await client.GetAsync("/api/v1/courses");

        // Assert
        Assert.Equal(HttpStatusCode.OK, patch.StatusCode);
        Assert.Equal("MISS", after.Headers.GetValues("X-Cache").Single());
    }

    [Fact]
    public async Task Preflight_OriginHopLe_TraHeaderCors()
    {
        // Arrange
        await using var factory = new ApiFactory();
        var client = factory.CreateClient();

        // Act
        var res = await client.SendAsync(BuildPreflight("http://localhost:5173"));

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, res.StatusCode);
        Assert.Equal("http://localhost:5173", res.Headers.GetValues("Access-Control-Allow-Origin").Single());
    }

    [Fact]
    public async Task Preflight_OriginLa_KhongCoAllowOriginHeader()
    {
        // Arrange
        await using var factory = new ApiFactory();
        var client = factory.CreateClient();

        // Act
        var res = await client.SendAsync(BuildPreflight("http://evil.example"));

        // Assert
        Assert.False(res.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task PostRegistration_VuotQuaHanMuc_Tra429ProblemDetails()
    {
        // Arrange: limit is 5 write requests / 60s
        await using var factory = new ApiFactory();
        var client = factory.CreateClient();
        for (var i = 0; i < 5; i++)
            await client.PostAsJsonAsync("/api/v1/courses/1/registrations", new { memberId = 5 });

        // Act
        var sixth = await client.PostAsJsonAsync("/api/v1/courses/1/registrations", new { memberId = 5 });

        // Assert
        Assert.Equal(HttpStatusCode.TooManyRequests, sixth.StatusCode);
        Assert.Equal("application/problem+json", sixth.Content.Headers.ContentType?.MediaType);
    }
}
