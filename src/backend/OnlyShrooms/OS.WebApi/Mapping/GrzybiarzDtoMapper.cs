using OS.Model;
using OS.WebApiDto;
using Riok.Mapperly.Abstractions;

namespace OS.WebApi.Mapping;

[Mapper(EnumMappingStrategy = EnumMappingStrategy.ByName)]
internal static partial class GrzybiarzDtoMapper
{
    public static partial GrzybiarzResponse ToResponse(Grzybiarz model);

    [MapperIgnoreSource(nameof(Grzybiarz.Email))]
    [MapperIgnoreSource(nameof(Grzybiarz.PasswordHash))]
    [MapperIgnoreSource(nameof(Grzybiarz.EmailConfirmed))]
    [MapperIgnoreSource(nameof(Grzybiarz.EmailConfirmationTokenHash))]
    [MapperIgnoreSource(nameof(Grzybiarz.EmailConfirmationTokenExpiresUtc))]
    [MapperIgnoreSource(nameof(Grzybiarz.PasswordResetTokenHash))]
    [MapperIgnoreSource(nameof(Grzybiarz.PasswordResetTokenExpiresUtc))]
    public static partial GrzybiarzPublicResponse ToPublicResponse(Grzybiarz model);
}
