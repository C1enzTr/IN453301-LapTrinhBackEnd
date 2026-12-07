using EduHub.MiniApi.Caching;
using EduHub.MiniApi.Data;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace EduHub.MiniApi.Tests.Unit;

/// <summary>Unit tests for CourseService cache-aside and Redis fallback behavior.</summary>
public class CourseServiceTests
{
    private static readonly List<CourseDto> SampleCourses = [new(1, "Lập trình Back End", 40, 3)];

    private static Mock<IEduHubRepository> CreateRepoMock()
    {
        var repo = new Mock<IEduHubRepository>();
        repo.Setup(r => r.GetCoursesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(SampleCourses);
        return repo;
    }

    private static MemoryDistributedCache CreateMemoryCache() =>
        new(Options.Create(new MemoryDistributedCacheOptions()));

    [Fact]
    public async Task GetCoursesAsync_DocLanHai_LayTuCacheVaKhongGoiDb()
    {
        // Arrange
        var repo = CreateRepoMock();
        var service = new CourseService(repo.Object, CreateMemoryCache(), NullLogger<CourseService>.Instance);

        // Act
        var first = await service.GetCoursesAsync();
        var second = await service.GetCoursesAsync();

        // Assert
        Assert.False(first.FromCache);
        Assert.True(second.FromCache);
        Assert.Equal(SampleCourses, second.Courses);
        repo.Verify(r => r.GetCoursesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task InvalidateAsync_SauKhiXoa_LanDocKeTiepLaMiss()
    {
        // Arrange
        var repo = CreateRepoMock();
        var service = new CourseService(repo.Object, CreateMemoryCache(), NullLogger<CourseService>.Instance);
        await service.GetCoursesAsync();

        // Act
        await service.InvalidateAsync();
        var afterInvalidate = await service.GetCoursesAsync();

        // Assert
        Assert.False(afterInvalidate.FromCache);
        repo.Verify(r => r.GetCoursesAsync(It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public async Task GetCoursesAsync_RedisGapSuCo_VanTraDuLieuTuDb()
    {
        // Arrange
        var repo = CreateRepoMock();
        var cache = new Mock<IDistributedCache>();
        cache.Setup(c => c.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
             .ThrowsAsync(new TimeoutException("Redis unavailable"));
        cache.Setup(c => c.SetAsync(It.IsAny<string>(), It.IsAny<byte[]>(),
                 It.IsAny<DistributedCacheEntryOptions>(), It.IsAny<CancellationToken>()))
             .ThrowsAsync(new TimeoutException("Redis unavailable"));
        var service = new CourseService(repo.Object, cache.Object, NullLogger<CourseService>.Instance);

        // Act
        var result = await service.GetCoursesAsync();

        // Assert
        Assert.False(result.FromCache);
        Assert.Equal(SampleCourses, result.Courses);
        repo.Verify(r => r.GetCoursesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
