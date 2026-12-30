using System.Windows;
using System.Windows.Controls;

namespace BookVerse.App.Views;

/// <summary>Del 1 – kundbutikens skal. Code-behind används bara för att stänga den hopfällda menyn.</summary>
public partial class CustomerShellView : UserControl
{
    public CustomerShellView()
    {
        InitializeComponent();
    }

    /// <summary>Stäng menyn när en rad i den har klickats (kommandot har redan körts).</summary>
    private void MenuPopup_Click(object sender, RoutedEventArgs e) => MenuToggle.IsChecked = false;

    private void MenuPopup_Closed(object sender, EventArgs e) => MenuToggle.IsChecked = false;
}
