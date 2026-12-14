using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using OS.Interfaces.Repositories;
using OS.Interfaces.Services;
using OS.Model;

namespace OS.WebApi.IntegrationTests;

[TestClass]
public sealed partial class GrzybiarzApiTests
{
    private static ApiFactory _factory = null!;
    private HttpClient _client = null!;

    [ClassInitialize]
    public static void ClassInitialize(TestContext _) => _factory = new ApiFactory();

    [ClassCleanup]
    public static void ClassCleanup() => _factory.Dispose();

    [TestInitialize]
    public void Initialize() => _client = _factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false,
    });

    [TestCleanup]
    public void Cleanup() => _client.Dispose();

    [TestMethod]
    public async Task GetByEmailRoute_IsRemoved_ReturnsNotFoundForAnonymousAndAuthenticated()
    {
        var anonymous = await _client.GetAsync("/api/grzybiarze/ktos@example.com");
        using var authClient = _factory.CreateAuthenticatedClient("ktos@example.com");
        var authenticated = await authClient.GetAsync("/api/grzybiarze/ktos@example.com");

        Assert.AreEqual(HttpStatusCode.NotFound, anonymous.StatusCode);
        Assert.AreEqual(HttpStatusCode.NotFound, authenticated.StatusCode);
    }
    [TestMethod]
    public async Task List_Authenticated_ReturnsMinimalUserDetails()
    {
        var auth = await _factory.CreateJwtClientAsync(
            email: "test@example.test",
            imie: "Ada",
            nazwisko: "Las");
        using var client = auth.Client;
        var users = await auth.Client.GetFromJsonAsync<JsonElement[]>("/api/grzybiarze");

        Assert.IsNotNull(users);
        var user = users.Single(u => u.GetProperty("grzybiarzId").GetInt32() == auth.User.Id);
        Assert.AreEqual("Ada", user.GetProperty("imie").GetString());
        Assert.AreEqual("Las", user.GetProperty("nazwisko").GetString());
        Assert.AreEqual("Uzytkownik", user.GetProperty("rola").GetString());
        Assert.IsFalse(user.TryGetProperty("email", out _));

        var single = await auth.Client.GetFromJsonAsync<JsonElement>($"/api/grzybiarze/{auth.User.Id}");
        Assert.AreEqual("Uzytkownik", single.GetProperty("rola").GetString());
        Assert.IsFalse(single.TryGetProperty("email", out _));
    }


    [TestMethod]
    public async Task List_Unauthenticated_Returns401()
    {
        var response = await _client.GetAsync("/api/grzybiarze");
        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [TestMethod]
    public async Task GetById_Unauthenticated_Returns401()
    {
        var response = await _client.GetAsync("/api/grzybiarze/1");
        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [TestMethod]
    public async Task GetMe_Unauthenticated_Returns401()
    {
        var response = await _client.GetAsync("/api/grzybiarze/me");
        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [TestMethod]
    public async Task GetMe_Authenticated_UserNotInDatabase_Returns403()
    {
        using var authClient = _factory.CreateAuthenticatedClient("nieznany@example.com");

        var response = await authClient.GetAsync("/api/grzybiarze/me");

        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [TestMethod]
    public async Task GetMe_AuthenticatedButNoEmailClaim_Returns403()
    {
        using var authClient = _factory.CreateAuthenticatedClient(email: null);

        var response = await authClient.GetAsync("/api/grzybiarze/me");

        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [TestMethod]
    public async Task List_Authenticated_ExcludesUnconfirmedAndHidesEmails()
    {
        var confirmedEmail = $"lista-{Guid.NewGuid():N}@example.com";
        var unconfirmedEmail = $"spam-{Guid.NewGuid():N}@example.com";
        const string password = "Haslo1234!";

        var jwt = await RegisterConfirmAndLoginAsync(confirmedEmail, password, "Ada", "Potwierdzona");

        var spamRes = await _client.PostAsJsonAsync("/api/auth/register", new
        {
            email = unconfirmedEmail,
            password,
            imie = "Spam",
            nazwisko = "Niepotwierdzony",
        });
        Assert.AreEqual(HttpStatusCode.Created, spamRes.StatusCode);

        int unconfirmedId;
        using (var scope = _factory.Services.CreateScope())
        {
            var repo = scope.ServiceProvider.GetRequiredService<IGrzybiarzRepository>();
            var unconfirmed = await repo.GetByEmailAsync(unconfirmedEmail);
            Assert.IsNotNull(unconfirmed);
            unconfirmedId = unconfirmed.Id;
        }

        using var jwtClient = _factory.CreateClient();
        jwtClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jwt);

        var response = await jwtClient.GetAsync("/api/grzybiarze");
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);

        await using var stream = await response.Content.ReadAsStreamAsync();
        using var doc = await JsonDocument.ParseAsync(stream);
        Assert.AreEqual(JsonValueKind.Array, doc.RootElement.ValueKind);

        var items = doc.RootElement.EnumerateArray().ToList();
        Assert.IsTrue(items.Count >= 1);
        var foundConfirmed = false;
        foreach (var item in items)
        {
            Assert.IsFalse(item.TryGetProperty("email", out _));
            Assert.IsTrue(item.TryGetProperty("grzybiarzId", out var idProp));
            Assert.AreNotEqual(unconfirmedId, idProp.GetInt32());
            if (item.GetProperty("imie").GetString() == "Ada"
                && item.GetProperty("nazwisko").GetString() == "Potwierdzona")
            {
                foundConfirmed = true;
            }
        }
        Assert.IsTrue(foundConfirmed, "Expected confirmed user in /api/grzybiarze list");

        var getUnconfirmed = await jwtClient.GetAsync($"/api/grzybiarze/{unconfirmedId}");
        Assert.AreEqual(HttpStatusCode.NotFound, getUnconfirmed.StatusCode);

        var removedByEmail = await jwtClient.GetAsync($"/api/grzybiarze/by-email/{confirmedEmail}");
        Assert.AreEqual(HttpStatusCode.NotFound, removedByEmail.StatusCode);
    }

    [TestMethod]
    public async Task UpdateMe_ValidProfile_UpdatesNameAndPersists()
    {
        var email = $"profile-{Guid.NewGuid():N}@example.com";
        var (client, _, _) = await _factory.CreateJwtClientAsync(email: email, imie: "Jan", nazwisko: "Stary");
        using (client)
        {
            var response = await client.PutAsJsonAsync("/api/grzybiarze/me", new
            {
                imie = "Marek",
                nazwisko = "Nowy",
            });

            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
            var updated = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.AreEqual("Marek", updated.GetProperty("imie").GetString());
            Assert.AreEqual("Nowy", updated.GetProperty("nazwisko").GetString());
            Assert.AreEqual(email, updated.GetProperty("email").GetString());
            Assert.AreEqual(JsonValueKind.Null, updated.GetProperty("pendingEmail").ValueKind);
            Assert.IsFalse(updated.GetProperty("isGoogleAccount").GetBoolean());

            var persisted = await client.GetFromJsonAsync<JsonElement>("/api/grzybiarze/me");
            Assert.AreEqual("Marek", persisted.GetProperty("imie").GetString());
            Assert.AreEqual("Nowy", persisted.GetProperty("nazwisko").GetString());
        }
    }

    [TestMethod]
    public async Task UpdateMe_NewEmail_SetsPendingEmailAndConfirmsViaAuthEndpoint()
    {
        var oldEmail = $"old-{Guid.NewGuid():N}@example.com";
        var newEmail = $"new-{Guid.NewGuid():N}@example.com";
        var (client, _, _) = await _factory.CreateJwtClientAsync(email: oldEmail, imie: "Anna", nazwisko: "Borowik");
        using (client)
        {
            var updateResponse = await client.PutAsJsonAsync("/api/grzybiarze/me", new
            {
                imie = "Anna",
                nazwisko = "Borowik",
                email = newEmail,
            });

            Assert.AreEqual(HttpStatusCode.OK, updateResponse.StatusCode);
            var updated = await updateResponse.Content.ReadFromJsonAsync<JsonElement>();
            Assert.AreEqual(oldEmail, updated.GetProperty("email").GetString());
            Assert.AreEqual(newEmail, updated.GetProperty("pendingEmail").GetString());

            await ConfirmFromSentEmailAsync(newEmail);

            var confirmed = await client.GetFromJsonAsync<JsonElement>("/api/grzybiarze/me");
            Assert.AreEqual(newEmail, confirmed.GetProperty("email").GetString());
            Assert.AreEqual(JsonValueKind.Null, confirmed.GetProperty("pendingEmail").ValueKind);
        }
    }

    [TestMethod]
    public async Task UpdateMe_GoogleAccountEmailChange_Returns400AndDoesNotSendEmail()
    {
        var originalEmail = $"google-{Guid.NewGuid():N}@example.com";
        var attemptedEmail = $"google-new-{Guid.NewGuid():N}@example.com";

        string token;
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var repo = scope.ServiceProvider.GetRequiredService<IGrzybiarzRepository>();
            var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();
            var googleUser = await repo.AddAsync(new Grzybiarz
            {
                Email = originalEmail,
                GoogleSubject = $"sub-{Guid.NewGuid():N}",
                Imie = "Gosia",
                Nazwisko = "Google",
                EmailConfirmed = true,
                Rola = RolaUzytkownika.Uzytkownik,
            });
            token = auth.CreateJwt(googleUser);
        }

        using var googleClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
        });
        googleClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await googleClient.PutAsJsonAsync("/api/grzybiarze/me", new
        {
            imie = "Gosia",
            nazwisko = "Google",
            email = attemptedEmail,
        });

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.IsNull(_factory.Emails.LastFor(attemptedEmail));

        var profile = await googleClient.GetFromJsonAsync<JsonElement>("/api/grzybiarze/me");
        Assert.AreEqual(originalEmail, profile.GetProperty("email").GetString());
        Assert.AreEqual(JsonValueKind.Null, profile.GetProperty("pendingEmail").ValueKind);
        Assert.IsTrue(profile.GetProperty("isGoogleAccount").GetBoolean());
    }

    [TestMethod]
    public async Task UpdateByAdmin_RegularUser_Returns403()
    {
        var (regularClient, _, _) = await _factory.CreateJwtClientAsync(rola: RolaUzytkownika.Uzytkownik);
        var (targetClient, target, _) = await _factory.CreateJwtClientAsync(imie: "Cel", nazwisko: "Oryginalny");
        using (regularClient)
        using (targetClient)
        {
            var response = await regularClient.PutAsJsonAsync($"/api/grzybiarze/{target.Id}", new
            {
                imie = "Zmieniony",
                nazwisko = "Haker",
            });

            Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);

            var unchanged = await targetClient.GetFromJsonAsync<JsonElement>("/api/grzybiarze/me");
            Assert.AreEqual("Cel", unchanged.GetProperty("imie").GetString());
            Assert.AreEqual("Oryginalny", unchanged.GetProperty("nazwisko").GetString());
        }
    }

    [TestMethod]
    public async Task UpdateRole_RegularUser_Returns403()
    {
        var (regularClient, _, _) = await _factory.CreateJwtClientAsync(rola: RolaUzytkownika.Uzytkownik);
        var (targetClient, target, _) = await _factory.CreateJwtClientAsync(rola: RolaUzytkownika.Uzytkownik);
        using (regularClient)
        using (targetClient)
        {
            var response = await regularClient.PutAsJsonAsync($"/api/grzybiarze/{target.Id}/role", new
            {
                rola = "Admin",
            });

            Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);

            var unchanged = await targetClient.GetFromJsonAsync<JsonElement>("/api/grzybiarze/me");
            Assert.AreEqual("Uzytkownik", unchanged.GetProperty("rola").GetString());
        }
    }

    [TestMethod]
    public async Task DeleteByAdmin_RegularUser_Returns403()
    {
        var (regularClient, _, _) = await _factory.CreateJwtClientAsync(rola: RolaUzytkownika.Uzytkownik);
        var (targetClient, target, _) = await _factory.CreateJwtClientAsync(rola: RolaUzytkownika.Uzytkownik);
        using (regularClient)
        using (targetClient)
        {
            var response = await regularClient.DeleteAsync($"/api/grzybiarze/{target.Id}");

            Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);

            var stillExists = await targetClient.GetAsync("/api/grzybiarze/me");
            Assert.AreEqual(HttpStatusCode.OK, stillExists.StatusCode);
        }
    }

    [TestMethod]
    public async Task UpdateByAdmin_AdminUser_UpdatesTargetProfile()
    {
        var (adminClient, _, _) = await _factory.CreateJwtClientAsync(rola: RolaUzytkownika.Admin);
        var (targetClient, target, _) = await _factory.CreateJwtClientAsync(imie: "Stare", nazwisko: "Dane");
        using (adminClient)
        using (targetClient)
        {
            var response = await adminClient.PutAsJsonAsync($"/api/grzybiarze/{target.Id}", new
            {
                imie = "Zaktualizowane",
                nazwisko = "PrzezAdmina",
            });

            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
            var updated = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.AreEqual("Zaktualizowane", updated.GetProperty("imie").GetString());
            Assert.AreEqual("PrzezAdmina", updated.GetProperty("nazwisko").GetString());

            var persisted = await targetClient.GetFromJsonAsync<JsonElement>("/api/grzybiarze/me");
            Assert.AreEqual("Zaktualizowane", persisted.GetProperty("imie").GetString());
            Assert.AreEqual("PrzezAdmina", persisted.GetProperty("nazwisko").GetString());
        }
    }

    [TestMethod]
    public async Task UpdateRole_AdminUser_UpdatesTargetRole()
    {
        var (adminClient, _, _) = await _factory.CreateJwtClientAsync(rola: RolaUzytkownika.Admin);
        var (targetClient, target, _) = await _factory.CreateJwtClientAsync(rola: RolaUzytkownika.Uzytkownik);
        using (adminClient)
        using (targetClient)
        {
            var response = await adminClient.PutAsJsonAsync($"/api/grzybiarze/{target.Id}/role", new
            {
                rola = "Admin",
            });

            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
            var updated = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.AreEqual("Admin", updated.GetProperty("rola").GetString());

            var targetMe = await targetClient.GetFromJsonAsync<JsonElement>("/api/grzybiarze/me");
            Assert.AreEqual("Admin", targetMe.GetProperty("rola").GetString());
        }
    }

    [TestMethod]
    public async Task UpdateRole_LastAdminSelfDemotion_Returns403AndPreservesAdminRole()
    {
        using var isolatedFactory = new ApiFactory();
        var (adminClient, admin, _) = await isolatedFactory.CreateJwtClientAsync(rola: RolaUzytkownika.Admin);
        using (adminClient)
        {
            var response = await adminClient.PutAsJsonAsync($"/api/grzybiarze/{admin.Id}/role", new
            {
                rola = "Uzytkownik",
            });

            Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);

            var me = await adminClient.GetFromJsonAsync<JsonElement>("/api/grzybiarze/me");
            Assert.AreEqual("Admin", me.GetProperty("rola").GetString());
        }
    }

    [TestMethod]
    public async Task UpdateRole_TwoAdmins_AllowsSelfDemotionAndLeavesRemainingAdmin()
    {
        using var isolatedFactory = new ApiFactory();
        var (admin1Client, admin1, _) = await isolatedFactory.CreateJwtClientAsync(rola: RolaUzytkownika.Admin);
        var (admin2Client, admin2, _) = await isolatedFactory.CreateJwtClientAsync(rola: RolaUzytkownika.Admin);
        using (admin1Client)
        using (admin2Client)
        {
            var selfDemote = await admin1Client.PutAsJsonAsync($"/api/grzybiarze/{admin1.Id}/role", new
            {
                rola = "Uzytkownik",
            });

            Assert.AreEqual(HttpStatusCode.OK, selfDemote.StatusCode);
            var body = await selfDemote.Content.ReadFromJsonAsync<JsonElement>();
            Assert.AreEqual("Uzytkownik", body.GetProperty("rola").GetString());

            var admin2Me = await admin2Client.GetFromJsonAsync<JsonElement>("/api/grzybiarze/me");
            Assert.AreEqual("Admin", admin2Me.GetProperty("rola").GetString());

            var demoteLastAdmin = await admin2Client.PutAsJsonAsync($"/api/grzybiarze/{admin2.Id}/role", new
            {
                rola = "Uzytkownik",
            });
            Assert.AreEqual(HttpStatusCode.Forbidden, demoteLastAdmin.StatusCode);
        }
    }

    [TestMethod]
    public async Task DeleteByAdmin_AdminUser_DeletesTargetAndReturns204()
    {
        var (adminClient, _, _) = await _factory.CreateJwtClientAsync(rola: RolaUzytkownika.Admin);
        var (targetClient, target, _) = await _factory.CreateJwtClientAsync(rola: RolaUzytkownika.Uzytkownik);
        using (adminClient)
        using (targetClient)
        {
            var deleteResponse = await adminClient.DeleteAsync($"/api/grzybiarze/{target.Id}");
            Assert.AreEqual(HttpStatusCode.NoContent, deleteResponse.StatusCode);

            var getById = await adminClient.GetAsync($"/api/grzybiarze/{target.Id}");
            Assert.AreEqual(HttpStatusCode.NotFound, getById.StatusCode);

            var targetMe = await targetClient.GetAsync("/api/grzybiarze/me");
            Assert.AreEqual(HttpStatusCode.Forbidden, targetMe.StatusCode);
        }
    }

    [TestMethod]
    public async Task DeleteByAdmin_SelfDelete_Returns403AndKeepsAccount()
    {
        var (adminClient, admin, _) = await _factory.CreateJwtClientAsync(rola: RolaUzytkownika.Admin);
        using (adminClient)
        {
            var response = await adminClient.DeleteAsync($"/api/grzybiarze/{admin.Id}");

            Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);

            var me = await adminClient.GetAsync("/api/grzybiarze/me");
            Assert.AreEqual(HttpStatusCode.OK, me.StatusCode);
        }
    }

    [TestMethod]
    public async Task DeleteByAdmin_SoleOrganizerOfForay_Returns403AndKeepsAccountAndForay()
    {
        var (adminClient, _, _) = await _factory.CreateJwtClientAsync(rola: RolaUzytkownika.Admin);
        var (organizerClient, organizer, _) = await _factory.CreateJwtClientAsync(rola: RolaUzytkownika.Uzytkownik);
        var (coOrganizerClient, coOrganizer, _) = await _factory.CreateJwtClientAsync(rola: RolaUzytkownika.Uzytkownik);
        using (adminClient)
        using (organizerClient)
        using (coOrganizerClient)
        {
            var createForay = await organizerClient.PostAsJsonAsync("/api/grzybobrania", new
            {
                nazwa = "Wyprawa jedynego organizatora",
                opis = "Test",
                lokalizacja = "Las",
                dataOd = "2026-09-01T08:00:00Z",
                dataDo = "2026-09-01T16:00:00Z",
                status = "PLANOWANE",
            });
            Assert.AreEqual(HttpStatusCode.Created, createForay.StatusCode);
            var forayId = (await createForay.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("grzybobranieId").GetInt32();

            var blockedDelete = await adminClient.DeleteAsync($"/api/grzybiarze/{organizer.Id}");
            Assert.AreEqual(HttpStatusCode.Forbidden, blockedDelete.StatusCode);

            var meStillOk = await organizerClient.GetAsync("/api/grzybiarze/me");
            Assert.AreEqual(HttpStatusCode.OK, meStillOk.StatusCode);

            var addSecondOrganizer = await organizerClient.PostAsJsonAsync(
                $"/api/grzybobrania/{forayId}/members",
                new { grzybiarzId = coOrganizer.Id, rola = "Organizator" });
            Assert.AreEqual(HttpStatusCode.Created, addSecondOrganizer.StatusCode);

            var allowedDelete = await adminClient.DeleteAsync($"/api/grzybiarze/{organizer.Id}");
            Assert.AreEqual(HttpStatusCode.NoContent, allowedDelete.StatusCode);

            var membersResponse = await coOrganizerClient.GetAsync($"/api/grzybobrania/{forayId}/members");
            Assert.AreEqual(HttpStatusCode.OK, membersResponse.StatusCode);
            var members = await membersResponse.Content.ReadFromJsonAsync<JsonElement>();
            Assert.AreEqual(1, members.GetArrayLength());
            Assert.AreEqual(coOrganizer.Id, members[0].GetProperty("grzybiarzId").GetInt32());
        }
    }

    private async Task<string> RegisterConfirmAndLoginAsync(
        string email,
        string password,
        string imie,
        string nazwisko)
    {
        var register = await _client.PostAsJsonAsync("/api/auth/register", new
        {
            email,
            password,
            imie,
            nazwisko,
        });
        Assert.AreEqual(HttpStatusCode.Created, register.StatusCode);

        await ConfirmFromSentEmailAsync(email);

        var login = await _client.PostAsJsonAsync("/api/auth/login", new { email, password });
        Assert.AreEqual(HttpStatusCode.OK, login.StatusCode);
        var body = await login.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("token").GetString()!;
    }

    private async Task ConfirmFromSentEmailAsync(string email)
    {
        var sent = _factory.Emails.LastFor(email);
        Assert.IsNotNull(sent, $"Expected confirmation email to {email}");
        var confirmUri = new Uri(UrlRegex().Match(sent.TextBody).Value);
        var redirect = await _client.GetAsync(confirmUri.PathAndQuery);
        Assert.AreEqual(HttpStatusCode.Redirect, redirect.StatusCode);

        var fragment = redirect.Headers.Location!.Fragment.TrimStart('#');
        var token = Uri.UnescapeDataString(fragment.Split("token=", 2)[1]);

        var confirm = await _client.PostAsJsonAsync("/api/auth/confirm-email", new { token });
        Assert.AreEqual(HttpStatusCode.OK, confirm.StatusCode);
    }

    [GeneratedRegex(@"https?://\S+")]
    private static partial Regex UrlRegex();
}
