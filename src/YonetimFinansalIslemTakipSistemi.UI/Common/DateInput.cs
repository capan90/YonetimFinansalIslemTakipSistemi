using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace YonetimFinansalIslemTakipSistemi.UI.Common;

/// <summary>
/// Tarih alanlarında kısa yazımlar ve sağ tık önerileri.
///
/// Tarih girmek en sık tekrarlanan işlerden biri ve bugünün tarihini yazmak için
/// takvim açmak ya da 10 karakter yazmak gerekiyordu. Artık <c>b</c> yazıp Enter'a
/// basmak yeterli.
///
/// Bir DAVRANIŞ olarak yazıldı ve DatePicker'ın örtük stiline bağlandı: her tarih
/// alanına tek tek kod eklemek gerekmez, yeni eklenen alanlar da kendiliğinden
/// aynı kısayolları kazanır.
/// </summary>
public static class DateInput
{
    /// <summary>Kısa yazım sözlüğü. Küçük harfe çevrilmiş, boşluksuz metinle eşleşir.</summary>
    private static readonly Dictionary<string, Func<DateTime>> Shortcuts =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["b"]      = () => DateTime.Today,
            ["bugun"]  = () => DateTime.Today,
            ["bugün"]  = () => DateTime.Today,
            ["d"]      = () => DateTime.Today.AddDays(-1),
            ["dun"]    = () => DateTime.Today.AddDays(-1),
            ["dün"]    = () => DateTime.Today.AddDays(-1),
            ["y"]      = () => DateTime.Today.AddDays(1),
            ["yarin"]  = () => DateTime.Today.AddDays(1),
            ["yarın"]  = () => DateTime.Today.AddDays(1),
            ["ab"]     = () => new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1),
            ["as"]     = () => new DateTime(DateTime.Today.Year, DateTime.Today.Month,
                                            DateTime.DaysInMonth(DateTime.Today.Year, DateTime.Today.Month)),
        };

    /// <summary>Kısa yazımı tarihe çevirir. Tanınmayan metinde null döner.</summary>
    public static DateTime? Resolve(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;

        var key = text.Trim();

        if (Shortcuts.TryGetValue(key, out var factory))
            return factory();

        // Sayı yazıldıysa AYIN GÜNÜ kabul edilir: "15" → içinde bulunulan ayın 15'i.
        // Tarih alanına tek başına bir sayı yazan kullanıcı gün kastediyor.
        if (int.TryParse(key, NumberStyles.None, CultureInfo.InvariantCulture, out var day)
            && day >= 1
            && day <= DateTime.DaysInMonth(DateTime.Today.Year, DateTime.Today.Month))
        {
            return new DateTime(DateTime.Today.Year, DateTime.Today.Month, day);
        }

        return null;
    }

    // ── Ekli özellik ─────────────────────────────────────────────────────

    public static readonly DependencyProperty EnabledProperty =
        DependencyProperty.RegisterAttached(
            "Enabled", typeof(bool), typeof(DateInput),
            new PropertyMetadata(false, OnEnabledChanged));

    public static void SetEnabled(DependencyObject element, bool value) => element.SetValue(EnabledProperty, value);
    public static bool GetEnabled(DependencyObject element) => (bool)element.GetValue(EnabledProperty);

    private static void OnEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not DatePicker picker) return;

        if ((bool)e.NewValue)
        {
            picker.Loaded   += OnLoaded;
            picker.Unloaded += OnUnloaded;

            if (picker.IsLoaded) Attach(picker);
        }
        else
        {
            picker.Loaded   -= OnLoaded;
            picker.Unloaded -= OnUnloaded;
            Detach(picker);
        }
    }

    private static void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is DatePicker picker) Attach(picker);
    }

    private static void OnUnloaded(object sender, RoutedEventArgs e)
    {
        // Ekran sekme değiştirdiğinde boşaltılır; abonelik bırakılmazsa aynı
        // alana her dönüşte bir kopya daha eklenirdi (bkz. Faz F4 tema aboneliği).
        if (sender is DatePicker picker) Detach(picker);
    }

    private static void Attach(DatePicker picker)
    {
        Detach(picker);   // çift abonelik olmasın

        picker.ContextMenu ??= BuildMenu(picker);

        if (FindTextBox(picker) is { } box)
        {
            box.PreviewKeyDown += OnPreviewKeyDown;
            box.LostFocus      += OnLostFocus;
        }
    }

    private static void Detach(DatePicker picker)
    {
        if (FindTextBox(picker) is not { } box) return;

        box.PreviewKeyDown -= OnPreviewKeyDown;
        box.LostFocus      -= OnLostFocus;
    }

    private static void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        if (sender is not TextBox box) return;

        if (TryApply(box)) e.Handled = true;
    }

    private static void OnLostFocus(object sender, RoutedEventArgs e)
    {
        if (sender is TextBox box) TryApply(box);
    }

    /// <summary>
    /// Kısa yazımı uygular. Tanınmayan metne DOKUNULMAZ — DatePicker'ın kendi
    /// tarih ayrıştırması çalışmaya devam eder ("15.03.2026" gibi tam yazımlar).
    /// </summary>
    private static bool TryApply(TextBox box)
    {
        var resolved = Resolve(box.Text);
        if (resolved is null) return false;

        if (FindPicker(box) is not { } picker) return false;

        picker.SelectedDate = resolved;
        box.Text            = resolved.Value.ToString("dd.MM.yyyy");
        box.CaretIndex      = box.Text.Length;

        return true;
    }

    private static ContextMenu BuildMenu(DatePicker picker)
    {
        var menu = new ContextMenu();

        void Add(string header, Func<DateTime> value)
        {
            var item = new MenuItem { Header = header };
            item.Click += (_, _) => picker.SelectedDate = value();
            menu.Items.Add(item);
        }

        Add("Bugün",     () => DateTime.Today);
        Add("Dün",       () => DateTime.Today.AddDays(-1));
        Add("Yarın",     () => DateTime.Today.AddDays(1));
        menu.Items.Add(new Separator());
        Add("Ayın başı", () => new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1));
        Add("Ayın sonu", () => new DateTime(DateTime.Today.Year, DateTime.Today.Month,
                                            DateTime.DaysInMonth(DateTime.Today.Year, DateTime.Today.Month)));

        return menu;
    }

    private static TextBox? FindTextBox(DatePicker picker) =>
        picker.Template?.FindName("PART_TextBox", picker) as TextBox
        ?? (picker.Template?.FindName("PART_TextBox", picker) as DatePickerTextBox);

    private static DatePicker? FindPicker(DependencyObject child)
    {
        for (var current = child; current is not null; current = System.Windows.Media.VisualTreeHelper.GetParent(current))
            if (current is DatePicker picker) return picker;

        return null;
    }
}
