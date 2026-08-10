using YonetimFinansalIslemTakipSistemi.Application.Interfaces.Repositories;
using YonetimFinansalIslemTakipSistemi.Application.Interfaces.Services;

namespace YonetimFinansalIslemTakipSistemi.Application.Features.ReportTemplates.GetReportTemplateList;

/// <summary>
/// Bir rapor türünün şablonlarını listeler. Şablonlar ortak olduğu için kullanıcıya
/// göre süzme yapılmaz; yetkisi olmayan kullanıcı boş liste alır.
/// </summary>
public class GetReportTemplateListHandler
{
    private readonly IReportTemplateRepository _repository;
    private readonly IUserContext              _userContext;

    public GetReportTemplateListHandler(IReportTemplateRepository repository, IUserContext userContext)
    {
        _repository  = repository;
        _userContext = userContext;
    }

    public async Task<IReadOnlyList<ReportTemplateDto>> HandleAsync(string reportType)
    {
        if (!ReportTemplatePermissions.CanUse(_userContext))
            return [];

        var list = await _repository.GetListAsync(reportType);

        return list.Select(e =>
            new ReportTemplateDto(e.Id, e.Name, e.ReportType, e.FiltersJson, e.Description, e.LastRunAt))
            .ToList();
    }

    /// <summary>Şablon çalıştırıldı — liste sıralaması için son kullanım anını işaretler.</summary>
    public Task MarkRunAsync(Guid templateId) =>
        _repository.TouchLastRunAsync(templateId, DateTime.UtcNow);
}
