using YonetimFinansalIslemTakipSistemi.Application.Common;

namespace YonetimFinansalIslemTakipSistemi.Application.Interfaces.Services;

public interface IAuthenticationService
{
    Task<AuthResult> AuthenticateAsync(string userName, string password);

    /// <summary>
    /// AÇIK BİR OTURUMUN sahibinin şifresini doğrular — ekran kilidini açmak için.
    ///
    /// Yeniden giriş DEĞİLDİR: oturum zaten açıktır, izinler yeniden yüklenmez ve
    /// "kullanıcı giriş yaptı" denetim kaydı yazılmaz. Aksi halde her kilit açılışı
    /// denetim günlüğünde yeni bir oturum gibi görünür, gerçek girişler kaybolurdu.
    ///
    /// Başarısız denemeler yine sistem loguna yazılır.
    /// </summary>
    Task<bool> VerifyPasswordAsync(Guid userId, string password);
}
