namespace YonetimFinansalIslemTakipSistemi.Application.Features.ReportTemplates.SaveReportTemplate;

public record SaveReportTemplateRequest(
    string  Name,
    string  ReportType,
    string  FiltersJson,
    string? Description = null);
