using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows.Input;
using Serilog;
using YonetimFinansalIslemTakipSistemi.Application.Features.ReportTemplates;
using YonetimFinansalIslemTakipSistemi.Application.Features.ReportTemplates.DeleteReportTemplate;
using YonetimFinansalIslemTakipSistemi.Application.Features.ReportTemplates.GetReportTemplateList;
using YonetimFinansalIslemTakipSistemi.Application.Features.ReportTemplates.SaveReportTemplate;
using YonetimFinansalIslemTakipSistemi.Application.Features.Reports.Queries.GetReport;
using YonetimFinansalIslemTakipSistemi.Domain.Enums;
using YonetimFinansalIslemTakipSistemi.Domain.Extensions;
using YonetimFinansalIslemTakipSistemi.UI.Abstractions;
using YonetimFinansalIslemTakipSistemi.UI.Common;

namespace YonetimFinansalIslemTakipSistemi.UI.ViewModels.Reports;

public class ReportViewModel : INotifyPropertyChanged
{
    private readonly GetReportHandler _handler;
    private readonly IDialogService   _dialogService;

    private readonly SaveReportTemplateHandler    _saveTemplateHandler;
    private readonly GetReportTemplateListHandler _templateListHandler;
    private readonly DeleteReportTemplateHandler  _deleteTemplateHandler;

    private DateTime? _startDate = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
    private DateTime? _endDate   = DateTime.Today;
    private bool      _isLoading;
    private string?   _errorMessage;

    private string?   _selectedTransactionType;
    private string?   _selectedCurrencyType;
    private string?   _descriptionFilter;
    private bool      _showTransactionDetails;

    // Son başarılı yükleme sonucu — önizleme ve export için önbellek
    public ReportDto? LastReportDto { get; private set; }

    private bool _hasReport;
    public bool HasReport
    {
        get => _hasReport;
        private set { _hasReport = value; OnPropertyChanged(); }
    }

    // Para birimi özet kartları — her zaman 3 nesne; boşken sıfırlı
    private CurrencySummaryDto _trySummary = EmptySummary(CurrencyType.TRY, "TL");
    private CurrencySummaryDto _usdSummary = EmptySummary(CurrencyType.USD, "USD");
    private CurrencySummaryDto _eurSummary = EmptySummary(CurrencyType.EUR, "EUR");

    public DateTime? StartDate
    {
        get => _startDate;
        set { _startDate = value; OnPropertyChanged(); }
    }

    public DateTime? EndDate
    {
        get => _endDate;
        set { _endDate = value; OnPropertyChanged(); }
    }

    public bool IsLoading
    {
        get => _isLoading;
        set { _isLoading = value; OnPropertyChanged(); }
    }

    public string? ErrorMessage
    {
        get => _errorMessage;
        set { _errorMessage = value; OnPropertyChanged(); }
    }

    // ── Filtreler ──────────────────────────────────────────────────────────────

    public IReadOnlyList<string> TransactionTypeOptions { get; } =
        new[] { "Tüm türler", "Giriş", "Çıkış" };

    public IReadOnlyList<string> CurrencyTypeOptions { get; } =
        new[] { "Tüm para birimleri", "TRY", "USD", "EUR" };

    public string? SelectedTransactionType
    {
        get => _selectedTransactionType;
        set { _selectedTransactionType = value; OnPropertyChanged(); }
    }

    public string? SelectedCurrencyType
    {
        get => _selectedCurrencyType;
        set { _selectedCurrencyType = value; OnPropertyChanged(); }
    }

    public string? DescriptionFilter
    {
        get => _descriptionFilter;
        set { _descriptionFilter = value; OnPropertyChanged(); }
    }

    /// <summary>True ise rapor detay satırları da yüklenir ve gösterilir.</summary>
    public bool ShowTransactionDetails
    {
        get => _showTransactionDetails;
        set { _showTransactionDetails = value; OnPropertyChanged(); OnPropertyChanged(nameof(HasDetails)); }
    }

    // ── Para birimi özet kartları ──────────────────────────────────────────────

    public CurrencySummaryDto TrySummary
    {
        get => _trySummary;
        private set { _trySummary = value; OnPropertyChanged(); }
    }

    public CurrencySummaryDto UsdSummary
    {
        get => _usdSummary;
        private set { _usdSummary = value; OnPropertyChanged(); }
    }

    public CurrencySummaryDto EurSummary
    {
        get => _eurSummary;
        private set { _eurSummary = value; OnPropertyChanged(); }
    }

    // ── İşlem türü özet tablosu ────────────────────────────────────────────────

    /// <summary>
    /// DataGrid için düzleştirilmiş işlem türü satırları.
    /// Giriş → Alacak kolonuna, Çıkış → Borç kolonuna yazılır.
    /// </summary>
    public ObservableCollection<TransactionTypeRow> TypeRows { get; } = new();

    // ── Detay satırları ────────────────────────────────────────────────────────

    /// <summary>ShowTransactionDetails=true ve veri varsa dolu. DataGrid kaynağı.</summary>
    public ObservableCollection<TransactionDetailRow> DetailRows { get; } = new();

    /// <summary>Detay DataGrid görünürlüğü için binding hedefi.</summary>
    public bool HasDetails => ShowTransactionDetails && DetailRows.Count > 0;

    // ── Rapor şablonları ───────────────────────────────────────────────────────

    /// <summary>
    /// Şablonların hangi rapora ait olduğunu belirler. Kasa raporunun şablonları
    /// başka bir raporun listesinde görünmemeli.
    /// </summary>
    public const string ReportTypeKey = "CashReport";

    /// <summary>Kayıtlı şablonlar — tüm kullanıcılar aynı listeyi görür.</summary>
    public ObservableCollection<ReportTemplateDto> Templates { get; } = new();

    private ReportTemplateDto? _selectedTemplate;
    private string?           _templateName;

    /// <summary>
    /// Seçilen şablon. Seçim yapıldığında filtreler UYGULANIR ama rapor
    /// KENDİLİĞİNDEN çalıştırılmaz — kullanıcı isterse filtreyi düzeltip
    /// sonra "Raporu Getir" der. Sessizce sorgu atmak beklenmedik olurdu.
    /// </summary>
    public ReportTemplateDto? SelectedTemplate
    {
        get => _selectedTemplate;
        set
        {
            _selectedTemplate = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasSelectedTemplate));

            if (value is null) return;

            ApplyFilters(value.FiltersJson);
            TemplateName = value.Name;   // aynı adla üzerine kaydetmeyi kolaylaştırır
        }
    }

    public bool HasSelectedTemplate => _selectedTemplate is not null;

    /// <summary>Kaydedilecek şablonun adı. Satır içi alandan gelir; modal sormaz.</summary>
    public string? TemplateName
    {
        get => _templateName;
        set { _templateName = value; OnPropertyChanged(); }
    }

    // ── Komutlar ───────────────────────────────────────────────────────────────

    public ICommand LoadReportCommand   { get; }
    public ICommand SaveTemplateCommand { get; }
    public ICommand DeleteTemplateCommand { get; }

    public ReportViewModel(
        GetReportHandler              handler,
        IDialogService                dialogService,
        SaveReportTemplateHandler     saveTemplateHandler,
        GetReportTemplateListHandler  templateListHandler,
        DeleteReportTemplateHandler   deleteTemplateHandler)
    {
        _handler               = handler;
        _dialogService         = dialogService;
        _saveTemplateHandler   = saveTemplateHandler;
        _templateListHandler   = templateListHandler;
        _deleteTemplateHandler = deleteTemplateHandler;

        LoadReportCommand     = new RelayCommand(async () => await LoadAsync(), () => !_isLoading);
        SaveTemplateCommand   = new RelayCommand(async () => await SaveTemplateAsync());
        DeleteTemplateCommand = new RelayCommand(async () => await DeleteTemplateAsync(), () => HasSelectedTemplate);
    }

    /// <summary>Şablon listesini tazeler. Ekran açılışında ve her değişiklikten sonra çağrılır.</summary>
    public async Task LoadTemplatesAsync()
    {
        try
        {
            var list = await _templateListHandler.HandleAsync(ReportTypeKey);

            var previous = _selectedTemplate?.Id;

            Templates.Clear();
            foreach (var t in list) Templates.Add(t);

            // Seçim ANAHTARLA geri kurulur; sıra değişmiş olabilir
            _selectedTemplate = previous is null
                ? null
                : Templates.FirstOrDefault(t => t.Id == previous);

            OnPropertyChanged(nameof(SelectedTemplate));
            OnPropertyChanged(nameof(HasSelectedTemplate));
        }
        catch (Exception ex)
        {
            // Şablonlar yüklenemese de rapor çalışmaya devam etmeli
            Log.Warning(ex, "Rapor şablonları yüklenemedi");
        }
    }

    private async Task SaveTemplateAsync()
    {
        var name = TemplateName?.Trim();

        if (string.IsNullOrWhiteSpace(name))
        {
            _dialogService.ShowWarning("Şablonu kaydetmek için bir ad yazın.");
            return;
        }

        // Şablonlar ORTAK: aynı adın üzerine yazmak herkesi etkiler, açıkça sorulur.
        var existing = Templates.FirstOrDefault(
            t => string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase));

        if (existing is not null &&
            !_dialogService.ShowConfirmation(
                $"\"{name}\" adlı şablon zaten var ve tüm kullanıcılar tarafından kullanılıyor.\n" +
                "Mevcut şablonun filtreleri bu ekrandakilerle değiştirilsin mi?",
                "Şablonun Üzerine Yaz"))
            return;

        var result = await _saveTemplateHandler.HandleAsync(
            new SaveReportTemplateRequest(name, ReportTypeKey, CaptureFiltersJson()));

        if (!result.Success)
        {
            _dialogService.ShowError(result.ErrorMessage ?? "Şablon kaydedilemedi.");
            return;
        }

        await LoadTemplatesAsync();

        _selectedTemplate = Templates.FirstOrDefault(t => t.Id == result.Data!.Id);
        OnPropertyChanged(nameof(SelectedTemplate));
        OnPropertyChanged(nameof(HasSelectedTemplate));

        _dialogService.ShowSuccess($"\"{name}\" şablonu kaydedildi.");
    }

    private async Task DeleteTemplateAsync()
    {
        var template = _selectedTemplate;
        if (template is null) return;

        if (!_dialogService.ShowConfirmation(
                $"\"{template.Name}\" şablonu silinsin mi?\n" +
                "Bu şablon tüm kullanıcılar tarafından kullanılıyor.",
                "Şablonu Sil"))
            return;

        var result = await _deleteTemplateHandler.HandleAsync(template.Id);

        if (!result.Success)
        {
            _dialogService.ShowError(result.ErrorMessage ?? "Şablon silinemedi.");
            return;
        }

        _selectedTemplate = null;
        TemplateName      = null;

        await LoadTemplatesAsync();
    }

    /// <summary>
    /// Ekrandaki filtre kombinasyonunu şablona yazılacak biçimde toplar.
    /// Alan adları şablon dosyasının sözleşmesidir; değişirse eski şablonlar
    /// o alanı kaybeder (okuyan taraf bilinmeyen alanı yok sayar).
    /// </summary>
    public string CaptureFiltersJson() =>
        JsonSerializer.Serialize(new ReportFilterState(
            StartDate, EndDate, SelectedTransactionType, SelectedCurrencyType,
            DescriptionFilter, ShowTransactionDetails,
            ShowLogo, ShowGeneratedBy, ShowGeneratedAt, ShowPeriod));

    // ── Künyede gösterilecek bilgiler ──────────────────────────────────────
    //
    // Kullanıcı hangi bilgilerin rapora basılacağını seçer. Seçim ÖNİZLEMEDE ve
    // PDF'te aynı şekilde uygulanır — ikisi ayrı davranırsa kullanıcı gördüğünden
    // farklı bir belge basar.

    private bool _showLogo        = true;
    private bool _showGeneratedBy = true;
    private bool _showGeneratedAt = true;
    private bool _showPeriod      = true;

    public bool ShowLogo
    {
        get => _showLogo;
        set { _showLogo = value; OnPropertyChanged(); OnPropertyChanged(nameof(HeaderOptions)); }
    }

    public bool ShowGeneratedBy
    {
        get => _showGeneratedBy;
        set { _showGeneratedBy = value; OnPropertyChanged(); OnPropertyChanged(nameof(HeaderOptions)); }
    }

    /// <summary>Raporun ÜRETİLDİĞİ an — künyede "Rapor Tarihi".</summary>
    public bool ShowGeneratedAt
    {
        get => _showGeneratedAt;
        set { _showGeneratedAt = value; OnPropertyChanged(); OnPropertyChanged(nameof(HeaderOptions)); }
    }

    /// <summary>Filtrede seçilen tarih aralığı — künyede "Tarih".</summary>
    public bool ShowPeriod
    {
        get => _showPeriod;
        set { _showPeriod = value; OnPropertyChanged(); OnPropertyChanged(nameof(HeaderOptions)); }
    }

    public ReportHeaderOptions HeaderOptions =>
        new(ShowLogo, ShowGeneratedBy, ShowGeneratedAt, ShowPeriod);

    /// <summary>
    /// Şablondaki filtreleri ekrana uygular. Bozuk ya da eski biçimli JSON
    /// kullanıcıyı engellemez — o şablon yok sayılır ve mevcut filtreler kalır.
    /// </summary>
    public void ApplyFilters(string? filtersJson)
    {
        if (string.IsNullOrWhiteSpace(filtersJson)) return;

        ReportFilterState? state;
        try
        {
            state = JsonSerializer.Deserialize<ReportFilterState>(filtersJson);
        }
        catch (JsonException ex)
        {
            Log.Warning(ex, "Rapor şablonundaki filtreler okunamadı");
            return;
        }

        if (state is null) return;

        StartDate               = state.StartDate;
        EndDate                 = state.EndDate;
        SelectedTransactionType = state.TransactionType;
        SelectedCurrencyType    = state.CurrencyType;
        DescriptionFilter       = state.Description;
        ShowTransactionDetails  = state.ShowDetails;

        ShowLogo        = state.ShowLogo;
        ShowGeneratedBy = state.ShowGeneratedBy;
        ShowGeneratedAt = state.ShowGeneratedAt;
        ShowPeriod      = state.ShowPeriod;
    }

    public async Task LoadAsync()
    {
        if (_isLoading) return;

        IsLoading    = true;
        ErrorMessage = null;

        try
        {
            var result = await _handler.HandleAsync(new GetReportQuery
            {
                StartDate              = StartDate,
                EndDate                = EndDate,
                TransactionType        = ParseTransactionType(SelectedTransactionType),
                CurrencyType           = ParseCurrencyType(SelectedCurrencyType),
                DescriptionContains    = string.IsNullOrWhiteSpace(DescriptionFilter) ? null : DescriptionFilter.Trim(),
                ShowTransactionDetails = ShowTransactionDetails
            });

            if (!result.Success)
            {
                ErrorMessage = result.ErrorMessage;
                return;
            }

            var dto = result.Data!;

            LastReportDto = dto;
            HasReport     = true;

            // Para birimi kartlarını güncelle (filtre uygulanmış veriyle)
            TrySummary = dto.CurrencySummaries.FirstOrDefault(c => c.Currency == CurrencyType.TRY)
                         ?? EmptySummary(CurrencyType.TRY, "TL");
            UsdSummary = dto.CurrencySummaries.FirstOrDefault(c => c.Currency == CurrencyType.USD)
                         ?? EmptySummary(CurrencyType.USD, "USD");
            EurSummary = dto.CurrencySummaries.FirstOrDefault(c => c.Currency == CurrencyType.EUR)
                         ?? EmptySummary(CurrencyType.EUR, "EUR");

            // İşlem türü özet tablosu — Giriş→Alacak, Çıkış→Borç mantığıyla düzleştir
            TypeRows.Clear();
            foreach (var ts in dto.TransactionTypeSummaries)
            {
                decimal tryAmt = 0, usdAmt = 0, eurAmt = 0;
                int     tryCnt = 0, usdCnt = 0, eurCnt = 0;

                foreach (var ca in ts.AmountsByCurrency)
                {
                    switch (ca.Currency)
                    {
                        case CurrencyType.TRY: tryAmt = ca.TotalAmount; tryCnt = ca.Count; break;
                        case CurrencyType.USD: usdAmt = ca.TotalAmount; usdCnt = ca.Count; break;
                        case CurrencyType.EUR: eurAmt = ca.TotalAmount; eurCnt = ca.Count; break;
                    }
                }

                // Giriş = Borç (alan borçludur), Çıkış = Alacak (veren alacaklıdır).
                //
                // DÜZELTME (1.0.1.4): bu tablo eskiden TERSİNİ yazıyordu. Aynı rapor
                // ekranda bir kolona, PDF/Excel çıktısında diğer kolona düşüyordu;
                // kullanıcı ekranla belgeyi karşılaştırdığında sayılar yer değiştirmiş
                // görünüyordu. Tek doğru kaynak önizleme ve dışa aktarma yoludur.
                var isInflow = ts.TransactionType.GetFinancialDirection() == FinancialDirection.Inflow;
                TypeRows.Add(new TransactionTypeRow(
                    ts.TypeDisplay,
                    TryBorc:   isInflow ? tryAmt : 0m,
                    TryAlacak: isInflow ? 0m     : tryAmt,
                    TryCount:  tryCnt,
                    UsdBorc:   isInflow ? usdAmt : 0m,
                    UsdAlacak: isInflow ? 0m     : usdAmt,
                    UsdCount:  usdCnt,
                    EurBorc:   isInflow ? eurAmt : 0m,
                    EurAlacak: isInflow ? 0m     : eurAmt,
                    EurCount:  eurCnt));
            }

            // Detay satırları
            DetailRows.Clear();
            if (dto.TransactionDetails is not null)
            {
                foreach (var d in dto.TransactionDetails)
                {
                    DetailRows.Add(new TransactionDetailRow(
                        d.TransactionDate.ToString("dd.MM.yyyy"),
                        d.Description,
                        d.TypeDisplay,
                        d.CurrencyDisplay,
                        d.Borc,
                        d.Alacak,
                        d.Balance));
                }
            }
            OnPropertyChanged(nameof(HasDetails));
        }
        catch (Exception ex)
        {
            // Kullanıcıya genel mesaj gösterilir; tam hata teşhis için loglanır (aksi halde iz kalmaz)
            Log.Warning(ex, "Rapor yüklenemedi");
            _dialogService.ShowError("Rapor yüklenirken beklenmeyen bir hata oluştu.");
        }
        finally
        {
            IsLoading = false;
        }
    }

    private static CurrencySummaryDto EmptySummary(CurrencyType currency, string display)
        => new() { Currency = currency, CurrencyDisplay = display };

    private static TransactionType? ParseTransactionType(string? display) => display switch
    {
        "Giriş" => TransactionType.Giris,
        "Çıkış" => TransactionType.Cikis,
        _       => null
    };

    private static CurrencyType? ParseCurrencyType(string? display) => display switch
    {
        "TRY" => CurrencyType.TRY,
        "USD" => CurrencyType.USD,
        "EUR" => CurrencyType.EUR,
        _     => null
    };

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

/// <summary>
/// Rapor şablonunda saklanan filtre kombinasyonu.
///
/// Şablonun disk/DB sözleşmesi budur: alan adları değişirse eski şablonlar o alanı
/// kaybeder. Bu yüzden alanlar EKLENİR, yeniden adlandırılmaz. Eksik alan varsayılan
/// değeriyle gelir; bilinmeyen alan yok sayılır.
/// </summary>
public record ReportFilterState(
    DateTime? StartDate,
    DateTime? EndDate,
    string?   TransactionType,
    string?   CurrencyType,
    string?   Description,
    bool      ShowDetails,

    // Künyede gösterilecek bilgiler. Şablonla BİRLİKTE saklanır — ikinci bir
    // tercih sistemi kurulmaz. Eski şablonlarda bu alanlar yoktur ve varsayılan
    // (hepsi açık) değeriyle gelir; görünüm değişmez.
    bool ShowLogo        = true,
    bool ShowGeneratedBy = true,
    bool ShowGeneratedAt = true,
    bool ShowPeriod      = true);

/// <summary>
/// DataGrid bağlaması için düzleştirilmiş işlem türü satırı.
/// Giriş işlemi tutarları Alacak, Çıkış işlemi tutarları Borç kolonuna yazılır.
/// </summary>
public record TransactionTypeRow(
    string  TypeDisplay,
    decimal TryBorc,   decimal TryAlacak,  int TryCount,
    decimal UsdBorc,   decimal UsdAlacak,  int UsdCount,
    decimal EurBorc,   decimal EurAlacak,  int EurCount);

/// <summary>
/// Detay DataGrid için satır modeli.
/// Balance = para birimi bazlı kümülatif bakiye (rapor döneminin başından itibaren).
/// </summary>
public record TransactionDetailRow(
    string  Date,
    string  Description,
    string  TypeDisplay,
    string  CurrencyDisplay,
    decimal Borc,
    decimal Alacak,
    decimal Balance);
