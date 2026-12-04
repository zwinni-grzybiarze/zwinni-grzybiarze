using OS.Entities;
using OS.Model;
using Riok.Mapperly.Abstractions;
using RolaUzytkownika = OS.Entities.RolaUzytkownika;

namespace OS.Repository.Mapping;

[Mapper]
internal static partial class GrzybiarzMapper
{
    public static partial Grzybiarz ToModel(GrzybiarzEntity entity);

    [MapperIgnoreTarget(nameof(GrzybiarzEntity.Id))]
    public static partial GrzybiarzEntity ToNewEntity(Grzybiarz grzybiarz);

    [MapperIgnoreTarget(nameof(GrzybiarzEntity.Id))]
    public static partial void UpdateEntity(Grzybiarz model, GrzybiarzEntity entity);

    public static void ApplyUnconfirmedRegistration(GrzybiarzEntity target, Grzybiarz candidate)
    {
        target.Imie = candidate.Imie;
        target.Nazwisko = candidate.Nazwisko;
        target.PasswordHash = candidate.PasswordHash;
        target.EmailConfirmed = false;
        target.EmailConfirmationTokenHash = candidate.EmailConfirmationTokenHash;
        target.EmailConfirmationTokenExpiresUtc = candidate.EmailConfirmationTokenExpiresUtc;
        target.PendingEmail = null;
        target.Rola = RolaUzytkownika.Uzytkownik;
        target.PasswordResetTokenHash = null;
        target.PasswordResetTokenExpiresUtc = null;
    }
}
