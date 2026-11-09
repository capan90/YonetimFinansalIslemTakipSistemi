using YonetimFinansalIslemTakipSistemi.Application.Common;

namespace YonetimFinansalIslemTakipSistemi.Tests;

/// <summary>
/// Kargo bildirim maili HTML olarak gider: font boyutu sabitlenir, kullanıcının
/// taslakta yazdığı metin HTML'e güvenli şekilde (encode edilerek) aktarılır.
/// </summary>
public class MailHtmlFormatterTests
{
    [Fact]
    public void FontBoyutu_GovdeyeUygulanir()
        => Assert.Contains($"font-size:{MailHtmlFormatter.BodyFontSize}", MailHtmlFormatter.ToHtml("Merhaba"));

    [Fact]
    public void SatirSonlari_BrEtiketineCevrilir()
    {
        var html = MailHtmlFormatter.ToHtml("Merhaba,\r\n\r\nKargo No: G-1");
        Assert.Contains("Merhaba,<br><br>Kargo No: G-1", html);
    }

    [Fact]
    public void KullaniciMetni_HtmlEncodeEdilir()
    {
        var html = MailHtmlFormatter.ToHtml("<script>x</script> & \"tırnak\"");
        Assert.DoesNotContain("<script>", html);
        Assert.Contains("&lt;script&gt;", html);
        Assert.Contains("&amp;", html);
    }

    [Fact]
    public void TurkceKarakterler_Korunur()
        => Assert.Contains("Bilgilerinize sunar, iyi çalışmalar dileriz. ĞÜŞİÖÇ",
            MailHtmlFormatter.ToHtml("Bilgilerinize sunar, iyi çalışmalar dileriz. ĞÜŞİÖÇ"));

    [Fact]
    public void TakipLinki_TiklanabilirOlur()
    {
        var html = MailHtmlFormatter.ToHtml("Takip Linki: https://kargo.com/takip?no=1&x=2");
        Assert.Contains("<a href=\"https://kargo.com/takip?no=1&amp;x=2\">", html);
    }

    [Fact]
    public void BosMetin_HataVermez()
        => Assert.Contains("<body", MailHtmlFormatter.ToHtml(null));
}
