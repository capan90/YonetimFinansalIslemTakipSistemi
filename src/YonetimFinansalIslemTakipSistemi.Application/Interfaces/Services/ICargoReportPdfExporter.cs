using YonetimFinansalIslemTakipSistemi.Application.Features.CargoShipment.Queries.GetCargoReport;

namespace YonetimFinansalIslemTakipSistemi.Application.Interfaces.Services;

public interface ICargoReportPdfExporter
{
    /// <summary>
    /// Kargo raporunu PDF olarak üretir. <paramref name="header"/> ortak rapor
    /// künyesini taşır (logo, oluşturan, zaman); verilmezse künye yalnızca
    /// zaman damgasıyla basılır.
    /// </summary>
    byte[] Export(CargoReportDto report, ReportHeaderInfo? header = null);
}
