using System.Security.Claims;
using Moq;
using OS.Interfaces.Events;
using OS.Interfaces.Repositories;
using OS.Model;
using OS.Model.Events;
using OS.Services;

namespace OS.Services.Tests;

[TestClass]
public class GrzybiarzServiceTest
{
    private Mock<IGrzybiarzRepository> _repository = null!;
    private Mock<IDomainEventPublisher> _eventPublisher = null!;
    private GrzybiarzService _service = null!;

    [TestInitialize]
    public void Initialize()
    {
        _repository = new Mock<IGrzybiarzRepository>();
        _eventPublisher = new Mock<IDomainEventPublisher>();
        _repository
            .Setup(r => r.AddAsync(It.IsAny<Grzybiarz>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Grzybiarz g, CancellationToken _) => g);
        _repository
            .Setup(r => r.UpdateAsync(It.IsAny<Grzybiarz>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Grzybiarz g, CancellationToken _) => g);
        _service = new GrzybiarzService(_repository.Object, _eventPublisher.Object);
    }

    [TestCleanup]
    public void Cleanup()
    {
        _service = null!;
        _eventPublisher = null!;
        _repository = null!;
    }

    private static ClaimsPrincipal Principal(
        string? sub = "sub-1",
        string? email = "jan@example.com",
        string? verified = "true",
        string? given = "Jan",
        string? family = "Kowalski")
    {
        var claims = new List<Claim>();
        if (sub is not null) claims.Add(new Claim(ClaimTypes.NameIdentifier, sub));
        if (email is not null) claims.Add(new Claim(ClaimTypes.Email, email));
        if (verified is not null) claims.Add(new Claim(GrzybiarzService.EmailVerifiedClaimType, verified));
        if (given is not null) claims.Add(new Claim(ClaimTypes.GivenName, given));
        if (family is not null) claims.Add(new Claim(ClaimTypes.Surname, family));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "test"));
    }

    [TestMethod]
    public async Task AddAsync_ExistingUnconfirmedAccount_ConfirmsAndClearsPassword()
    {
        var existing = new Grzybiarz
        {
            Id = 7,
            Email = "victim@example.com",
            Imie = "Atak",
            Nazwisko = "Er",
            PasswordHash = "hash",
            EmailConfirmed = false,
            EmailConfirmationTokenHash = "tok",
            EmailConfirmationTokenExpiresUtc = DateTime.UtcNow.AddHours(1),
            PasswordResetTokenHash = "reset",
            PasswordResetTokenExpiresUtc = DateTime.UtcNow.AddHours(1),
        };

        _repository.Setup(r => r.GetByEmailAsync("victim@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);

        var result = await _service.AddAsync(
            Principal(email: "Victim@Example.com", given: "Google", family: "User"));

        Assert.IsTrue(result.EmailConfirmed);
        Assert.AreEqual("sub-1", result.GoogleSubject);
        Assert.IsNull(result.PasswordHash);
        Assert.IsNull(result.EmailConfirmationTokenHash);
        Assert.IsNull(result.EmailConfirmationTokenExpiresUtc);
        Assert.IsNull(result.PasswordResetTokenHash);
        Assert.IsNull(result.PasswordResetTokenExpiresUtc);
        Assert.AreEqual("Google", result.Imie);
        Assert.AreEqual("User", result.Nazwisko);
        _repository.Verify(r => r.UpdateAsync(It.IsAny<Grzybiarz>(), It.IsAny<CancellationToken>()), Times.Once);
        _repository.Verify(r => r.AddAsync(It.IsAny<Grzybiarz>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestMethod]
    public async Task AddAsync_ConfirmedAccount_PreservesPasswordAndCustomName()
    {
        var existing = new Grzybiarz
        {
            Id = 8,
            Email = "owner@example.com",
            Imie = "Jan",
            Nazwisko = "Kowalski",
            PasswordHash = "existing-hash",
            EmailConfirmed = true,
        };

        _repository.Setup(r => r.GetByEmailAsync("owner@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);

        var result = await _service.AddAsync(
            Principal(email: "owner@example.com", given: "Google", family: "Override"));

        Assert.IsTrue(result.EmailConfirmed);
        Assert.AreEqual("sub-1", result.GoogleSubject);
        Assert.AreEqual("existing-hash", result.PasswordHash);
        Assert.AreEqual("Jan", result.Imie);
        Assert.AreEqual("Kowalski", result.Nazwisko);
    }

    [TestMethod]
    public async Task AddAsync_MissingSubject_Throws()
    {
        await Assert.ThrowsExactlyAsync<ValidationFailedException>(
            () => _service.AddAsync(Principal(sub: null)));
    }

    [TestMethod]
    public async Task AddAsync_MissingEmail_Throws()
    {
        await Assert.ThrowsExactlyAsync<ValidationFailedException>(
            () => _service.AddAsync(Principal(email: null)));
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("false")]
    public async Task AddAsync_EmailNotVerified_Throws(string? verified)
    {
        await Assert.ThrowsExactlyAsync<ValidationFailedException>(
            () => _service.AddAsync(Principal(verified: verified)));
        _repository.Verify(r => r.AddAsync(It.IsAny<Grzybiarz>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestMethod]
    public async Task AddAsync_NewUser_StoresSubjectAndConfirmsAccount()
    {
        var result = await _service.AddAsync(Principal());

        Assert.AreEqual("sub-1", result.GoogleSubject);
        Assert.IsTrue(result.EmailConfirmed);
    }

    [TestMethod]
    public async Task AddAsync_NewUserWithoutNames_UsesDefaultNames()
    {
        var result = await _service.AddAsync(Principal(given: null, family: null));

        Assert.AreEqual("Google", result.Imie);
        Assert.AreEqual("User", result.Nazwisko);
    }

    [TestMethod]
    public async Task AddAsync_ExistingBySubject_UpdatesNamesAndEmail()
    {
        _repository
            .Setup(r => r.GetByGoogleSubjectAsync("sub-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Grzybiarz { Id = 5, GoogleSubject = "sub-1", Email = "old@example.com", Imie = "Stare", Nazwisko = "Nazwisko" });

        var result = await _service.AddAsync(Principal());

        Assert.AreEqual(5, result.Id);
        Assert.AreEqual("jan@example.com", result.Email);
        Assert.AreEqual("Jan", result.Imie);
        Assert.AreEqual("Kowalski", result.Nazwisko);
        _repository.Verify(r => r.AddAsync(It.IsAny<Grzybiarz>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestMethod]
    public async Task AddAsync_ExistingBySubject_NoChanges_DoesNotUpdate()
    {
        _repository
            .Setup(r => r.GetByGoogleSubjectAsync("sub-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Grzybiarz { Id = 5, GoogleSubject = "sub-1", Email = "jan@example.com", Imie = "Jan", Nazwisko = "Kowalski" });

        await _service.AddAsync(Principal());

        _repository.Verify(r => r.UpdateAsync(It.IsAny<Grzybiarz>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestMethod]
    public async Task AddAsync_ExistingByEmailWithoutSubject_LinksSubject()
    {
        _repository
            .Setup(r => r.GetByEmailAsync("jan@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Grzybiarz { Id = 7, Email = "jan@example.com", Imie = "Jan", Nazwisko = "Kowalski", EmailConfirmed = true });

        var result = await _service.AddAsync(Principal());

        Assert.AreEqual(7, result.Id);
        Assert.AreEqual("sub-1", result.GoogleSubject);
        _repository.Verify(r => r.UpdateAsync(It.Is<Grzybiarz>(g => g.GoogleSubject == "sub-1"), It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task AddAsync_EmailLinkedToDifferentSubject_Throws()
    {
        _repository
            .Setup(r => r.GetByEmailAsync("jan@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Grzybiarz { Id = 7, GoogleSubject = "other-sub", Email = "jan@example.com" });

        await Assert.ThrowsExactlyAsync<ValidationFailedException>(
            () => _service.AddAsync(Principal()));
    }

    [TestMethod]
    public async Task DeleteAsync_Deleted_ReturnsTrue()
    {
        _repository
            .Setup(r => r.DeleteAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(DeleteGrzybiarzResult.Deleted);

        var deleted = await _service.DeleteAsync(7, new UserContext(1, RolaUzytkownika.Admin));

        Assert.IsTrue(deleted);
    }

    [TestMethod]
    public async Task DeleteAsync_NotFound_ReturnsFalse()
    {
        _repository
            .Setup(r => r.DeleteAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync(DeleteGrzybiarzResult.NotFound);

        var deleted = await _service.DeleteAsync(999, new UserContext(1, RolaUzytkownika.Admin));

        Assert.IsFalse(deleted);
    }

    [TestMethod]
    public async Task DeleteAsync_SoleOrganizer_ThrowsForbidden()
    {
        _repository
            .Setup(r => r.DeleteAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(DeleteGrzybiarzResult.SoleOrganizer);

        await Assert.ThrowsExactlyAsync<ForbiddenException>(
            () => _service.DeleteAsync(7, new UserContext(1, RolaUzytkownika.Admin)));
    }

    [TestMethod]
    public async Task DeleteAsync_NonAdminCaller_ThrowsForbiddenWithoutCallingRepository()
    {
        await Assert.ThrowsExactlyAsync<ForbiddenException>(
            () => _service.DeleteAsync(7, new UserContext(1, RolaUzytkownika.Uzytkownik)));

        _repository.Verify(r => r.DeleteAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestMethod]
    public async Task DeleteAsync_SelfDelete_ThrowsForbiddenWithoutCallingRepository()
    {
        await Assert.ThrowsExactlyAsync<ForbiddenException>(
            () => _service.DeleteAsync(1, new UserContext(1, RolaUzytkownika.Admin)));

        _repository.Verify(r => r.DeleteAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestMethod]
    public async Task UpdateRoleAsync_Updated_ReturnsUpdatedUser()
    {
        var updatedUser = new Grzybiarz { Id = 7, Email = "user@example.com", Rola = RolaUzytkownika.Admin };
        _repository
            .Setup(r => r.UpdateRoleIfNotLastAdminAsync(7, RolaUzytkownika.Admin, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UpdateGrzybiarzRoleResult.Updated, updatedUser));

        var result = await _service.UpdateRoleAsync(7, RolaUzytkownika.Admin, new UserContext(1, RolaUzytkownika.Admin));

        Assert.AreSame(updatedUser, result);
    }

    [TestMethod]
    public async Task UpdateRoleAsync_NotFound_ReturnsNull()
    {
        _repository
            .Setup(r => r.UpdateRoleIfNotLastAdminAsync(999, RolaUzytkownika.Uzytkownik, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UpdateGrzybiarzRoleResult.NotFound, null));

        var result = await _service.UpdateRoleAsync(999, RolaUzytkownika.Uzytkownik, new UserContext(1, RolaUzytkownika.Admin));

        Assert.IsNull(result);
    }

    [TestMethod]
    public async Task UpdateRoleAsync_LastAdmin_ThrowsForbidden()
    {
        _repository
            .Setup(r => r.UpdateRoleIfNotLastAdminAsync(1, RolaUzytkownika.Uzytkownik, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UpdateGrzybiarzRoleResult.LastAdmin, null));

        await Assert.ThrowsExactlyAsync<ForbiddenException>(
            () => _service.UpdateRoleAsync(1, RolaUzytkownika.Uzytkownik, new UserContext(1, RolaUzytkownika.Admin)));
    }

    [TestMethod]
    public async Task UpdateRoleAsync_NonAdminCaller_ThrowsForbiddenWithoutCallingRepository()
    {
        await Assert.ThrowsExactlyAsync<ForbiddenException>(
            () => _service.UpdateRoleAsync(7, RolaUzytkownika.Admin, new UserContext(1, RolaUzytkownika.Uzytkownik)));

        _repository.Verify(
            r => r.UpdateRoleIfNotLastAdminAsync(It.IsAny<int>(), It.IsAny<RolaUzytkownika>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [TestMethod]
    public async Task UpdateRoleAsync_InvalidRole_ThrowsValidationFailedWithoutCallingRepository()
    {
        await Assert.ThrowsExactlyAsync<ValidationFailedException>(
            () => _service.UpdateRoleAsync(7, (RolaUzytkownika)999, new UserContext(1, RolaUzytkownika.Admin)));

        _repository.Verify(
            r => r.UpdateRoleIfNotLastAdminAsync(It.IsAny<int>(), It.IsAny<RolaUzytkownika>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [TestMethod]
    public async Task UpdateRoleAsync_DemotedToUzytkownik_PublishesDemotedFromAdminEvent()
    {
        var updatedUser = new Grzybiarz { Id = 7, Email = "user@example.com", Rola = RolaUzytkownika.Uzytkownik };
        _repository
            .Setup(r => r.UpdateRoleIfNotLastAdminAsync(7, RolaUzytkownika.Uzytkownik, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UpdateGrzybiarzRoleResult.Updated, updatedUser));

        var result = await _service.UpdateRoleAsync(7, RolaUzytkownika.Uzytkownik, new UserContext(1, RolaUzytkownika.Admin));

        Assert.AreSame(updatedUser, result);
        _eventPublisher.Verify(
            p => p.PublishAsync(new GrzybiarzDemotedFromAdminEvent(7), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [TestMethod]
    public async Task UpdateRoleAsync_PromotedToAdmin_DoesNotPublishDemotedFromAdminEvent()
    {
        var updatedUser = new Grzybiarz { Id = 7, Email = "user@example.com", Rola = RolaUzytkownika.Admin };
        _repository
            .Setup(r => r.UpdateRoleIfNotLastAdminAsync(7, RolaUzytkownika.Admin, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UpdateGrzybiarzRoleResult.Updated, updatedUser));

        await _service.UpdateRoleAsync(7, RolaUzytkownika.Admin, new UserContext(1, RolaUzytkownika.Admin));

        _eventPublisher.Verify(
            p => p.PublishAsync(It.IsAny<GrzybiarzDemotedFromAdminEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [TestMethod]
    public async Task DeleteAsync_Deleted_PublishesGrzybiarzDeletedEvent()
    {
        _repository
            .Setup(r => r.DeleteAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(DeleteGrzybiarzResult.Deleted);

        var deleted = await _service.DeleteAsync(7, new UserContext(1, RolaUzytkownika.Admin));

        Assert.IsTrue(deleted);
        _eventPublisher.Verify(
            p => p.PublishAsync(new GrzybiarzDeletedEvent(7), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [TestMethod]
    public async Task DeleteAsync_NotFound_DoesNotPublishGrzybiarzDeletedEvent()
    {
        _repository
            .Setup(r => r.DeleteAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync(DeleteGrzybiarzResult.NotFound);

        var deleted = await _service.DeleteAsync(999, new UserContext(1, RolaUzytkownika.Admin));

        Assert.IsFalse(deleted);
        _eventPublisher.Verify(
            p => p.PublishAsync(It.IsAny<GrzybiarzDeletedEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
