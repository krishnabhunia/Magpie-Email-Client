using System.Windows;
using System.Windows.Controls;
using Magpie.Core.Storage;

namespace Magpie.App.Views;

/// <summary>Design FC1: Custom… of the Date chip — two days, either may stay empty; the To day is included.</summary>
public sealed class ChipDateBox : Window
{
    private readonly DatePicker _from = new() { SelectedDateFormat = DatePickerFormat.Short, MinWidth = 150 };
    private readonly DatePicker _to = new() { SelectedDateFormat = DatePickerFormat.Short, MinWidth = 150 };

    private ChipDateBox(Window owner, DateTime? from, DateTime? to)
    {
        Owner = owner; Title = SearchChips.RangeHeading;
        SizeToContent = SizeToContent.WidthAndHeight; ResizeMode = ResizeMode.NoResize; WindowStartupLocation = WindowStartupLocation.CenterOwner; ShowInTaskbar = false;
        SetResourceReference(BackgroundProperty, "Brush.Window.Background");
        SetResourceReference(ForegroundProperty, "Brush.Text.Primary");
        NameScope.SetNameScope(this, new NameScope());
        RegisterName("ChipDateFrom", _from);
        RegisterName("ChipDateTo", _to);
        _from.SelectedDate = from; _to.SelectedDate = to;
        System.Windows.Automation.AutomationProperties.SetName(_from, SearchChips.RangeFrom);
        System.Windows.Automation.AutomationProperties.SetName(_to, SearchChips.RangeTo);

        var panel = new StackPanel { Margin = new Thickness(22) };
        panel.Children.Add(new TextBlock { Text = SearchChips.RangeHeading, FontWeight = FontWeights.SemiBold, FontSize = 15, Margin = new Thickness(0, 0, 0, 12) });
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        void Place(string label, DatePicker picker, int column)
        {
            var box = new StackPanel();
            box.Children.Add(new TextBlock { Text = label, Margin = new Thickness(0, 0, 0, 4) });
            box.Children.Add(picker);
            Grid.SetColumn(box, column);
            grid.Children.Add(box);
        }
        Place(SearchChips.RangeFrom, _from, 0);
        Place(SearchChips.RangeTo, _to, 2);
        panel.Children.Add(grid);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 18, 0, 0) };
        var cancel = new Button { Content = SearchChips.RangeCancel, IsCancel = true, Margin = new Thickness(0, 0, 8, 0) };
        cancel.SetResourceReference(StyleProperty, "Button.Secondary");
        var show = new Button { Content = SearchChips.RangeShow, IsDefault = true };
        show.SetResourceReference(StyleProperty, "Button.Primary");
        show.Click += (_, _) => DialogResult = true;
        buttons.Children.Add(cancel); buttons.Children.Add(show);
        panel.Children.Add(buttons);
        Content = panel;
        Loaded += (_, _) => _from.Focus();
    }

    /// <summary>Null = Cancel. Two empty days = any time. Days the wrong way round are swapped.</summary>
    public static (DateTime? From, DateTime? To)? Ask(Window owner, DateTime? from, DateTime? to)
    {
        var box = new ChipDateBox(owner, from, to);
        if (box.ShowDialog() != true) return null;
        return Ordered(box._from.SelectedDate?.Date, box._to.SelectedDate?.Date);
    }

    internal static (DateTime? From, DateTime? To) Ordered(DateTime? from, DateTime? to) => from is { } a && to is { } b && a > b ? (b, a) : (from, to);
}
