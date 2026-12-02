using OS.Model;
using OS.WebApiDto;
using Riok.Mapperly.Abstractions;

namespace OS.WebApi.Mapping;

[Mapper(EnumMappingStrategy = EnumMappingStrategy.ByName)]
internal static partial class GrzybiarzDtoMapper
{
    [MapperIgnoreTarget(nameof(Grzybiarz.PasswordHash))]
    [MapperIgnoreTarget(nameof(Grzybiarz.EmailConfirmed))]
    [MapperIgnoreTarget(nameof(Grzybiarz.EmailConfirmationTokenHash))]
    [MapperIgnoreTarget(nameof(Grzybiarz.EmailConfirmationTokenExpiresUtc))]
    [MapperIgnoreTarget(nameof(Grzybiarz.PasswordResetTokenHash))]
    [MapperIgnoreTarget(nameof(Grzybiarz.PasswordResetTokenExpiresUtc))]

    [MapperIgnoreSource(nameof(Grzybiarz.PasswordHash))]
    [MapperIgnoreSource(nameof(Grzybiarz.EmailConfirmed))]
    [MapperIgnoreSource(nameof(Grzybiarz.EmailConfirmationTokenHash))]
    [MapperIgnoreSource(nameof(Grzybiarz.EmailConfirmationTokenExpiresUtc))]
    [MapperIgnoreSource(nameof(Grzybiarz.PasswordResetTokenHash))]
    [MapperIgnoreSource(nameof(Grzybiarz.PasswordResetTokenExpiresUtc))]
    public static GrzybiarzResponse ToResponse(Grzybiarz model) => new()
    {
        Id = model.Id,
        Email = model.Email,
        PendingEmail = model.PendingEmail,
        Imie = model.Imie,
        Nazwisko = model.Nazwisko,
        Rola = (RolaUzytkownikaDto)model.Rola,
        IsGoogleAccount = model.GoogleSubject is not null,
    };

    public static RolaUzytkownika ToModelRole(RolaUzytkownikaDto role) => (RolaUzytkownika)role;

    [MapperIgnoreSource(nameof(Grzybiarz.Email))]
    [MapperIgnoreSource(nameof(Grzybiarz.PasswordHash))]
    [MapperIgnoreSource(nameof(Grzybiarz.EmailConfirmed))]
    [MapperIgnoreSource(nameof(Grzybiarz.EmailConfirmationTokenHash))]
    [MapperIgnoreSource(nameof(Grzybiarz.EmailConfirmationTokenExpiresUtc))]
    [MapperIgnoreSource(nameof(Grzybiarz.PasswordResetTokenHash))]
    [MapperIgnoreSource(nameof(Grzybiarz.PasswordResetTokenExpiresUtc))]
    public static partial GrzybiarzPublicResponse ToPublicResponse(Grzybiarz model);
}
