using System.Windows;
using System.Windows.Controls;
using Hublot.Common;

namespace HublotCore;

/// <summary>
/// Durée personnalisée de Caféine (menu de la tasse › Autre durée…) : heures et minutes, puis la durée est envoyée
/// au service (<see cref="Native.PostCaffeine"/>). <paramref name="kind"/> : 1 « maintenir actif pendant »,
/// 2 « éteindre le PC dans », 3 « mettre en veille dans » (3.9.5), 4 « mettre en veille prolongée dans » (3.9.6) — le wParam du message envoyé au service.
/// </summary>
internal sealed class CaffeineDurationDialog : Window
{
    private readonly ComboBox _hours = new() { Width = 90 }, _minutes = new() { Width = 90 };
    private readonly TextBlock _error = new() { Margin = new Thickness(0, 12, 0, 0), TextWrapping = TextWrapping.Wrap, Visibility = Visibility.Collapsed };
    private readonly int _kind;

    public CaffeineDurationDialog(int kind)
    {
        _kind = kind is >= 2 and <= 4 ? kind : 1;
        Title = L.T("Caf.Name");
        SizeToContent = SizeToContent.WidthAndHeight;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Topmost = true;

        for (int h = 0; h <= 23; h++) _hours.Items.Add($"{h} h");
        for (int m = 0; m < 60; m += 5) _minutes.Items.Add($"{m} min");
        _hours.SelectedIndex = 1;
        _minutes.SelectedIndex = 0;

        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 16, 0, 0) };
        row.Children.Add(_hours);
        row.Children.Add(new TextBlock { Width = 12 });
        row.Children.Add(_minutes);

        var start = new Button { Content = L.T("Caf.Dialog.Start"), IsDefault = true, Padding = new Thickness(16, 6, 16, 6), MinWidth = 110 };
        var cancel = new Button { Content = L.T("Annuler"), IsCancel = true, Padding = new Thickness(16, 6, 16, 6), MinWidth = 110, Margin = new Thickness(8, 0, 0, 0) };
        start.Click += (_, _) => Start();
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 24, 0, 0) };
        buttons.Children.Add(start);
        buttons.Children.Add(cancel);

        var panel = new StackPanel { Margin = new Thickness(24), MinWidth = 320 };
        panel.Children.Add(new TextBlock { Text = L.T(_kind switch { 2 => "Caf.Dialog.Shutdown", 3 => "Caf.Dialog.Sleep", 4 => "Caf.Dialog.Hibernate", _ => "Caf.Dialog.Timed" }), FontSize = 16, FontWeight = FontWeights.SemiBold });
        panel.Children.Add(row);
        panel.Children.Add(_error);
        panel.Children.Add(buttons);
        Content = panel;
    }

    private void Start()
    {
        int minutes = _hours.SelectedIndex * 60 + _minutes.SelectedIndex * 5;
        if (minutes <= 0)
        {
            ShowError(L.T("Caf.Dialog.Zero"));
            return;
        }
        if (!Native.PostCaffeine(_kind, minutes))
        {
            ShowError(L.T("Caf.Dialog.NotRunning"));
            return;
        }
        DialogResult = true;
    }

    private void ShowError(string text)
    {
        _error.Text = text;
        _error.Visibility = Visibility.Visible;
    }
}
