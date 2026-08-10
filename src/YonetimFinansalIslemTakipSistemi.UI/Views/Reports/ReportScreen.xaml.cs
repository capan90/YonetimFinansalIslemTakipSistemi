using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using YonetimFinansalIslemTakipSistemi.Application.Features.Reports.Queries.GetReport;
using YonetimFinansalIslemTakipSistemi.Application.Interfaces.Services;
using YonetimFinansalIslemTakipSistemi.Domain.Enums;
using YonetimFinansalIslemTakipSistemi.UI.Abstractions;
using YonetimFinansalIslemTakipSistemi.UI.Common;
using YonetimFinansalIslemTakipSistemi.UI.Common.Shell;
using YonetimFinansalIslemTakipSistemi.UI.ViewModels.Reports;

namespace YonetimFinansalIslemTakipSistemi.UI.Views.Reports;

public partial class ReportScreen : UserControl
{
    private readonly IServiceProvider _services;
    private readonly ReportViewModel  _vm;

    private GridLength _previewWidth = new(480);

    public ReportScreen(IServiceProvider services)
    {
        InitializeComponent();
        _services   = services;
        _vm         = services.GetRequiredService<ReportViewModel>();
        DataContext = _vm;

        // Önizleme rapor her yenilendiğinde tazelenir — ayrı bir "önizle" adımı yok.
        _vm.PropertyChanged += OnViewModelPropertyChanged;

        ScreenData.Bind(this, async () =>
        {
            await _vm.LoadAsync();
            await _vm.LoadTemplatesAsync();
        });
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        // LastReportDto her yüklemede yeniden atanır; HasReport onun sinyalidir.
        if (e.PropertyName == nameof(ReportViewModel.HasReport))
            RefreshPreview();
    }

    private void RefreshPreview() => Preview.Show(_vm.LastReportDto, BuildHeader());

    /// <summary>
    /// Rapor künyesi: logo + oluşturan + zaman. Önizleme ve dışa aktarma AYNI
    /// künyeyi kullanır; ekranda görülen ile kâğıda basılan ayrışmasın.
    /// </summary>
    private ReportHeaderInfo BuildHeader()
    {
        var userContext = _services.GetService<IUserContext>();

        return new ReportHeaderInfo(
            CompanyLogo.Load(),
            userContext?.FullName,
            DateTime.Now);
    }

    private void TogglePreview_Click(object sender, RoutedEventArgs e)
    {
        var visible = PreviewPanel.Visibility == Visibility.Visible;

        if (visible)
        {
            _previewWidth            = PreviewColumn.Width;
            PreviewColumn.Width      = new GridLength(0);
            PreviewPanel.Visibility  = Visibility.Collapsed;
            TogglePreviewButton.Content = "Göster";
        }
        else
        {
            PreviewColumn.Width      = _previewWidth;
            PreviewPanel.Visibility  = Visibility.Visible;
            TogglePreviewButton.Content = "Gizle";
        }
    }

    // ── Dışa aktarma ─────────────────────────────────────────────────────

    private void ExportPdf_Click(object sender, RoutedEventArgs e)
        => RunFileExport("PDF Dosyası|*.pdf", "pdf",
            (svc, report, path) => svc.ExportToPdf(report, path, BuildHeader()));

    private void ExportExcel_Click(object sender, RoutedEventArgs e)
        => RunFileExport("Excel Dosyası|*.xlsx", "xlsx",
            (svc, report, path) => svc.ExportToExcel(report, path, BuildHeader()));

    private void ExportCsv_Click(object sender, RoutedEventArgs e)
        => RunFileExport("CSV Dosyası|*.csv", "csv",
            (svc, report, path) => svc.ExportToCsv(report, path));

    /// <summary>
    /// Panoya SEKME AYRAÇLI kopyalar: Excel'e yapıştırıldığında hücrelere dağılır.
    /// Dosya kaydetme adımı olmadığı için hızlı paylaşımda en çok kullanılan yol budur.
    /// </summary>
    private void CopyToClipboard_Click(object sender, RoutedEventArgs e)
    {
        var report = _vm.LastReportDto;
        if (report is null) return;

        var dialogService = _services.GetRequiredService<IDialogService>();

        try
        {
            var text = _services.GetRequiredService<IReportExportService>()
                                .BuildDelimitedText(report, "\t");

            Clipboard.SetText(text);
            WriteExportAudit("Pano", report);

            dialogService.ShowSuccess("Rapor panoya kopyalandı. Excel'e yapıştırabilirsiniz.");
        }
        catch (Exception ex)
        {
            // Pano başka bir uygulama tarafından kilitlenmiş olabilir — sessiz kalmasın.
            _services.GetService<ISystemLogService>()?.LogErrorAsync(
                "Report", "Rapor panoya kopyalanamadı", ex, source: nameof(ReportScreen));
            dialogService.ShowError("Rapor panoya kopyalanamadı. Panoyu kullanan başka bir uygulama olabilir.");
        }
    }

    private void RunFileExport(string filter, string extension,
                               Action<IReportExportService, ReportDto, string> export)
    {
        var report = _vm.LastReportDto;
        if (report is null) return;

        var dialogService = _services.GetRequiredService<IDialogService>();

        var dialog = new SaveFileDialog
        {
            Title      = "Raporu Kaydet",
            Filter     = filter,
            FileName   = $"rapor_{FilenameSuffix(report)}.{extension}",
            DefaultExt = extension
        };

        if (dialog.ShowDialog() != true) return;

        var filePath    = dialog.FileName;
        string? partial = filePath;

        try
        {
            export(_services.GetRequiredService<IReportExportService>(), report, filePath);
            partial = null;

            WriteExportAudit(Path.GetFileName(filePath), report);

            dialogService.ShowSuccess($"Rapor başarıyla kaydedildi.\n{filePath}");
        }
        catch (IOException ex) when ((ex.HResult & 0xFFFF) == 32)
        {
            dialogService.ShowError("Dosya başka bir program tarafından kullanılıyor. Kapatıp tekrar deneyin.");
        }
        catch (Exception ex)
        {
            _services.GetService<ISystemLogService>()?.LogErrorAsync(
                "Report", "Rapor dışa aktarma başarısız", ex, source: nameof(ReportScreen));
            dialogService.ShowError("Dosya kaydedilirken beklenmeyen bir hata oluştu.");
        }
        finally
        {
            // Yarım kalan dosya bırakılmaz; kullanıcı onu geçerli sanabilir.
            if (partial is not null && File.Exists(partial))
                try { File.Delete(partial); } catch { /* temizlik başarısızlığı akışı bozmamalı */ }
        }
    }

    /// <summary>
    /// Finansal veri dışa aktarımı denetlenir (uyum gereği) — hedef ister dosya
    /// ister pano olsun. WriteAsync hata fırlatmaz, akışı bloklamaz.
    /// </summary>
    private void WriteExportAudit(string target, ReportDto report)
    {
        var userContext = _services.GetService<IUserContext>();
        if (userContext is null) return;

        _ = _services.GetRequiredService<IAuditLogService>().WriteAsync(
            AuditAction.ReportExported,
            userContext.UserId, userContext.FullName,
            "Report", null,
            null, $"Hedef: {target} | {ReportPreviewView.FormatDateRange(report)}");
    }

    private static string FilenameSuffix(ReportDto report)
    {
        if (report.StartDate.HasValue && report.EndDate.HasValue)
            return $"{report.StartDate:yyyy-MM-dd}_{report.EndDate:yyyy-MM-dd}";
        return "tum_zamanlar";
    }
}
