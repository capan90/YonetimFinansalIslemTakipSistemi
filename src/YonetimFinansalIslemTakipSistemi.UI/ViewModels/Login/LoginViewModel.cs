using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using YonetimFinansalIslemTakipSistemi.Application.Features.Settings.UserPreferences;
using YonetimFinansalIslemTakipSistemi.Application.Interfaces.Services;
using YonetimFinansalIslemTakipSistemi.UI.Common;

namespace YonetimFinansalIslemTakipSistemi.UI.ViewModels.Login;

public class LoginViewModel : INotifyPropertyChanged
{
    private readonly IAuthenticationService _authService;
    private readonly IUserSession _userSession;
    private readonly GetUserPreferenceHandler _preferenceHandler;
    private string  _userName     = string.Empty;
    private string  _password     = string.Empty;
    private string? _errorMessage;

    public string UserName
    {
        get => _userName;
        set { _userName = value; OnPropertyChanged(); }
    }

    public string Password
    {
        get => _password;
        set { _password = value; OnPropertyChanged(); }
    }

    public string? ErrorMessage
    {
        get => _errorMessage;
        set { _errorMessage = value; OnPropertyChanged(); }
    }

    // ── Alan bazlı hatalar ─────────────────────────────────────────────────
    //
    // Hata mesajı, HANGİ ALANLA ilgiliyse onun altında görünür ve o alan
    // kırmızı çerçeveyle işaretlenir. Formun altındaki tek satır, hangi alanı
    // düzeltmesi gerektiğini kullanıcıya söylemiyordu.

    private string? _userNameError;
    private string? _passwordError;

    public string? UserNameError
    {
        get => _userNameError;
        private set { _userNameError = value; OnPropertyChanged(); OnPropertyChanged(nameof(HasUserNameError)); }
    }

    public string? PasswordError
    {
        get => _passwordError;
        private set { _passwordError = value; OnPropertyChanged(); OnPropertyChanged(nameof(HasPasswordError)); }
    }

    public bool HasUserNameError => !string.IsNullOrEmpty(_userNameError);
    public bool HasPasswordError => !string.IsNullOrEmpty(_passwordError);

    /// <summary>
    /// Oturumu açık tutma tercihi — yalnızca KULLANICI ADI hatırlanır, şifre asla.
    /// Yerel tercih dosyasında saklanır; merkezî veritabanına yazılmaz.
    /// </summary>
    public bool RememberMe
    {
        get => _rememberMe;
        set { _rememberMe = value; OnPropertyChanged(); }
    }
    private bool _rememberMe = true;

    private void ClearErrors()
    {
        UserNameError = null;
        PasswordError = null;
        ErrorMessage  = null;
    }

    /// <summary>
    /// Başarılı girişte tetiklenir; App.xaml.cs bu callback'i dinleyerek MainWindow'u açar.
    /// Func&lt;Task&gt; — LoginWindow burada username'i await ile kaydeder, ardından DialogResult=true.
    /// ViewModel pencere veya navigasyon referansı tutmaz.
    /// </summary>
    public Func<Task>? LoginCompleted { get; set; }

    public ICommand LoginCommand { get; }

    public LoginViewModel(
        IAuthenticationService authService,
        IUserSession userSession,
        GetUserPreferenceHandler preferenceHandler)
    {
        _authService       = authService;
        _userSession       = userSession;
        _preferenceHandler = preferenceHandler;
        LoginCommand = new RelayCommand(async () => await ExecuteLoginAsync());
    }

    private async Task ExecuteLoginAsync()
    {
        ClearErrors();

        // İki alan da BİRLİKTE denetlenir: kullanıcı önce birini, sonra diğerini
        // düzeltmek için iki kez denemek zorunda kalmasın.
        if (string.IsNullOrWhiteSpace(UserName))
            UserNameError = "Kullanıcı adını girin.";

        if (string.IsNullOrWhiteSpace(Password))
            PasswordError = "Şifrenizi girin.";

        if (HasUserNameError || HasPasswordError)
            return;

        var result = await _authService.AuthenticateAsync(UserName, Password);

        if (result.Success)
        {
            // Oturum bağlamını singleton'a yaz; izinler giriş sırasında DB'den yüklenir
            _userSession.SetUser(result.UserId!.Value, result.FullName!, result.Permissions);

            // Harf tercihi kullanıcı bazlıdır ve girişte oturuma yüklenir
            var preference = await _preferenceHandler.HandleAsync();
            _userSession.SetTextCasePreference(preference);

            if (LoginCompleted is not null)
                await LoginCompleted();
        }
        else
        {
            // Kimlik doğrulama hatası hangi alandan geldiği söylenemez (hangisinin
            // yanlış olduğunu bildirmek saldırgana bilgi verir). Mesaj şifre alanının
            // altında gösterilir ve İKİ alan da işaretlenir — kullanıcı ikisini de
            // gözden geçirsin.
            PasswordError = result.ErrorMessage ?? "Kullanıcı adı veya şifre hatalı.";
            UserNameError = " ";   // yalnızca çerçeveyi işaretler, ikinci bir metin yazmaz
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
