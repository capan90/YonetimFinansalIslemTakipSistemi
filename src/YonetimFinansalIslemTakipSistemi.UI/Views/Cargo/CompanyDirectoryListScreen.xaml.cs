using Microsoft.Extensions.DependencyInjection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using YonetimFinansalIslemTakipSistemi.Application.Features.CompanyDirectory.Commands.DeleteCompanyDirectory;
using YonetimFinansalIslemTakipSistemi.Application.Features.CompanyDirectory.Queries.GetCompanyDirectoryList;
using YonetimFinansalIslemTakipSistemi.Application.Interfaces.Services;
using YonetimFinansalIslemTakipSistemi.Domain.Enums;
using YonetimFinansalIslemTakipSistemi.UI.Abstractions;
using YonetimFinansalIslemTakipSistemi.UI.Common.Shell;
using YonetimFinansalIslemTakipSistemi.UI.ViewModels.Cargo;

namespace YonetimFinansalIslemTakipSistemi.UI.Views.Cargo;

public partial class CompanyDirectoryListScreen : UserControl
{

    /// <summary>
    /// Alt diyalogların sahibi AĞAÇTAN bulunur. Aynı ekran hem ince
    /// barındırıcı pencerede hem kabuk sekmesinde durabiliyor; sabit bir
    /// pencereye bağlanırsa diğerinde sahipsiz diyalog açardı.
    /// </summary>
    private Window? HostWindow => Window.GetWindow(this);
    private readonly IServiceProvider _services;
    private readonly CompanyDirectoryListViewModel _vm;
    private readonly IDialogService _dialogService;

    public CompanyDirectoryListScreen(IServiceProvider services)
    {
        InitializeComponent();
        _services      = services;
        _vm            = services.GetRequiredService<CompanyDirectoryListViewModel>();
        _dialogService = services.GetRequiredService<IDialogService>();
        DataContext    = _vm;

        // UI gizlemesi; asıl koruma handler seviyesindedir
        var userContext = services.GetRequiredService<IUserContext>();
        var canManage = userContext.HasPermission(PermissionType.CanManageCompanyDirectory);
        var manageVisibility = canManage ? Visibility.Visible : Visibility.Collapsed;
        NewButton.Visibility    = manageVisibility;
        EditButton.Visibility   = manageVisibility;
        DeleteButton.Visibility = manageVisibility;
        ImportButton.Visibility = manageVisibility;

        ScreenData.Bind(this, () => _vm.LoadAsync());
    }

    /// <summary>
    /// Listeyi tazeler ve KULLANICININ YERİNİ korur (Faz G9): seçili firma ve
    /// kaydırma konumu geri kurulur.
    ///
    /// 2000+ satırlık rehberde bu gerçek bir kazanç: kayıt düzenlenip
    /// kaydedildiğinde liste başa atlamıyor.
    /// </summary>
    private Task ReloadAsync() =>
        ScreenData.RefreshPreservingSelectionAsync(
            MainGrid,
            item => (item as CompanyDirectoryDto)?.Id,
            () => _vm.LoadAsync());

    private async void NewButton_Click(object sender, RoutedEventArgs e)
    {
        var form = new CompanyDirectoryEditWindow(_services) { Owner = HostWindow };
        if (form.ShowDialog() == true)
            await ReloadAsync();
    }

    private async void ImportButton_Click(object sender, RoutedEventArgs e)
    {
        var wizard = new DirectoryImportWindow(_services) { Owner = HostWindow };
        wizard.ShowDialog();
        // X ile kapatılsa bile içe aktarma yapıldıysa liste yenilenir
        if (wizard.ImportCompleted) await ReloadAsync();
    }

    private async void EditButton_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.Selected is null) return;
        var form = new CompanyDirectoryEditWindow(_services) { Owner = HostWindow };
        form.InitializeForEdit(_vm.Selected);
        if (form.ShowDialog() == true)
            await ReloadAsync();
    }

    private async void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.Selected is null) return;
        if (!_dialogService.ShowConfirmation(
                $"'{_vm.Selected.CompanyName}' kaydını silmek istediğinize emin misiniz?",
                "Firma Sil"))
            return;

        var handler     = _services.GetRequiredService<DeleteCompanyDirectoryHandler>();
        var userContext = _services.GetRequiredService<IUserContext>();

        var result = await handler.HandleAsync(new DeleteCompanyDirectoryRequest
        {
            Id              = _vm.Selected.Id,
            DeletedByUserId = userContext.UserId
        });

        if (!result.Success)
            _dialogService.ShowError(result.ErrorMessage ?? "Beklenmeyen bir hata oluştu.");
        else
            await ReloadAsync();
    }

    private async void MainGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (_vm.Selected is null) return;
        var form = new CompanyDirectoryEditWindow(_services) { Owner = HostWindow };
        form.InitializeForEdit(_vm.Selected);
        if (form.ShowDialog() == true)
            await ReloadAsync();
    }

    private async void SearchBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            await ReloadAsync();
    }
}
