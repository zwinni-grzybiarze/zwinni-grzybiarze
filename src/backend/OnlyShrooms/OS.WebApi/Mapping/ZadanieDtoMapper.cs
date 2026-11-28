using OS.Model;
using OS.WebApiDto;
using Riok.Mapperly.Abstractions;

namespace OS.WebApi.Mapping;

[Mapper(EnumMappingStrategy = EnumMappingStrategy.ByName)]
internal static partial class ZadanieDtoMapper
{
    public static partial ZadanieResponse ToResponse(Zadanie model);

    [MapperIgnoreTarget(nameof(Zadanie.Id))]
    [MapperIgnoreTarget(nameof(Zadanie.CreatedById))]
    public static partial Zadanie ToModel(CreateZadanieRequest request);

    [MapperIgnoreTarget(nameof(Zadanie.Id))]
    [MapperIgnoreTarget(nameof(Zadanie.CreatedById))]
    [MapperIgnoreSource(nameof(UpdateZadanieRequest.GrzybobranieIdSpecified))]
    [MapperIgnoreSource(nameof(UpdateZadanieRequest.AssignedToIdSpecified))]
    public static partial Zadanie ToModel(UpdateZadanieRequest request);
}
