namespace jumball.Models.DTOs;

public record CountryDto(int Id, string Name, string? Code);
public record LookupDto(int Id, string Name);

public record AllMasterDataDto(
    IEnumerable<CountryDto> Countries,
    IEnumerable<LookupDto> SkillLevels,
    IEnumerable<LookupDto> Positions,
    IEnumerable<LookupDto> StylesOfPlay,
    IEnumerable<LookupDto> WorldCups
);