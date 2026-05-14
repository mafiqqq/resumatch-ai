using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ResuMatch.Application;
using ResuMatch.Application.DTOs;
using ResuMatch.Domain;
using ResuMatch.Application.Exceptions;
using Xunit;

namespace ResuMatch.Tests
{
    // ─────────────────────────────────────────────────────────────
    // In-memory DbContext that implements IAppDbContext
    // ─────────────────────────────────────────────────────────────

    /// <summary>
    /// A real EF Core DbContext wired to the InMemory provider so that
    /// async LINQ operators (ToListAsync, FirstOrDefaultAsync, etc.) work
    /// without needing a custom async-queryable stub.
    /// </summary>
    public class TestDbContext : DbContext, IAppDbContext
    {
        public TestDbContext(DbContextOptions<TestDbContext> options) : base(options) { }

        public DbSet<User> Users { get; set; } = null!;
        public DbSet<UserProfile> Profiles { get; set; } = null!;
        public DbSet<WorkExperience> WorkExperiences { get; set; } = null!;
        public DbSet<Education> Educations { get; set; } = null!;
        public DbSet<JobApplication> Applications { get; set; } = null!;
        public DbSet<UserUsage> UserUsages { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // UserProfile.Skills is a List<string> — map it as a JSON column for InMemory.
            modelBuilder.Entity<UserProfile>()
                .Property(p => p.Skills)
                .HasConversion(
                    v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                    v => JsonSerializer.Deserialize<List<string>>(v, (JsonSerializerOptions?)null) ?? new List<string>());
        }
    }

    // ─────────────────────────────────────────────────────────────
    // Test fixture helpers
    // ─────────────────────────────────────────────────────────────

    public static class TestDbFactory
    {
        /// <summary>Creates a fresh, isolated InMemory DbContext per test.</summary>
        public static TestDbContext Create()
        {
            var options = new DbContextOptionsBuilder<TestDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString()) // unique DB per test
                .Options;
            return new TestDbContext(options);
        }
    }

    // ─────────────────────────────────────────────────────────────
    // ApplicationServiceTests
    // ─────────────────────────────────────────────────────────────

    public class ApplicationServiceTests : IDisposable
    {
        // ── mocks ────────────────────────────────────────────────
        private readonly Mock<IApplicationQueue> _queueMock;
        private readonly Mock<ResumeAgent>       _resumeAgentMock;
        private readonly Mock<CoverLetterAgent>  _coverLetterAgentMock;
        private readonly Mock<ResumeQualityValidator> _validatorMock;
        private readonly Mock<IConfiguration>    _configMock;

        // ── real in-memory db ────────────────────────────────────
        private readonly TestDbContext _db;

        // ── system under test ────────────────────────────────────
        private readonly ApplicationService _sut;

        // ── shared test data ─────────────────────────────────────
        private readonly Guid _userId      = Guid.NewGuid();
        private readonly Guid _otherUserId = Guid.NewGuid();

        public ApplicationServiceTests()
        {
            _db = TestDbFactory.Create();

            // ResumeAgent and CoverLetterAgent require a LlmExecutor in their
            // constructors. Pass null — Moq will override the virtual methods
            // so the real ctor body never calls the executor in tests.
            _resumeAgentMock      = new Mock<ResumeAgent>(null!);
            _coverLetterAgentMock = new Mock<CoverLetterAgent>(null!);
            _validatorMock        = new Mock<ResumeQualityValidator>();
            _queueMock            = new Mock<IApplicationQueue>();
            _configMock           = new Mock<IConfiguration>();

            // Default limit setup
            _configMock.Setup(c => c.GetSection("RateLimiting:DailyGenerationLimit").Value).Returns("3");

            _sut = new ApplicationService(
                _resumeAgentMock.Object,
                _coverLetterAgentMock.Object,
                _validatorMock.Object,
                _db,
                _queueMock.Object,
                _configMock.Object,
                NullLogger<ApplicationService>.Instance);
        }

        public void Dispose() => _db.Dispose();

        // ─────────────────────────────────────────────────────────
        // Helpers
        // ─────────────────────────────────────────────────────────

        private CreateJobApplicationRequest MakeRequest(
            string jd      = "We need a senior engineer with C# and .NET experience to build cloud services.",
            string? title  = "Senior Engineer",
            string? company = "Acme Corp") =>
            new() { JobDescription = jd, JobTitle = title, CompanyName = company };

        private async Task<Guid> SeedApplicationAsync(
            Guid? userId   = null,
            string status  = JobApplicationStatus.Pending,
            DateTime? created = null)
        {
            var app = new JobApplication
            {
                Id             = Guid.NewGuid(),
                UserId         = userId ?? _userId,
                JobDescription = "Seed job description for testing purposes only",
                JobTitle       = "Software Engineer",
                CompanyName    = "Test Co",
                Status         = status,
                CreatedAt      = created ?? DateTime.UtcNow
            };
            _db.Applications.Add(app);
            await _db.SaveChangesAsync();
            return app.Id;
        }

        // ─────────────────────────────────────────────────────────
        // CreateAsync
        // ─────────────────────────────────────────────────────────

        [Fact]
        public async Task CreateAsync_SavesApplicationToDatabase()
        {
            var request = MakeRequest();

            var response = await _sut.CreateAsync(_userId, request);

            var saved = await _db.Applications.FindAsync(response.ApplicationId);
            Assert.NotNull(saved);
            Assert.Equal(_userId, saved!.UserId);
            Assert.Equal(request.JobDescription, saved.JobDescription);
            Assert.Equal(request.JobTitle, saved.JobTitle);
            Assert.Equal(request.CompanyName, saved.CompanyName);
            Assert.Equal(JobApplicationStatus.Pending, saved.Status);
        }

        [Fact]
        public async Task CreateAsync_ReturnsPendingStatus()
        {
            var response = await _sut.CreateAsync(_userId, MakeRequest());

            Assert.Equal(JobApplicationStatus.Pending, response.Status);
            Assert.NotEqual(Guid.Empty, response.ApplicationId);
        }

        [Fact]
        public async Task CreateAsync_EnqueuesApplicationId()
        {
            var response = await _sut.CreateAsync(_userId, MakeRequest());

            _queueMock.Verify(
                q => q.EnqueueAsync(response.ApplicationId, It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task CreateAsync_EnqueueHappensAfterSave()
        {
            // Verify the app already exists in the DB *when* EnqueueAsync fires,
            // which proves SaveChangesAsync committed before EnqueueAsync was called.
            Guid? capturedId = null;

            _queueMock
                .Setup(q => q.EnqueueAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .Callback<Guid, CancellationToken>(async (id, _) =>
                {
                    capturedId = id;
                    var exists = await _db.Applications.AnyAsync(a => a.Id == id);
                    Assert.True(exists, "EnqueueAsync was called before SaveChangesAsync committed the row.");
                })
                .Returns(ValueTask.CompletedTask);

            // Act
            var response = await _sut.CreateAsync(_userId, MakeRequest());

            // Assert: callback was actually invoked
            Assert.NotNull(capturedId);
            Assert.Equal(response.ApplicationId, capturedId);
        }

        // ─────────────────────────────────────────────────────────
        // ListAsync
        // ─────────────────────────────────────────────────────────

        [Fact]
        public async Task ListAsync_ReturnsEmptyList_WhenNoApplicationsExist()
        {
            var result = await _sut.ListAsync(_userId);

            Assert.NotNull(result);
            Assert.Empty(result);
        }

        [Fact]
        public async Task ListAsync_ReturnsOnlyCurrentUsersApplications()
        {
            var id1 = await SeedApplicationAsync(userId: _userId);
            var id2 = await SeedApplicationAsync(userId: _userId);
            var otherId = await SeedApplicationAsync(userId: _otherUserId); // should be excluded

            var result = await _sut.ListAsync(_userId);

            Assert.Equal(2, result.Count);
            // Both returned items belong to _userId's applications
            Assert.Contains(result, dto => dto.Id == id1);
            Assert.Contains(result, dto => dto.Id == id2);
            // The other user's application must not appear
            Assert.DoesNotContain(result, dto => dto.Id == otherId);
        }

        [Fact]
        public async Task ListAsync_ReturnsApplicationsOrderedDescendingByCreatedAt()
        {
            var oldest  = DateTime.UtcNow.AddDays(-3);
            var middle  = DateTime.UtcNow.AddDays(-2);
            var newest  = DateTime.UtcNow.AddDays(-1);

            await SeedApplicationAsync(created: oldest);
            await SeedApplicationAsync(created: newest);
            await SeedApplicationAsync(created: middle);

            var result = await _sut.ListAsync(_userId);

            Assert.Equal(3, result.Count);
            Assert.True(result[0].CreatedAt >= result[1].CreatedAt, "First item should be newest.");
            Assert.True(result[1].CreatedAt >= result[2].CreatedAt, "Second item should be newer than third.");
        }

        [Fact]
        public async Task ListAsync_MapsFieldsCorrectly()
        {
            await SeedApplicationAsync();

            var result = await _sut.ListAsync(_userId);

            var dto = Assert.Single(result);
            Assert.NotEqual(Guid.Empty, dto.Id);
            Assert.Equal("Software Engineer", dto.JobTitle);
            Assert.Equal("Test Co", dto.CompanyName);
            Assert.Equal(JobApplicationStatus.Pending, dto.Status);
        }

        // ─────────────────────────────────────────────────────────
        // GetStatusAsync
        // ─────────────────────────────────────────────────────────

        [Fact]
        public async Task GetStatusAsync_ReturnsDto_WhenApplicationBelongsToUser()
        {
            var appId = await SeedApplicationAsync(status: JobApplicationStatus.Completed);

            var result = await _sut.GetStatusAsync(_userId, appId);

            Assert.NotNull(result);
            Assert.Equal(appId, result!.ApplicationId);
            Assert.Equal(JobApplicationStatus.Completed, result.Status);
        }

        [Fact]
        public async Task GetStatusAsync_ReturnsNull_WhenApplicationBelongsToOtherUser()
        {
            var appId = await SeedApplicationAsync(userId: _otherUserId);

            var result = await _sut.GetStatusAsync(_userId, appId);

            Assert.Null(result);
        }

        [Fact]
        public async Task GetStatusAsync_ReturnsNull_WhenApplicationDoesNotExist()
        {
            var result = await _sut.GetStatusAsync(_userId, Guid.NewGuid());

            Assert.Null(result);
        }

        // ─────────────────────────────────────────────────────────
        // GetDetailAsync
        // ─────────────────────────────────────────────────────────

        [Fact]
        public async Task GetDetailAsync_MapsDtoCorrectly_WhenApplicationBelongsToUser()
        {
            var appId = await SeedApplicationAsync();

            var result = await _sut.GetDetailAsync(_userId, appId);

            Assert.NotNull(result);
            Assert.Equal(appId, result!.Id);
            Assert.Equal("Software Engineer", result.JobTitle);
            Assert.Equal("Test Co", result.CompanyName);
            Assert.Equal("Seed job description for testing purposes only", result.JobDescription);
            Assert.Equal(JobApplicationStatus.Pending, result.Status);
        }

        [Fact]
        public async Task GetDetailAsync_ReturnsNull_WhenApplicationBelongsToOtherUser()
        {
            var appId = await SeedApplicationAsync(userId: _otherUserId);

            var result = await _sut.GetDetailAsync(_userId, appId);

            Assert.Null(result);
        }

        [Fact]
        public async Task GetDetailAsync_ReturnsNull_WhenApplicationDoesNotExist()
        {
            var result = await _sut.GetDetailAsync(_userId, Guid.NewGuid());

            Assert.Null(result);
        }

        // ─────────────────────────────────────────────────────────
        // GenerateAsync
        // ─────────────────────────────────────────────────────────

        [Fact]
        public async Task GenerateAsync_ThrowsKeyNotFoundException_WhenApplicationNotFound()
        {
            await Assert.ThrowsAsync<KeyNotFoundException>(
                () => _sut.GenerateAsync(_userId, Guid.NewGuid()));
        }

        [Fact]
        public async Task GenerateAsync_ThrowsKeyNotFoundException_WhenApplicationBelongsToOtherUser()
        {
            var appId = await SeedApplicationAsync(userId: _otherUserId);

            await Assert.ThrowsAsync<KeyNotFoundException>(
                () => _sut.GenerateAsync(_userId, appId));
        }

        // ─────────────────────────────────────────────────────────────
        // Rate Limiting — Daily Generation Limit
        // ─────────────────────────────────────────────────────────────
        [Fact]
        public async Task CreateAsync_WhenUserHasNoUsageRowToday_ShouldSucceed()
        {
            // Arrange
            var request = MakeRequest();
            // Act
            var response = await _sut.CreateAsync(_userId, request);
            // Assert
            Assert.NotEqual(Guid.Empty, response.ApplicationId);
        }
        [Fact]
        public async Task CreateAsync_WhenUserHasTwoGenerationsToday_ShouldSucceed()
        {
            // Arrange
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            _db.UserUsages.Add(new UserUsage { UserId = _userId, Date = today, GenerationCount = 2 });
            await _db.SaveChangesAsync();
            var request = MakeRequest();
            // Act
            var response = await _sut.CreateAsync(_userId, request);
            // Assert
            Assert.NotEqual(Guid.Empty, response.ApplicationId);
        }
        [Fact]
        public async Task CreateAsync_WhenUserHasThreeGenerationsToday_ShouldThrowDailyLimitExceededException()
        {
            // Arrange
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            _db.UserUsages.Add(new UserUsage { UserId = _userId, Date = today, GenerationCount = 3 });
            await _db.SaveChangesAsync();
            var request = MakeRequest();
            // Act & Assert
            await Assert.ThrowsAsync<DailyLimitExceededException>(() => _sut.CreateAsync(_userId, request));
        }
        [Fact]
        public async Task CreateAsync_WhenLimitReached_ShouldNotCreateJobApplicationRecord()
        {
            // Arrange
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            _db.UserUsages.Add(new UserUsage { UserId = _userId, Date = today, GenerationCount = 3 });
            await _db.SaveChangesAsync();
            var request = MakeRequest();
            // Act
            await Assert.ThrowsAsync<DailyLimitExceededException>(() => _sut.CreateAsync(_userId, request));
            // Assert
            var count = await _db.Applications.CountAsync(a => a.UserId == _userId);
            Assert.Equal(0, count);
        }
        [Fact]
        public async Task CreateAsync_WhenUserHadThreeGenerationsYesterday_ShouldSucceed()
        {
            // Arrange
            var yesterday = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1);
            _db.UserUsages.Add(new UserUsage { UserId = _userId, Date = yesterday, GenerationCount = 3 });
            await _db.SaveChangesAsync();
            var request = MakeRequest();
            // Act
            var response = await _sut.CreateAsync(_userId, request);
            // Assert
            Assert.NotEqual(Guid.Empty, response.ApplicationId);
        }
        [Fact]
        public async Task CreateAsync_WhenNoUsageRowExists_ShouldCreateUsageRowWithCountOne()
        {
            // Arrange
            var request = MakeRequest();
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            // Act
            await _sut.CreateAsync(_userId, request);
            // Assert
            var usage = await _db.UserUsages.FirstOrDefaultAsync(u => u.UserId == _userId && u.Date == today);
            Assert.NotNull(usage);
            Assert.Equal(1, usage!.GenerationCount);
        }
        [Fact]
        public async Task CreateAsync_WhenUsageRowExists_ShouldIncrementGenerationCount()
        {
            // Arrange
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            _db.UserUsages.Add(new UserUsage { UserId = _userId, Date = today, GenerationCount = 1 });
            await _db.SaveChangesAsync();
            var request = MakeRequest();
            // Act
            await _sut.CreateAsync(_userId, request);
            // Assert
            var usage = await _db.UserUsages.FirstOrDefaultAsync(u => u.UserId == _userId && u.Date == today);
            Assert.NotNull(usage);
            Assert.Equal(2, usage!.GenerationCount);
        }
        [Fact]
        public async Task CreateAsync_WhenLimitReached_ShouldNotIncrementCount()
        {
            // Arrange
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            _db.UserUsages.Add(new UserUsage { UserId = _userId, Date = today, GenerationCount = 3 });
            await _db.SaveChangesAsync();
            var request = MakeRequest();
            // Act
            await Assert.ThrowsAsync<DailyLimitExceededException>(() => _sut.CreateAsync(_userId, request));
            // Assert
            var usage = await _db.UserUsages.FirstOrDefaultAsync(u => u.UserId == _userId && u.Date == today);
            Assert.NotNull(usage);
            Assert.Equal(3, usage!.GenerationCount);
        }
        [Fact]
        public async Task GetTodayUsageAsync_WhenUserHasTwoGenerations_ShouldReturnCorrectDto()
        {
            // Arrange
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            _db.UserUsages.Add(new UserUsage { UserId = _userId, Date = today, GenerationCount = 2 });
            await _db.SaveChangesAsync();
            // Act
            var result = await _sut.GetTodayUsageAsync(_userId);
            // Assert
            Assert.NotNull(result);
            Assert.Equal(2, result.GenerationCount);
            Assert.Equal(3, result.DailyLimit);
            Assert.Equal(1, result.Remaining);
            Assert.True(result.ResetsAtUtcMidnight);
        }
        [Fact]
        public async Task GetTodayUsageAsync_WhenNoUsageRow_ShouldReturnFullRemaining()
        {
            // Arrange
            // No usage row for _userId today
            // Act
            var result = await _sut.GetTodayUsageAsync(_userId);
            // Assert
            Assert.NotNull(result);
            Assert.Equal(0, result.GenerationCount);
            Assert.Equal(3, result.DailyLimit);
            Assert.Equal(3, result.Remaining);
        }
        [Fact]
        public async Task GetTodayUsageAsync_WhenLimitExhausted_ShouldReturnZeroRemaining()
        {
            // Arrange
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            _db.UserUsages.Add(new UserUsage { UserId = _userId, Date = today, GenerationCount = 3 });
            await _db.SaveChangesAsync();
            // Act
            var result = await _sut.GetTodayUsageAsync(_userId);
            // Assert
            Assert.NotNull(result);
            Assert.Equal(3, result.GenerationCount);
            Assert.Equal(3, result.DailyLimit);
            Assert.Equal(0, result.Remaining);
        }

        [Fact]
        public async Task CreateAsync_WhenOtherUserIsAtLimit_CurrentUserShouldSucceed()
        {
            // Arrange: _otherUserId has GenerationCount = 3 today
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            _db.UserUsages.Add(new UserUsage { UserId = _otherUserId, Date = today, GenerationCount = 3 });
            await _db.SaveChangesAsync();

            // Act: _userId (different user) tries to create
            var response = await _sut.CreateAsync(_userId, MakeRequest());

            // Assert: succeeds — limits are per-user, not global
            Assert.NotEqual(Guid.Empty, response.ApplicationId);
        }
    }
}
