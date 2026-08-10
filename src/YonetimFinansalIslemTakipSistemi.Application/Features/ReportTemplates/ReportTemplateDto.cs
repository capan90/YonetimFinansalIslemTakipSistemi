namespace YonetimFinansalIslemTakipSistemi.Application.Features.ReportTemplates;

/// <summary>
/// Rapor şablonunun ekranda gösterilen hâli. <see cref="FiltersJson"/> ham metin olarak
/// taşınır; filtrelerin anlamını yalnızca ilgili rapor ekranı bilir.
/// </summary>
public record ReportTemplateDto(
    Guid      Id,
    string    Name,
    string    ReportType,
    string    FiltersJson,
    string?   Description,
    DateTime? LastRunAt)
{
    /// <summary>Açılır listede görünen metin.</summary>
    public override string ToString() => Name;
}
