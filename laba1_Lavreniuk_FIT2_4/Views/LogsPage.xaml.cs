
using System.Collections.ObjectModel;

namespace laba1_Lavreniuk_FIT2_4.Views;

public partial class LogsPage : ContentPage
{
    private readonly ObservableCollection<LogEntry> _logs = new();

    private List<LogEntry> _allLogs = new();

    public LogsPage()
    {
        InitializeComponent();

        LogsCollection.ItemsSource = _logs;

        LevelPicker.SelectedIndex = 0;

        LoadLogs();
    }

    private void LoadLogs()
    {
        try
        {
            string logDirectory = Path.Combine(
                FileSystem.AppDataDirectory,
                "logs");

            if (!Directory.Exists(logDirectory))
            {
                _allLogs.Clear();
                ApplyFilter();
                return;
            }

            var logFiles = Directory.GetFiles(logDirectory, "app-*.log")
                .OrderByDescending(File.GetLastWriteTime)
                .Take(7);

            _allLogs = logFiles
                .SelectMany(file => ReadLogLines(file))
                .Where(line => !string.IsNullOrWhiteSpace(line))
                .Select(ParseLogLine)
                .Where(entry => entry != null)
                .Select(entry => entry!)
                .OrderByDescending(entry => entry.Timestamp)
                .Take(200)
                .ToList();

            ApplyFilter();
        }
        catch (Exception ex)
        {
            _allLogs = new List<LogEntry>
            {
                new LogEntry
                {
                    Level = "Error",
                    Timestamp = DateTime.Now,
                    Message = "Не вдалося прочитати логи: " + ex.Message
                }
            };

            ApplyFilter();
        }
    }
    private string[] ReadLogLines(string file)
    {
        using var stream = new FileStream(
            file,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete);

        using var reader = new StreamReader(stream);

        return reader.ReadToEnd()
            .Split(new[] { "\r\n", "\n" },
                StringSplitOptions.RemoveEmptyEntries);
    }
    private LogEntry? ParseLogLine(string line)
    {
        try
        {
            // Формат Serilog:
            // 2026-11-25 03:22:29.073 +02:00 [INF] Повідомлення

            int levelStart = line.IndexOf('[');
            int levelEnd = line.IndexOf(']');

            if (levelStart == -1 || levelEnd == -1)
                return null;

            string levelCode = line.Substring(
                levelStart + 1,
                levelEnd - levelStart - 1);

            string level = levelCode switch
            {
                "INF" => "Information",
                "WRN" => "Warning",
                "ERR" => "Error",
                "FTL" => "Fatal",
                "DBG" => "Debug",
                "VRB" => "Verbose",
                _ => levelCode
            };

            string timestampText = line.Substring(0, levelStart).Trim();

            DateTime.TryParse(
                timestampText,
                out DateTime timestamp);

            string message = line.Substring(levelEnd + 1).Trim();

            return new LogEntry
            {
                Level = level,
                Timestamp = timestamp,
                Message = message
            };
        }
        catch
        {
            return null;
        }
    }

    private void ApplyFilter()
    {
        string selectedLevel = LevelPicker.SelectedItem?.ToString()
            ?? "Усі рівні";

        var filteredLogs = selectedLevel == "Усі рівні"
            ? _allLogs
            : _allLogs.Where(log => log.Level == selectedLevel).ToList();

        _logs.Clear();

        foreach (var log in filteredLogs)
            _logs.Add(log);

        CountLabel.Text = $"Записів: {_logs.Count}";
    }

    private void OnFilterChanged(object sender, EventArgs e)
    {
        ApplyFilter();
    }

    private void OnRefreshClicked(object sender, EventArgs e)
    {
        LoadLogs();
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }

    public class LogEntry
    {
        public string Level { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
        public string Message { get; set; } = string.Empty;
    }
}
