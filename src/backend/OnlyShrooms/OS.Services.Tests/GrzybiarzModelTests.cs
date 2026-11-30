using OS.Model;

namespace OS.Services.Tests;

[TestClass]
public class GrzybiarzModelTests
{
    [TestMethod]
    public void Email_AtMaximumLength_IsAccepted()
    {
        var grzybiarz = new Grzybiarz { Email = new string('a', Grzybiarz.MAX_EMAIL_LENGTH) };

        Assert.AreEqual(Grzybiarz.MAX_EMAIL_LENGTH, grzybiarz.Email.Length);
    }

    [TestMethod]
    public void Email_ExceedingMaximumLength_ThrowsValidationFailedException()
    {
        Assert.ThrowsExactly<ValidationFailedException>(
            () => new Grzybiarz { Email = new string('a', Grzybiarz.MAX_EMAIL_LENGTH + 1) });
    }

    [TestMethod]
    public void Names_AtMaximumLength_AreAccepted()
    {
        var name = new string('a', Grzybiarz.MAX_NAME_LENGTH);
        var grzybiarz = new Grzybiarz { Imie = name, Nazwisko = name };

        Assert.AreEqual(name, grzybiarz.Imie);
        Assert.AreEqual(name, grzybiarz.Nazwisko);
    }

    [TestMethod]
    public void Name_ExceedingMaximumLength_ThrowsValidationFailedException()
    {
        Assert.ThrowsExactly<ValidationFailedException>(
            () => new Grzybiarz { Imie = new string('a', Grzybiarz.MAX_NAME_LENGTH + 1) });
        Assert.ThrowsExactly<ValidationFailedException>(
            () => new Grzybiarz { Nazwisko = new string('a', Grzybiarz.MAX_NAME_LENGTH + 1) });
    }
}
