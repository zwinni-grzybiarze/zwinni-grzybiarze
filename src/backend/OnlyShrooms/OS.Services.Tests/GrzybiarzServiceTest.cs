using System.Security.Claims;
using Moq;
using OS.Interfaces.Repositories;
using OS.Model;
using OS.Services;

namespace OS.Services.Tests;

[TestClass]
public class GrzybiarzServiceTest
{
    private Mock<IGrzybiarzRepository> _repo = null!;
    private GrzybiarzService _service = null!;
    private Mock<IGrzybiarzRepository> _repository = null!;

    [TestInitialize]
    public void Initialize()
    {
        _repository = new Mock<IGrzybiarzRepository>();
        _repository
        _repo = new Mock<IGrzybiarzRepository>();
        _service = new GrzybiarzService(_repo.Object);
            .Setup(r => r.AddAsync(It.IsAny<Grzybiarz>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Grzybiarz g, CancellationToken _) => g);
        _repository
            .Setup(r => r.UpdateAsync(It.IsAny<Grzybiarz>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Grzybiarz g, CancellationToken _) => g);
        _service = new GrzybiarzService(_repository.Object);
    }

    [TestCleanup]
    public void Cleanup()
    {
        _service = null!;
        _repo = null!;
    }

    [TestMethod]
    public async Task AddAsync_ExistingAccount_ConfirmsAndClearsPassword()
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

        _repo.Setup(r => r.GetByEmailAsync("victim@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);
        _repo.Setup(r => r.UpdateAsync(It.IsAny<Grzybiarz>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Grzybiarz g, CancellationToken _) => g);

        var identity = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.Email, "Victim@Example.com"),
            new Claim("email_verified", "true"),
            new Claim(ClaimTypes.GivenName, "Google"),
            new Claim(ClaimTypes.Surname, "User"),
        ], "Google"));

        var result = await _service.AddAsync(identity);

        Assert.IsTrue(result.EmailConfirmed);
        Assert.IsNull(result.PasswordHash);
        Assert.IsNull(result.EmailConfirmationTokenHash);
        Assert.IsNull(result.EmailConfirmationTokenExpiresUtc);
        Assert.IsNull(result.PasswordResetTokenHash);
        Assert.IsNull(result.PasswordResetTokenExpiresUtc);
        Assert.AreEqual("Google", result.Imie);
        Assert.AreEqual("User", result.Nazwisko);
        _repo.Verify(r => r.UpdateAsync(It.IsAny<Grzybiarz>(), It.IsAny<CancellationToken>()), Times.Once);
        _repo.Verify(r => r.AddAsync(It.IsAny<Grzybiarz>(), It.IsAny<CancellationToken>()), Times.Never);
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

        _repo.Setup(r => r.GetByEmailAsync("owner@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);

        var identity = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.Email, "owner@example.com"),
            new Claim("email_verified", "true"),
            new Claim(ClaimTypes.GivenName, "Google"),
            new Claim(ClaimTypes.Surname, "Override"),
        ], "Google"));

        var result = await _service.AddAsync(identity);

        Assert.IsTrue(result.EmailConfirmed);
        Assert.AreEqual("existing-hash", result.PasswordHash);
        Assert.AreEqual("Jan", result.Imie);
        Assert.AreEqual("Kowalski", result.Nazwisko);
        _repo.Verify(r => r.UpdateAsync(It.IsAny<Grzybiarz>(), It.IsAny<CancellationToken>()), Times.Never);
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
    public async Task AddAsync_MissingSubject_Throws()
    {
        await Assert.ThrowsExactlyAsync<ValidationFailedException>(
            () => _service.AddAsync(Principal(sub: null)));
    }

    [TestMethod]
    [TestMethod]
    public async Task AddAsync_UnverifiedGoogleEmail_ThrowsUnauthorized()
    {
        var identity = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.Email, "unverified@example.com"),
            new Claim("email_verified", "false"),
        ], "Google"));

        await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(() => _service.AddAsync(identity));
    }

    [TestMethod]
    public async Task AddAsync_MissingEmailVerifiedClaim_ThrowsUnauthorized()
    {
        var identity = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.Email, "unverified@example.com"),
            new Claim(ClaimTypes.GivenName, "Google"),
            new Claim(ClaimTypes.Surname, "User"),
        ], "Google"));

        await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(() => _service.AddAsync(identity));
    }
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
    public async Task AddAsync_NewUser_StoresSubjectAndDoesNotInventNames()
    {
        var result = await _service.AddAsync(Principal(given: null, family: null));

        Assert.AreEqual("sub-1", result.GoogleSubject);
        Assert.AreEqual(string.Empty, result.Imie);
        Assert.AreEqual(string.Empty, result.Nazwisko);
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
            .ReturnsAsync(new Grzybiarz { Id = 7, Email = "jan@example.com", Imie = "Jan", Nazwisko = "Kowalski" });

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
}
