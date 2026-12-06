using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;

namespace ShadowColorizer.Windows;

public static class PromptDialogs
{
    public static async Task<string?> AskText(Window owner, string title, string message, string defaultValue)
    {
        string? result = null;
        var dialog = CreateDialog(title);

        var textBox = new TextBox { Text = defaultValue, MinWidth = 320 };
        var okButton = new Button { Content = "OK", IsDefault = true, MinWidth = 80, HorizontalContentAlignment = HorizontalAlignment.Center };
        var cancelButton = new Button { Content = "Cancel", IsCancel = true, MinWidth = 80, HorizontalContentAlignment = HorizontalAlignment.Center };
        okButton.Click += (_, _) => { result = textBox.Text ?? ""; dialog.Close(); };
        cancelButton.Click += (_, _) => dialog.Close();

        dialog.Content = new StackPanel
        {
            Margin = new Thickness(15),
            Spacing = 10,
            Children =
            {
                new TextBlock { Text = message },
                textBox,
                ButtonRow(okButton, cancelButton),
            },
        };
        dialog.Opened += (_, _) =>
        {
            textBox.Focus(NavigationMethod.Tab);
            textBox.SelectAll();
        };

        await dialog.ShowDialog(owner);
        return result;
    }

    public static async Task<int> AskChoice(Window owner, string title, string message, params string[] choices)
    {
        int result = -1;
        var dialog = CreateDialog(title);

        var buttons = new Button[choices.Length];
        for (int i = 0; i < choices.Length; i++)
        {
            int index = i;
            buttons[i] = new Button
            {
                Content = choices[i],
                IsDefault = i == 0,
                IsCancel = i == choices.Length - 1,
                MinWidth = 80,
                HorizontalContentAlignment = HorizontalAlignment.Center,
            };
            buttons[i].Click += (_, _) => { result = index; dialog.Close(); };
        }

        dialog.Content = new StackPanel
        {
            Margin = new Thickness(15),
            Spacing = 15,
            Children =
            {
                new TextBlock { Text = message, TextWrapping = Avalonia.Media.TextWrapping.Wrap, MaxWidth = 420 },
                ButtonRow(buttons),
            },
        };

        await dialog.ShowDialog(owner);
        return result;
    }

    private static Window CreateDialog(string title) => new()
    {
        Title = title,
        SizeToContent = SizeToContent.WidthAndHeight,
        CanResize = false,
        ShowInTaskbar = false,
        WindowStartupLocation = WindowStartupLocation.CenterOwner,
    };

    private static StackPanel ButtonRow(params Button[] buttons)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8 };
        foreach (var button in buttons)
        {
            row.Children.Add(button);
        }
        return row;
    }
}
