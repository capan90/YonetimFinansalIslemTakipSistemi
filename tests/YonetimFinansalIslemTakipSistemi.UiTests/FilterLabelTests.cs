using System.Text;
using System.Text.RegularExpressions;
using YonetimFinansalIslemTakipSistemi.Application;
using YonetimFinansalIslemTakipSistemi.UI.ViewModels.Cargo;
using YonetimFinansalIslemTakipSistemi.UI.ViewModels.CashTransactions;
using YonetimFinansalIslemTakipSistemi.UI.ViewModels.ExchangeRates;
using YonetimFinansalIslemTakipSistemi.UI.ViewModels.SystemLogs;

namespace YonetimFinansalIslemTakipSistemi.UiTests;

/// <summary>
/// FİLTRE ETİKETLERİ (Faz G7).
///
/// UX raporunun B-24 bulgusu: "Etiketsiz filtre kutuları: '(Tümü)' ne
/// filtreliyor?"
///
/// Sistem Logları ekranında üç açılır liste yan yana duruyordu ve üçünün de
/// ilk seçeneği "(Tümü)" idi. Kullanıcı hangisinin neyi kapsadığını ancak
/// yanındaki etiketten çıkarabiliyordu; açılır liste kapalıyken üç kutu da
/// aynı görünüyordu.
///
/// TEHLİKE: bu dizeler AYNI ZAMANDA NÖBETÇİ DEĞERDİR — filtre mantığı
/// "seçim == (Tümü) ise filtreleme" diye karşılaştırır. Görünen metni
/// değiştirip karşılaştırmayı unutmak filtreyi SESSİZCE bozar: kullanıcı
/// "tümü"nü seçer, liste boş gelir, hata da görünmez.
///
/// Bu yüzden metinler sabit olarak tutulur ve testler ikisinin ayrışmadığını
/// sabitler.
/// </summary>
public class FilterLabelTests
{
    // ── Nöbetçi değer = görünen metin ────────────────────────────────────

    /// <summary>
    /// Seçenek listesinin İLK öğesi, "filtre yok" nöbetçi değeriyle AYNI
    /// olmalı. Ayrışırsa kullanıcı listeden seçtiği öğe hiçbir karşılaştırmaya
    /// uymaz ve filtre temizlenemez.
    /// </summary>
    [Fact]
    public void Sistem_loglari_nobetci_degerleri_listeyle_ayni() => ThemeTestHost.Run(() =>
    {
        var vm = new SystemLogsViewModel(new NoOpLogService(), new ShellTestDoubles.FakeUserContext());

        Assert.Equal(SystemLogsViewModel.AllLevels,     vm.LevelOptions[0]);
        Assert.Equal(SystemLogsViewModel.AllCategories, vm.CategoryOptions[0]);
        Assert.Equal(SystemLogsViewModel.AllStatuses,   vm.StatusOptions[0]);

        // Varsayılan seçim de nöbetçi değer olmalı — açılışta filtre yok
        Assert.Equal(SystemLogsViewModel.AllLevels,     vm.SelectedLevel);
        Assert.Equal(SystemLogsViewModel.AllCategories, vm.SelectedCategory);
        Assert.Equal(SystemLogsViewModel.AllStatuses,   vm.SelectedStatus);
    });

    /// <summary>
    /// Bakiye kartına tıklamak para birimi filtresini nöbetçi değere
    /// döndürür. Kod-arkası ham dize kullanırsa filtre temizlenemez —
    /// kullanıcı karta ikinci kez tıklar, hiçbir şey olmaz.
    /// </summary>
    [Fact]
    public void Bakiye_karti_filtreyi_nobetci_degerle_temizliyor()
    {
        var code = File.ReadAllText(Path.Combine(UiSourceLocator.UiProjectDirectory,
            "Views", "CashTransactions", "CashTransactionsScreen.xaml.cs"), Encoding.UTF8);

        Assert.Contains("CashTransactionListViewModel.AllCurrencies", code, StringComparison.Ordinal);
    }

    // ── Etiketler kendini anlatıyor ──────────────────────────────────────

    /// <summary>
    /// "Tümü" TEK BAŞINA kullanılmamalı — neyin tümü olduğu yazmalı.
    /// </summary>
    [Theory]
    [InlineData("Tüm seviyeler")]
    [InlineData("Tüm kategoriler")]
    [InlineData("Tüm durumlar")]
    [InlineData("Tüm öncelikler")]
    [InlineData("Tüm türler")]
    [InlineData("Tüm para birimleri")]
    public void Filtre_secenekleri_neyin_tumu_oldugunu_soyluyor(string label)
    {
        var found = Directory
            .EnumerateFiles(UiSourceLocator.UiProjectDirectory, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            .Any(f => File.ReadAllText(f, Encoding.UTF8).Contains($"\"{label}\"", StringComparison.Ordinal));

        Assert.True(found, $"'{label}' etiketi hiçbir yerde kullanılmıyor.");
    }

    /// <summary>
    /// BEKÇİ: çıplak "(Tümü)" / "Tümü" filtre seçeneği kalmamalı.
    ///
    /// Yorumlar hariç tutulur: taşıma kararını ANLATAN yorumlar bu metni
    /// geçiriyor.
    /// </summary>
    [Fact]
    public void Ciplak_tumu_secenegi_kalmadi()
    {
        var violations = new List<string>();

        foreach (var file in Directory.EnumerateFiles(
                     UiSourceLocator.UiProjectDirectory, "*.cs", SearchOption.AllDirectories))
        {
            if (file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")) continue;

            var code = File.ReadAllText(file, Encoding.UTF8);
            code = Regex.Replace(code, @"//[^\r\n]*", string.Empty);
            code = Regex.Replace(code, @"///[^\r\n]*", string.Empty);

            foreach (Match m in Regex.Matches(code, @"""\(?Tümü\)?"""))
                violations.Add($"{Path.GetFileName(file)}: {m.Value}");
        }

        Assert.True(violations.Count == 0,
            "Çıplak 'Tümü' seçeneği — neyin tümü olduğu yazmalı:\n  " + string.Join("\n  ", violations));
    }

    /// <summary>
    /// Kargo listesindeki iki filtre YAN YANA durur; ikisi de "Tümü" olsaydı
    /// kapalıyken ayırt edilemezlerdi.
    /// </summary>
    [Fact]
    public void Yan_yana_filtreler_birbirinden_ayirt_ediliyor()
    {
        Assert.NotEqual(CargoShipmentListViewModel.AllStatuses,
                        CargoShipmentListViewModel.AllPriorities);

        Assert.NotEqual(SystemLogsViewModel.AllLevels,     SystemLogsViewModel.AllCategories);
        Assert.NotEqual(SystemLogsViewModel.AllCategories, SystemLogsViewModel.AllStatuses);

        Assert.NotEqual(CashTransactionListViewModel.AllTypes,
                        CashTransactionListViewModel.AllCurrencies);
    }

    [Fact]
    public void Kur_ekrani_nobetci_degeri_tanimli()
    {
        Assert.Equal("Tüm para birimleri", ExchangeRateViewModel.AllCurrencies);
    }

    /// <summary>Sessiz, hiçbir şey yapmayan log servisi — VM kurulumu için.</summary>
    private sealed class NoOpLogService : Application.Interfaces.Services.ISystemLogService
    {
        public Task LogInfoAsync(string category, string message, string? source = null) => Task.CompletedTask;
        public Task LogWarningAsync(string category, string message, string? source = null) => Task.CompletedTask;
        public Task LogErrorAsync(string category, string message, Exception? exception = null, string? source = null) => Task.CompletedTask;
        public Task LogCriticalAsync(string category, string message, Exception? exception = null, string? source = null) => Task.CompletedTask;
        public Task<Application.Features.SystemLogs.PagedSystemLogResultDto> SearchAsync(
            Application.Features.SystemLogs.SystemLogSearchQuery query)
            => Task.FromResult(new Application.Features.SystemLogs.PagedSystemLogResultDto());
        public Task<Application.Features.SystemLogs.SystemLogDetailDto?> GetByIdAsync(Guid id)
            => Task.FromResult<Application.Features.SystemLogs.SystemLogDetailDto?>(null);
        public Task MarkResolvedAsync(Guid id, Guid resolvedByUserId, string? note) => Task.CompletedTask;
    }
}
