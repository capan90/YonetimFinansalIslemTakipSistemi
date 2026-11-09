using System.Text;
using System.Text.RegularExpressions;

namespace YonetimFinansalIslemTakipSistemi.Application.Common;

/// <summary>
/// Kullanıcının düzenlediği düz metin mail gövdesini HTML'e çevirir.
/// Neden: düz metin maillerde yazı boyutunu alıcının mail istemcisi belirler (Outlook ~11pt);
/// font boyutunu kontrol edebilmenin tek yolu HTML gövdedir. Düz metin ayrıca
/// alternatif görünüm olarak gönderilir — HTML göstermeyen istemciler onu kullanır.
/// </summary>
public static partial class MailHtmlFormatter
{
    /// <summary>Outlook varsayılanı 11pt; "bir tık büyük" okunabilirlik için 12pt.</summary>
    public const string BodyFontSize = "12pt";

    public static string ToHtml(string? plainText)
    {
        var text = (plainText ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n');

        var sb = new StringBuilder();
        sb.Append("<!DOCTYPE html><html><head><meta charset=\"utf-8\"></head>");
        sb.Append("<body style=\"font-family:Calibri,'Segoe UI',Arial,sans-serif;")
          .Append("font-size:").Append(BodyFontSize).Append(";line-height:1.45;color:#222222;\">");

        var lines = text.Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            if (i > 0) sb.Append("<br>");
            sb.Append(FormatLine(lines[i]));
        }

        sb.Append("</body></html>");
        return sb.ToString();
    }

    /// <summary>Satırı encode eder; http(s) adreslerini tıklanabilir bağlantıya çevirir.</summary>
    private static string FormatLine(string line)
    {
        var sb   = new StringBuilder();
        var last = 0;

        foreach (Match m in UrlRegex().Matches(line))
        {
            sb.Append(Encode(line[last..m.Index]));
            var url = Encode(m.Value);
            sb.Append("<a href=\"").Append(url).Append("\">").Append(url).Append("</a>");
            last = m.Index + m.Length;
        }

        sb.Append(Encode(line[last..]));
        return sb.ToString();
    }

    /// <summary>
    /// Yalnızca HTML özel karakterleri kaçırılır. WebUtility.HtmlEncode Türkçe harfleri
    /// &amp;#231; gibi sayısal varlığa çeviriyordu; gövde zaten UTF-8 gönderildiği için gereksiz.
    /// </summary>
    private static string Encode(string value) => value
        .Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;")
        .Replace("\"", "&quot;").Replace("'", "&#39;");

    [GeneratedRegex(@"https?://[^\s<>""]+", RegexOptions.IgnoreCase)]
    private static partial Regex UrlRegex();
}
