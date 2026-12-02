using FluentAssertions;
using HunarLink.Application.Common.Interfaces;
using HunarLink.Application.Features.Profile.DTOs;
using HunarLink.Application.Features.Profile.Services;
using HunarLink.Domain.Entities;
using HunarLink.Shared.Exceptions;
using Moq;
using Xunit;

namespace HunarLink.Application.Tests.Features.Profile;

public class ProfileServiceTests
{
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<ISkillProfileRepository> _skills = new();
    private readonly Mock<IReferenceDataRepository> _reference = new();
    private readonly Mock<IRatingRepository> _ratings = new();
    private readonly Mock<IServiceRequestRepository> _requests = new();
    private readonly Mock<IWalletRepository> _wallets = new();
    private readonly ProfileService _sut;

    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _categoryId = Guid.NewGuid();
    private readonly Guid _locationId = Guid.NewGuid();
    private readonly List<SkillProfile> _stored = new();

    public ProfileServiceTests()
    {
        _sut = new ProfileService(_users.Object, _skills.Object, _reference.Object, _ratings.Object, _requests.Object, _wallets.Object);

        _ratings.Setup(r => r.GetReceivedSummaryAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(((double?)null, 0));
        _ratings.Setup(r => r.GetReceivedRatingsAsync(_userId, It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(new List<Rating>());
        _requests.Setup(r => r.CountCompletedJobsForProvidersAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, int>());
        _requests.Setup(r => r.CountPostedByRequesterAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(0);

        var user = new User { Id = _userId, FullName = "Ayesha Khan", Email = "ayesha@example.com" };
        _users.Setup(u => u.GetByIdAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _users.Setup(u => u.GetProfileByIdAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(user);

        _reference.Setup(r => r.GetActiveCategoriesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Category> { new() { Id = _categoryId, Name = "Tutoring" } });
        _reference.Setup(r => r.GetLocationsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Location> { new() { Id = _locationId, AreaName = "Gulberg" } });

        _skills.Setup(s => s.GetByUserIdAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _stored.ToList());
        _skills.Setup(s => s.AddAsync(It.IsAny<SkillProfile>(), It.IsAny<CancellationToken>()))
            .Callback<SkillProfile, CancellationToken>((s, _) => _stored.Add(s))
            .Returns(Task.CompletedTask);
        _skills.Setup(s => s.RemoveAsync(It.IsAny<SkillProfile>(), It.IsAny<CancellationToken>()))
            .Callback<SkillProfile, CancellationToken>((s, _) => _stored.Remove(s))
            .Returns(Task.CompletedTask);
    }

    private SkillProfile Stored(Guid? ownerId = null, string description = "Mathematics")
    {
        var skill = new SkillProfile
        {
            Id = Guid.NewGuid(),
            UserId = ownerId ?? _userId,
            CategoryId = _categoryId,
            Description = description
        };
        _stored.Add(skill);
        _skills.Setup(s => s.GetTrackedByIdAsync(skill.Id, It.IsAny<CancellationToken>())).ReturnsAsync(skill);
        return skill;
    }

    [Fact]
    public async Task GetBalanceAsync_ReturnsTheWalletBalance()
    {
        _wallets.Setup(w => w.GetBalanceAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(240m);

        var result = await _sut.GetBalanceAsync(_userId);

        result.Should().Be(240m);
    }

    [Fact]
    public async Task GetAsync_WithNoSkills_IsNotAProvider()
    {
        var result = await _sut.GetAsync(_userId);

        result.IsProvider.Should().BeFalse();
        result.Skills.Should().BeEmpty();
        result.Categories.Should().ContainSingle(c => c.Name == "Tutoring");
        result.Locations.Should().ContainSingle(l => l.Name == "Gulberg");
    }

    [Fact]
    public async Task AddSkillAsync_ListsTheSkillAndMakesTheMemberAProvider()
    {
        var result = await _sut.AddSkillAsync(_userId, new SaveSkillDto { CategoryId = _categoryId, Description = "  Mathematics  " });

        result.IsProvider.Should().BeTrue();
        _skills.Verify(s => s.AddAsync(
            It.Is<SkillProfile>(k => k.UserId == _userId && k.CategoryId == _categoryId && k.Description == "Mathematics"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AddSkillAsync_WithUnknownCategory_IsNotFound()
    {
        var act = () => _sut.AddSkillAsync(_userId, new SaveSkillDto { CategoryId = Guid.NewGuid(), Description = "Plumbing" });

        await act.Should().ThrowAsync<NotFoundAppException>();
        _skills.Verify(s => s.AddAsync(It.IsAny<SkillProfile>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AddSkillAsync_Duplicate_IsConflict()
    {
        Stored(description: "Mathematics");

        var act = () => _sut.AddSkillAsync(_userId, new SaveSkillDto { CategoryId = _categoryId, Description = "mathematics" });

        await act.Should().ThrowAsync<ConflictAppException>();
    }

    [Fact]
    public async Task AddSkillAsync_OverTheLimit_IsConflict()
    {
        for (var i = 0; i < ProfileService.MaxSkills; i++)
        {
            Stored(description: $"Skill {i}");
        }

        var act = () => _sut.AddSkillAsync(_userId, new SaveSkillDto { CategoryId = _categoryId, Description = "One too many" });

        await act.Should().ThrowAsync<ConflictAppException>();
    }

    [Fact]
    public async Task UpdateSkillAsync_ChangesOwnSkill()
    {
        var skill = Stored(description: "Mathematics");

        await _sut.UpdateSkillAsync(_userId, skill.Id, new SaveSkillDto { CategoryId = _categoryId, Description = "Physics" });

        skill.Description.Should().Be("Physics");
        _skills.Verify(s => s.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateSkillAsync_OnSomeoneElsesSkill_IsForbidden()
    {
        var skill = Stored(ownerId: Guid.NewGuid());

        var act = () => _sut.UpdateSkillAsync(_userId, skill.Id, new SaveSkillDto { CategoryId = _categoryId, Description = "Hijacked" });

        await act.Should().ThrowAsync<ForbiddenAppException>();
        skill.Description.Should().Be("Mathematics");
    }

    [Fact]
    public async Task RemoveSkillAsync_RemovingTheLastSkillMakesTheMemberANonProvider()
    {
        var skill = Stored();

        var result = await _sut.RemoveSkillAsync(_userId, skill.Id);

        result.IsProvider.Should().BeFalse();
    }

    [Fact]
    public async Task RemoveSkillAsync_OnSomeoneElsesSkill_IsForbidden()
    {
        var skill = Stored(ownerId: Guid.NewGuid());

        var act = () => _sut.RemoveSkillAsync(_userId, skill.Id);

        await act.Should().ThrowAsync<ForbiddenAppException>();
        _skills.Verify(s => s.RemoveAsync(It.IsAny<SkillProfile>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RemoveSkillAsync_MissingSkill_IsNotFound()
    {
        var act = () => _sut.RemoveSkillAsync(_userId, Guid.NewGuid());

        await act.Should().ThrowAsync<NotFoundAppException>();
    }

    [Fact]
    public async Task UpdateAsync_SavesTrimmedNameAndArea()
    {
        var result = await _sut.UpdateAsync(_userId, new UpdateProfileDto { FullName = "  Ayesha K.  ", DefaultLocationId = _locationId });

        result.FullName.Should().Be("Ayesha K.");
        result.DefaultLocationId.Should().Be(_locationId);
        _users.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_SavesTheBioTrimmedAndTurnsBlankIntoNull()
    {
        var withBio = await _sut.UpdateAsync(_userId, new UpdateProfileDto { FullName = "Ayesha", Bio = "  Maths tutor and designer.  " });
        withBio.Bio.Should().Be("Maths tutor and designer.");

        var blank = await _sut.UpdateAsync(_userId, new UpdateProfileDto { FullName = "Ayesha", Bio = "   " });
        blank.Bio.Should().BeNull();
    }

    [Fact]
    public void Validator_RejectsAnOverlongBio()
    {
        var validator = new UpdateProfileValidator();

        validator.Validate(new UpdateProfileDto { FullName = "Ayesha", Bio = new string('x', UpdateProfileValidator.MaxBioLength + 1) })
            .IsValid.Should().BeFalse();
        validator.Validate(new UpdateProfileDto { FullName = "Ayesha", Bio = "Fine" }).IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task GetAsync_ReportsRatingJobsAndPostedRequestStats()
    {
        _ratings.Setup(r => r.GetReceivedSummaryAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync((4.76, 5));
        _ratings.Setup(r => r.GetReceivedRatingsAsync(_userId, It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Rating>
            {
                new() { Id = Guid.NewGuid(), Score = 5, Comment = "Great tutor", Rater = new User { FullName = "Hina T." } }
            });
        _requests.Setup(r => r.CountCompletedJobsForProvidersAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, int> { [_userId] = 3 });
        _requests.Setup(r => r.CountPostedByRequesterAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(7);

        var result = await _sut.GetAsync(_userId);

        result.Rating.Should().Be(4.8);
        result.RatingCount.Should().Be(5);
        result.CompletedJobs.Should().Be(3);
        result.PostedRequests.Should().Be(7);
        result.Reviews.Should().ContainSingle(r => r.RaterName == "Hina T." && r.Comment == "Great tutor");
    }

    [Fact]
    public async Task UpdateAsync_WithUnknownArea_IsNotFound()
    {
        var act = () => _sut.UpdateAsync(_userId, new UpdateProfileDto { FullName = "Ayesha", DefaultLocationId = Guid.NewGuid() });

        await act.Should().ThrowAsync<NotFoundAppException>();
        _users.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
