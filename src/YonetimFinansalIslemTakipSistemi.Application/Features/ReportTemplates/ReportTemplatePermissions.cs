using YonetimFinansalIslemTakipSistemi.Application.Interfaces.Services;
using YonetimFinansalIslemTakipSistemi.Domain.Enums;

namespace YonetimFinansalIslemTakipSistemi.Application.Features.ReportTemplates;

/// <summary>
/// Şablonlar ayrı bir izne sahip DEĞİLDİR: raporu görebilen kullanıcı, o raporun
/// filtre kombinasyonunu da kaydedebilir. Şablon yeni veri açmaz — yalnızca zaten
/// erişilebilen bir raporun filtrelerini adlandırır.
///
/// Yeni bir izin türü eklemek, mevcut kullanıcıların hepsine tek tek atama yapmayı
/// gerektirirdi ve kazandırdığı ayrım gerçek bir riski karşılamıyor.
/// </summary>
public static class ReportTemplatePermissions
{
    public static bool CanUse(IUserContext userContext) =>
        userContext.HasPermission(PermissionType.CanViewReports);
}
