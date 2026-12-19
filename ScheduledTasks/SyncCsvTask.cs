using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Security;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using MediaBrowser.Model.Logging;
using MediaBrowser.Model.Tasks;

namespace CsvStrmLoader.ScheduledTasks
{
    public class SyncCsvTask : IScheduledTask
    {
        private readonly ILogger _logger;
        private static readonly HttpClient _http = new HttpClient();

        public SyncCsvTask(ILogManager logManager)
        {
            _logger = logManager.GetLogger(Plugin.Instance?.Name ?? "CsvStrmLoader");
        }

        public string Name => "Sync CSV to STRM & NFO";
        public string Key => "CsvStrmLoaderSync";
        public string Description => "Downloads CSV URL and generates .strm and .nfo files.";
        public string Category => "Library";

        public IEnumerable<TaskTriggerInfo> GetDefaultTriggers()
        {
            return new[] { new TaskTriggerInfo { Type = TaskTriggerInfo.TriggerInterval, IntervalTicks = TimeSpan.FromMinutes(30).Ticks } };
        }

        public async Task Execute(CancellationToken cancellationToken, IProgress<double> progress)
        {
            var config = Plugin.Instance?.Configuration;
            if (config == null || string.IsNullOrWhiteSpace(config.CsvUrl) || string.IsNullOrWhiteSpace(config.OutputFolder))
            {
                _logger.Warn("CSV STRM Loader: CSV URL or Output Folder is empty.");
                return;
            }
            Directory.CreateDirectory(config.OutputFolder);
            string csvText;
            try { csvText = await _http.GetStringAsync(config.CsvUrl).ConfigureAwait(false); }
            catch (Exception ex) { _logger.ErrorException("CSV STRM Loader: Failed to fetch CSV URL.", ex); return; }

            var lines = csvText.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 1; i < lines.Length; i++)
            {
                if (cancellationToken.IsCancellationRequested) break;
                var cols = ParseCsvLine(lines[i]);
                if (cols.Count < 3) continue;
                string title = cols[0].Trim(), rating = cols.Count > 1 ? cols[1].Trim() : "", streamUrl = cols[2].Trim();
                string posterUrl = cols.Count > 3 ? cols[3].Trim() : "", fanartUrl = cols.Count > 4 ? cols[4].Trim() : "";
                if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(streamUrl)) continue;

                string safeName = SanitizeFileName(title);
                File.WriteAllText(Path.Combine(config.OutputFolder, safeName + ".strm"), streamUrl, Encoding.UTF8);

                var nfo = new StringBuilder();
                nfo.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
                nfo.AppendLine("<movie>");
                nfo.AppendLine($"  <title>{SecurityElement.Escape(title)}</title>");
                if (!string.IsNullOrWhiteSpace(rating)) nfo.AppendLine($"  <rating>{SecurityElement.Escape(rating)}</rating>");
                if (!string.IsNullOrWhiteSpace(posterUrl)) nfo.AppendLine($"  <thumb aspect=\"poster\">{SecurityElement.Escape(posterUrl)}</thumb>");
                if (!string.IsNullOrWhiteSpace(fanartUrl)) nfo.AppendLine($"  <fanart><thumb>{SecurityElement.Escape(fanartUrl)}</thumb></fanart>");
                nfo.AppendLine("</movie>");
                File.WriteAllText(Path.Combine(config.OutputFolder, safeName + ".nfo"), nfo.ToString(), Encoding.UTF8);
                progress.Report((double)i / (lines.Length - 1) * 100);
            }
            _logger.Info("CSV STRM Loader: Sync complete.");
        }

        private static string SanitizeFileName(string name)
        {
            foreach (var c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            return name;
        }

        private static List<string> ParseCsvLine(string line)
        {
            var result = new List<string>();
            var current = new StringBuilder();
            bool inQuotes = false;
            foreach (char c in line)
            {
                if (c == '"') inQuotes = !inQuotes;
                else if (c == ',' && !inQuotes) { result.Add(current.ToString()); current.Clear(); }
                else current.Append(c);
            }
            result.Add(current.ToString());
            return result;
        }
    }
}
