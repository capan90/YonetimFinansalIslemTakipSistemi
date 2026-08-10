using YonetimFinansalIslemTakipSistemi.Domain.Common;

namespace YonetimFinansalIslemTakipSistemi.Domain.Entities;

/// <summary>
/// Adlandırılmış rapor şablonu — bir rapor türü ve o rapora ait filtre kombinasyonu.
///
/// "Aylık kasa özeti", "USD hareketleri", "Kargo maliyeti" gibi tekrar eden raporlar
/// her seferinde filtreleri elle kurmayı gerektiriyordu. Şablon, filtre setini adıyla
/// saklar ve tek tıkla yeniden çalıştırır.
///
/// TÜM KULLANICILAR ORTAK KULLANIR: şablonlar kuruma aittir, kişiye değil. Aynı
/// "Aylık kasa özeti" herkeste aynı anlama gelir; kullanıcı başına kopya tutmak
/// aynı raporun farklı sürümlerinin dolaşmasına yol açardı. Kimin oluşturduğu
/// <see cref="BaseEntity.CreatedByUserId"/> ile denetim için yine kayıtlıdır.
/// </summary>
public class ReportTemplate : BaseEntity
{
    /// <summary>Kullanıcının gördüğü ad. Rapor türü içinde benzersizdir.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Şablonun hangi rapora ait olduğu. Bir kasa şablonunun kargo raporunda
    /// listelenmemesi bu alanla sağlanır.
    /// </summary>
    public string ReportType { get; set; } = string.Empty;

    /// <summary>
    /// Filtre kombinasyonunun serileştirilmiş hâli. Şema yerine JSON tutulur:
    /// rapor filtreleri zamanla değişir ve her yeni filtre için migration
    /// gerektirmemesi istenir. Okuyan taraf bilmediği alanı yok sayar.
    /// </summary>
    public string FiltersJson { get; set; } = "{}";

    /// <summary>İsteğe bağlı açıklama — şablonun ne işe yaradığı.</summary>
    public string? Description { get; set; }

    /// <summary>
    /// En son ne zaman çalıştırıldığı. Liste buna göre sıralanır; sık kullanılan
    /// şablonlar üstte kalır. Hiç çalıştırılmadıysa null.
    /// </summary>
    public DateTime? LastRunAt { get; set; }
}
