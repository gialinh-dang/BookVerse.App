using System.Windows.Input;
using BookVerse.App.Commands;
using BookVerse.App.Models;
using BookVerse.App.Services;

namespace BookVerse.App.ViewModels;

/// <summary>Basklass för butikens sidor: öppna en bok och lägga ett bokkort i varukorgen.</summary>
public abstract class StorePageViewModel : PageViewModel
{
    protected StorePageViewModel(CustomerShellViewModel shell)
    {
        Shell = shell;
        OpenBookCommand = new RelayCommand(p => { if (p is BookCard b) Shell.OpenBook(b.Isbn); });
        AddToCartCommand = new RelayCommand(p => AddToCart(p as BookCard), p => p is BookCard { FinnsILager: true });
    }

    public CustomerShellViewModel Shell { get; }
    public ICommand OpenBookCommand { get; }
    public ICommand AddToCartCommand { get; }

    private void AddToCart(BookCard? b)
    {
        if (b is null) return;
        if (Shell.Cart.QuantityOf(b.Isbn) >= b.ILager)
        {
            DialogService.ShowInfo($"Det finns bara {b.ILager} st av \"{b.Titel}\" i lager.", "Inte fler i lager");
            return;
        }
        Shell.Cart.Add(b.Isbn, b.Titel, b.Forfattare, b.Pris, 1);
        ShowStatus($"\"{b.Titel}\" lades i varukorgen.");
    }
}
