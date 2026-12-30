using System.Globalization;
using WindowsTimeTracking.Core;

namespace WindowsTimeTracking.App;

public sealed class MainForm : Form
{
    private readonly DateTimePicker _datePicker = new()
    {
        Format = DateTimePickerFormat.Short,
        Value = DateTime.Today,
        Dock = DockStyle.Fill
    };

    private readonly Button _queryButton = new()
    {
        Text = "Laufzeit ermitteln",
        AutoSize = true,
        Padding = new Padding(8, 0, 0, 0)
    };

    private readonly DataGridView _grid = new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        AllowUserToResizeRows = false,
        AutoGenerateColumns = false,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        MultiSelect = false,
        RowHeadersVisible = false
    };

    private readonly Label _statusLabel = new()
    {
        Dock = DockStyle.Fill,
        AutoSize = false,
        TextAlign = ContentAlignment.MiddleLeft
    };

    public MainForm()
    {
        Text = "Windows Laufzeit-Ermittlung";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(720, 460);
        MinimumSize = new Size(620, 380);

        BuildGrid();
        BuildLayout();
        Query();
    }

    private void BuildGrid()
    {
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Von",
            DataPropertyName = nameof(Row.Start),
            Width = 160,
            DefaultCellStyle = new DataGridViewCellStyle { Format = "dd.MM.yyyy HH:mm:ss" }
        });

        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Bis",
            DataPropertyName = nameof(Row.End),
            Width = 160,
            DefaultCellStyle = new DataGridViewCellStyle { Format = "dd.MM.yyyy HH:mm:ss" }
        });

        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Dauer",
            DataPropertyName = nameof(Row.Duration),
            Width = 120
        });

        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Hinweis",
            DataPropertyName = nameof(Row.Note),
            AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
        });
    }

    private void BuildLayout()
    {
        var topPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 46,
            ColumnCount = 3,
            Padding = new Padding(12, 10, 12, 6)
        };
        topPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        topPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        topPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        topPanel.Controls.Add(new Label
        {
            Text = "Datum:",
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 5, 8, 0)
        }, 0, 0);
        topPanel.Controls.Add(_datePicker, 1, 0);
        topPanel.Controls.Add(_queryButton, 2, 0);

        var statusPanel = new Panel { Dock = DockStyle.Bottom, Height = 40 };
        statusPanel.Controls.Add(_statusLabel);

        var gridHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 0, 12, 0) };
        gridHost.Controls.Add(_grid);

        Controls.Add(gridHost);
        Controls.Add(statusPanel);
        Controls.Add(topPanel);

        _queryButton.Click += (_, _) => Query();
        _datePicker.ValueChanged += (_, _) => Query();
    }

    private void Query()
    {
        var date = _datePicker.Value.Date;

        try
        {
            var reader = new EventLogSessionReader();

            // Fenster: 400 Tage vor dem Datum, aber nie vor dem ältesten Logeintrag.
            var oldest = reader.GetOldestEventTime();
            var from = date.AddDays(-400);
            if (oldest is not null && oldest.Value < from)
            {
                from = oldest.Value;
            }

            var to = date.AddDays(1);
            var events = reader.ReadEvents(from, to);
            var sessions = SessionBuilder.Build(events, DateTime.Now);
            var result = UptimeCalculator.ForDate(sessions, date);

            _grid.DataSource = result.Segments
                .Select(s => new Row(s.Start, s.End, s.Duration, s.Note))
                .ToList();

            if (result.Segments.Count == 0)
            {
                _statusLabel.Text = "Keine Daten für dieses Datum im Eventlog verfügbar.";
                return;
            }

            var total = FormatDuration(result.Total);
            _statusLabel.Text = $"Laufzeit {date:dd.MM.yyyy}: {total} in {result.Segments.Count} Abschnitt(en).";
        }
        catch (UnauthorizedAccessException)
        {
            _grid.DataSource = new List<Row>();
            _statusLabel.Text = "Kein Zugriff auf das Windows-Systemprotokoll. Anwendung bitte mit Administratorrechten starten.";
        }
        catch (Exception ex)
        {
            _grid.DataSource = new List<Row>();
            _statusLabel.Text = $"Fehler beim Lesen des Eventlogs: {ex.Message}";
        }
    }

    private static string FormatDuration(TimeSpan value) =>
        value.TotalDays >= 1
            ? $"{(int)value.TotalDays} d {value.Hours} h {value.Minutes} min"
            : $"{(int)value.TotalHours} h {value.Minutes} min {value.Seconds} s";

    private sealed class Row
    {
        public Row(DateTime start, DateTime end, TimeSpan duration, string? note)
        {
            Start = start;
            End = end;
            Duration = FormatDuration(duration);
            Note = note ?? string.Empty;
        }

        public DateTime Start { get; }
        public DateTime End { get; }
        public string Duration { get; }
        public string Note { get; }
    }
}
