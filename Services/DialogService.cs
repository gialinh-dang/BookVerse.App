using System.Windows;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace BookVerse.App.Services;

/// <summary>Samlar alla MessageBox-anrop på ett ställe så att ViewModels inte känner till UI-detaljer.</summary>
public static class DialogService
{
    public static bool Confirm(string message, string title = "Bekräfta") =>
        MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No)
        == MessageBoxResult.Yes;

    public static void ShowInfo(string message, string title = "BookVerse") =>
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);

    public static void ShowError(Exception ex) =>
        MessageBox.Show(ToFriendlyMessage(ex), "Något gick fel", MessageBoxButton.OK, MessageBoxImage.Warning);

    /// <summary>Översätter tekniska databasfel till begripliga meddelanden.</summary>
    public static string ToFriendlyMessage(Exception ex)
    {
        var sql = ex as SqlException ?? ex.InnerException as SqlException ?? ex.InnerException?.InnerException as SqlException;

        if (sql is not null)
        {
            return sql.Number switch
            {
                547 => "Ändringen bryter mot en regel i databasen (främmande nyckel eller CHECK-villkor).\n\n" + sql.Message,
                2627 or 2601 => "Det finns redan en post med samma unika värde.\n\n" + sql.Message,
                -1 or 2 or 53 or 4060 or 18456 =>
                    "Kunde inte ansluta till databasen. Kontrollera att SQL Server körs, att BookVerseDB är " +
                    "återställd och att connection string i appsettings.json stämmer.\n\n" + sql.Message,
                _ => sql.Message
            };
        }

        if (ex is DbUpdateConcurrencyException)
            return "Posten har ändrats eller tagits bort av någon annan. Uppdatera listan och försök igen.";

        return ex.Message;
    }
}
