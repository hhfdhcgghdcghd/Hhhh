using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
using MediaBrowser.Controller.Tasks;
using MediaBrowser.Model.Logging;
using MediaBrowser.Model.Tasks;
using CsvStrmLoader.Configuration;

namespace CsvStrmLoader
{
    public class SyncCsvTask : IScheduledTask
    {
        private static readonly HttpClient Http = new HttpClient();

        private const string DefaultCsvUrl = "https://tyxotptukbzacxebiomg.supabase.co/storage/v1/object/public/CSV%20Exports/movies.csv?t=1797662703311";
        private const string DefaultOutputFolder = "/storage/emulated/0/strm movies";

        private readonly ILogger _logger;

        public SyncCsvTask(ILogger logger)
        {
            _logger = logger;
        }

        public string Name => "Sync CSV to STRM & NFO";
        public string Key => "CsvStrmLoaderSyncTask";
        public string Description => "Downloads CSV and generates .strm and .nfo files using title, stream url, poster, and fanart.";
        public string Category => "Library";

        public IEnumerable<TaskTriggerInfo> GetDefaultTriggers()
        {
            return Array.Empty<TaskTriggerInfo>();
        }

        public async Task Execute(CancellationToken cancellationToken, IProgress<double> progress)
        {
            var config = Plugin.Instance?.Configuration;
            var csvUrl = string.IsNullOrWhiteSpace(config?.CsvUrl) ? DefaultCsvUrl : config.CsvUrl.Trim();
            var outputFolder = string.IsNullOrWhiteSpace(config?.OutputFolder) ? DefaultOutputFolder : config.OutputFolder.Trim();

            Directory.CreateDirectory(outputFolder);

            string csvText = await Http.GetStringAsync(csvUrl).ConfigureAwait(false);
            var rows = ParseCsv(csvText);
            if (rows.Count < 2)
            {
                _logger.Warn("CsvStrmLoader: CSV has no data rows.");
                return;
            }

            var headers = rows[0];
            int titleIdx = FindColumn(headers, "title", "name", "movie", "moviename", "show", "series");
            int urlIdx = FindColumn(headers, "url", "streamurl", "stream", "link", "video", "videourl", "source");
            int posterIdx = FindColumn(headers, "poster", "posterurl", "thumb", "thumbnail", "cover", "image");
            int fanartIdx = FindColumn(headers, "fanart", "fanarturl", "backdrop", "background", "art");

            if (titleIdx < 0 || urlIdx < 0)
            {
                _logger.Error("CsvStrmLoader: Could not find title or stream URL column in CSV header.");
                return;
            }

            int total = rows.Count - 1;
            for (int i = 1; i < rows.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var row = rows[i];
                string title = GetCell(row, titleIdx);
                string streamUrl = GetCell(row, urlIdx);
                string posterUrl = GetCell(row, posterIdx);
                string fanartUrl = GetCell(row, fanartIdx);

                if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(streamUrl))
                    continue;

                string safeName = SanitizeFileName(title);
                string strmPath = Path.Combine(outputFolder, safeName + ".strm");
                File.WriteAllText(strmPath, streamUrl, Encoding.UTF8);

                if (!string.IsNullOrWhiteSpace(posterUrl) || !string.IsNullOrWhiteSpace(fanartUrl))
                {
                    var movieEl = new XElement("movie", new XElement("title", title));
                    if (!string.IsNullOrWhiteSpace(posterUrl))
                        movieEl.Add(new XElement("thumb", new XAttribute("aspect", "poster"), posterUrl));
                    if (!string.IsNullOrWhiteSpace(fanartUrl))
                        movieEl.Add(new XElement("fanart", new XElement("thumb", fanartUrl)));

                    string nfoPath = Path.Combine(outputFolder, safeName + ".nfo");
                    File.WriteAllText(nfoPath, new XDocument(movieEl).ToString(), Encoding.UTF8);
                }

                progress?.Report((double)i / total * 100.0);
            }
        }

        private static int FindColumn(List<string> headers, params string[] aliases)
        {
            var normalizedHeaders = new List<string>(headers.Count);
            for (int i = 0; i < headers.Count; i++)
                normalizedHeaders.Add(NormalizeKey(headers[i]));

            foreach (var alias in aliases)
            {
                string target = NormalizeKey(alias);
                int idx = normalizedHeaders.IndexOf(target);
                if (idx >= 0) return idx;
            }
            return -1;
        }

        private static string NormalizeKey(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return string.Empty;
            var sb = new StringBuilder(value.Length);
            foreach (char ch in value.ToLowerInvariant())
            {
                if (char.IsLetterOrDigit(ch))
                    sb.Append(ch);
            }
            return sb.ToString();
        }

        private static string GetCell(List<string> row, int index)
        {
            if (index < 0 || index >= row.Count) return string.Empty;
            return (row[index] ?? string.Empty).Trim();
        }

        private static string SanitizeFileName(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars())
                name = name.Replace(c, '_');
            return name.Trim();
        }

        private static List<List<string>> ParseCsv(string text)
        {
            var rows = new List<List<string>>();
            var currentRow = new List<string>();
            var field = new StringBuilder();
            bool inQuotes = false;

            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (inQuotes)
                {
                    if (c == '"')
                    {
                        if (i + 1 < text.Length && text[i + 1] == '"')
                        {
                            field.Append('"');
                            i++;
                        }
                        else
                        {
                            inQuotes = false;
                        }
                    }
                    else
                    {
                        field.Append(c);
                    }
                }
                else
                {
                    if (c == '"')
                    {
                        inQuotes = true;
                    }
                    else if (c == ',')
                    {
                        currentRow.Add(field.ToString());
                        field.Clear();
                    }
                    else if (c == '\r')
                    {
                        continue;
                    }
                    else if (c == '\n')
                    {
                        currentRow.Add(field.ToString());
                        field.Clear();
                        rows.Add(currentRow);
                        currentRow = new List<string>();
                    }
                    else
                    {
                        field.Append(c);
                    }
                }
            }

            if (field.Length > 0 || currentRow.Count > 0)
            {
                currentRow.Add(field.ToString());
                rows.Add(currentRow);
            }

            return rows;
        }
    }
}
