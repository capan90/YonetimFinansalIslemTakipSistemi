using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using YonetimFinansalIslemTakipSistemi.Application.Features.Users.Queries.GetUsers;
using YonetimFinansalIslemTakipSistemi.UI.Common.Shell;
using YonetimFinansalIslemTakipSistemi.UI.ViewModels.Users;

namespace YonetimFinansalIslemTakipSistemi.UI.Views.Users;

public partial class UserManagementScreen : UserControl
{
    private readonly IServiceProvider _services;
    private readonly UserManagementViewModel _viewModel;

    public UserManagementScreen(IServiceProvider services)
    {
        InitializeComponent();
        _services  = services;
        _viewModel = services.GetRequiredService<UserManagementViewModel>();
        DataContext = _viewModel;

        ScreenData.Bind(this, () => _viewModel.LoadAsync());
    }

    /// <summary>
    /// Listeyi tazeler ve seçili kullanıcıyla kaydırma konumunu korur (Faz G9).
    /// </summary>
    private Task ReloadAsync() =>
        ScreenData.RefreshPreservingSelectionAsync(
            MainGrid,
            item => (item as UserDto)?.Id,
            () => _viewModel.LoadAsync());

    private async void AddButton_Click(object sender, RoutedEventArgs e)
    {
        var form = new UserFormWindow(_services);
        if (form.ShowDialog() == true)
            await ReloadAsync();
    }

    private async void EditButton_Click(object sender, RoutedEventArgs e)
    {
        if (_viewModel.SelectedUser is null) return;
        var form = new UserFormWindow(_services, _viewModel.SelectedUser);
        if (form.ShowDialog() == true)
            await ReloadAsync();
    }
}
