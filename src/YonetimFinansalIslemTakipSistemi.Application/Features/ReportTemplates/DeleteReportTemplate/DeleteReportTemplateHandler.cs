using YonetimFinansalIslemTakipSistemi.Application.Common;
using YonetimFinansalIslemTakipSistemi.Application.Interfaces.Repositories;
using YonetimFinansalIslemTakipSistemi.Application.Interfaces.Services;
using YonetimFinansalIslemTakipSistemi.Domain.Enums;

namespace YonetimFinansalIslemTakipSistemi.Application.Features.ReportTemplates.DeleteReportTemplate;

/// <summary>
/// Şablonu soft delete eder.
///
/// ŞABLONLAR ORTAK OLDUĞU İÇİN silme herkesi etkiler; bu yüzden denetim kaydı yazılır
/// ve çağıran taraf kullanıcıya bunu açıkça sorar. Kayıt fiziksel olarak silinmez —
/// aynı ad yeniden kaydedilirse şablon geri yüklenir.
/// </summary>
public class DeleteReportTemplateHandler
{
    private readonly IReportTemplateRepository _repository;
    private readonly IAuditLogService          _auditLogService;
    private readonly IUserContext              _userContext;

    public DeleteReportTemplateHandler(
        IReportTemplateRepository repository,
        IAuditLogService          auditLogService,
        IUserContext              userContext)
    {
        _repository      = repository;
        _auditLogService = auditLogService;
        _userContext     = userContext;
    }

    public async Task<OperationResult<bool>> HandleAsync(Guid id)
    {
        if (!ReportTemplatePermissions.CanUse(_userContext))
            return OperationResult<bool>.Fail("Bu işlem için yetkiniz bulunmamaktadır.");

        var entity = await _repository.GetByIdAsync(id);

        if (entity is null)
            return OperationResult<bool>.Fail("Şablon bulunamadı. Başka bir kullanıcı silmiş olabilir.");

        entity.IsDeleted       = true;
        entity.DeletedAt       = DateTime.UtcNow;
        entity.DeletedByUserId = _userContext.UserId;

        await _repository.UpdateAsync(entity);

        await _auditLogService.WriteAsync(
            AuditAction.ReportTemplateDeleted,
            _userContext.UserId,
            _userContext.FullName,
            "ReportTemplate", entity.Id,
            $"Ad: {entity.Name} | Rapor: {entity.ReportType}",
            null);

        return OperationResult<bool>.Ok(true);
    }
}
