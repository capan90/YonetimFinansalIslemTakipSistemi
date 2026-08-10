using YonetimFinansalIslemTakipSistemi.Application.Common;
using YonetimFinansalIslemTakipSistemi.Application.Interfaces.Repositories;
using YonetimFinansalIslemTakipSistemi.Application.Interfaces.Services;
using YonetimFinansalIslemTakipSistemi.Domain.Entities;
using YonetimFinansalIslemTakipSistemi.Domain.Enums;

namespace YonetimFinansalIslemTakipSistemi.Application.Features.ReportTemplates.SaveReportTemplate;

/// <summary>
/// Şablonu kaydeder. Aynı ad zaten varsa ÜZERİNE YAZAR — kullanıcı filtrelerini
/// düzeltip aynı adla tekrar kaydettiğinde ikinci bir kopya oluşması istenmez.
/// Silinmiş bir şablonun adı yeniden kullanılırsa kayıt geri yüklenir (mail
/// rehberiyle aynı davranış).
/// </summary>
public class SaveReportTemplateHandler
{
    private readonly IReportTemplateRepository _repository;
    private readonly IAuditLogService          _auditLogService;
    private readonly IUserContext              _userContext;

    public SaveReportTemplateHandler(
        IReportTemplateRepository repository,
        IAuditLogService          auditLogService,
        IUserContext              userContext)
    {
        _repository      = repository;
        _auditLogService = auditLogService;
        _userContext     = userContext;
    }

    public async Task<OperationResult<ReportTemplateDto>> HandleAsync(SaveReportTemplateRequest request)
    {
        if (!ReportTemplatePermissions.CanUse(_userContext))
            return OperationResult<ReportTemplateDto>.Fail("Bu işlem için yetkiniz bulunmamaktadır.");

        var name = request.Name?.Trim();

        if (string.IsNullOrWhiteSpace(name))
            return OperationResult<ReportTemplateDto>.Fail("Şablon adı zorunludur.");

        if (name.Length > 120)
            return OperationResult<ReportTemplateDto>.Fail("Şablon adı en fazla 120 karakter olabilir.");

        if (string.IsNullOrWhiteSpace(request.ReportType))
            return OperationResult<ReportTemplateDto>.Fail("Rapor türü belirtilmedi.");

        var filters = string.IsNullOrWhiteSpace(request.FiltersJson) ? "{}" : request.FiltersJson;

        var existing = await _repository.GetByNameAsync(request.ReportType, name, includeDeleted: true);

        if (existing is not null)
        {
            var wasDeleted = existing.IsDeleted;
            var oldFilters = existing.FiltersJson;

            existing.FiltersJson     = filters;
            existing.Description     = request.Description?.Trim();
            existing.IsDeleted       = false;
            existing.DeletedAt       = null;
            existing.DeletedByUserId = null;
            existing.UpdatedByUserId = _userContext.UserId;
            existing.UpdatedAt       = DateTime.UtcNow;

            await _repository.UpdateAsync(existing);

            await _auditLogService.WriteAsync(
                AuditAction.ReportTemplateUpdated,
                _userContext.UserId,
                _userContext.FullName,
                "ReportTemplate", existing.Id,
                wasDeleted ? "Silinmiş şablon" : oldFilters,
                wasDeleted
                    ? $"Geri yüklendi — Ad: {name} | Rapor: {request.ReportType}"
                    : $"Ad: {name} | Rapor: {request.ReportType} | Filtreler güncellendi");

            return OperationResult<ReportTemplateDto>.Ok(ToDto(existing));
        }

        var entity = new ReportTemplate
        {
            Id              = Guid.NewGuid(),
            Name            = name,
            ReportType      = request.ReportType,
            FiltersJson     = filters,
            Description     = request.Description?.Trim(),
            CreatedByUserId = _userContext.UserId,
            CreatedAt       = DateTime.UtcNow,
            IsDeleted       = false
        };

        await _repository.AddAsync(entity);

        await _auditLogService.WriteAsync(
            AuditAction.ReportTemplateCreated,
            _userContext.UserId,
            _userContext.FullName,
            "ReportTemplate", entity.Id,
            null,
            $"Ad: {name} | Rapor: {request.ReportType}");

        return OperationResult<ReportTemplateDto>.Ok(ToDto(entity));
    }

    internal static ReportTemplateDto ToDto(ReportTemplate e) =>
        new(e.Id, e.Name, e.ReportType, e.FiltersJson, e.Description, e.LastRunAt);
}
