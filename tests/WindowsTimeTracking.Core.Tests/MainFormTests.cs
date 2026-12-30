using System.Windows.Forms;
using WindowsTimeTracking.App;

namespace WindowsTimeTracking.Core.Tests;

/// <summary>
/// Testet die WinForms-Oberfläche headless (ohne sichtbaren Desktop).
/// </summary>
public class MainFormTests
{
    [Fact]
    public void FormularLegtDatePickerMitHeuteUndLeereTabelleAn()
    {
        RunOnStaThread(() =>
        {
            using var form = new MainForm();

            var picker = FindControl<DateTimePicker>(form);
            Assert.NotNull(picker);
            Assert.Equal(DateTime.Today, picker!.Value.Date);

            Assert.Equal(4, form.Grid.Columns.Count);
            Assert.Equal("Von", form.Grid.Columns[0].HeaderText);
            Assert.Equal("Bis", form.Grid.Columns[1].HeaderText);
            Assert.Equal("Dauer", form.Grid.Columns[2].HeaderText);
            Assert.Equal("Hinweis", form.Grid.Columns[3].HeaderText);
        });
    }

    [Fact]
    public void AbfrageFuelltDieTabelleMitAbschnitten()
    {
        RunOnStaThread(() =>
        {
            using var form = new MainForm();

            var rows = form.QueryAndCountRows();

            Assert.True(rows > 0, $"Erwartet mindestens eine Zeile, Status: {form.StatusLabel.Text}");
            Assert.Contains("Laufzeit", form.StatusLabel.Text);
        });
    }

    private static T? FindControl<T>(Control parent) where T : Control
    {
        foreach (Control child in parent.Controls)
        {
            if (child is T match)
            {
                return match;
            }

            var nested = FindControl<T>(child);
            if (nested is not null)
            {
                return nested;
            }
        }

        return null;
    }

    private static void RunOnStaThread(Action action)
    {
        Exception? failure = null;

        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                failure = ex;
            }
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (failure is not null)
        {
            throw failure;
        }
    }
}
