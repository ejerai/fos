using System.Windows;
using System.Windows.Controls;
using FOS.Core;

namespace FOS.App;

public partial class PageRangeDialog : Window
{
    private readonly int _pageCount;

    public string RangeText => RangeBox.Text.Trim();

    public PageRangeDialog(int pageCount)
    {
        InitializeComponent();
        _pageCount = pageCount;

        PromptText.Text = $"This PDF has {pageCount} pages. Which pages do you want?";
        OkButton.IsEnabled = false;

        Loaded += (_, _) =>
        {
            Activate();
            RangeBox.Focus();
        };
    }

    private void OnTextChanged(object sender, TextChangedEventArgs e)
    {
        var result = PdfPageRange.Parse(RangeBox.Text, _pageCount);

        ErrorText.Text = string.IsNullOrWhiteSpace(RangeBox.Text) ? "" : result.Error ?? "";
        OkButton.IsEnabled = result.Error == null;
    }

    private void OnOkClick(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }
}