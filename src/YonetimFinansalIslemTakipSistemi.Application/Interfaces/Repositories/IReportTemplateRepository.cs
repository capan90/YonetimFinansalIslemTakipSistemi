using YonetimFinansalIslemTakipSistemi.Domain.Entities;

namespace YonetimFinansalIslemTakipSistemi.Application.Interfaces.Repositories;

public interface IReportTemplateRepository
{
    Task<ReportTemplate?> GetByIdAsync(Guid id);

    /// <summary>
    /// Ada göre arar. includeDeleted=true soft delete kayıtları da kapsar — aynı adın
    /// yeniden kullanılabilmesi ve silinmiş şablonun geri yüklenmesi için gereklidir.
    /// </summary>
    Task<ReportTemplate?> GetByNameAsync(string reportType, string name, bool includeDeleted);

    /// <summary>
    /// Bir rapor türünün şablonları. Son çalıştırılana göre sıralanır; hiç
    /// çalıştırılmamışlar ada göre sona gelir.
    /// </summary>
    Task<IReadOnlyList<ReportTemplate>> GetListAsync(string reportType);

    Task AddAsync(ReportTemplate entity);
    Task UpdateAsync(ReportTemplate entity);

    /// <summary>Şablon çalıştırıldığında son kullanım anını günceller.</summary>
    Task TouchLastRunAsync(Guid id, DateTime runAtUtc);
}
