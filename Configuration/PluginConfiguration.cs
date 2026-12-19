using MediaBrowser.Model.Plugins;

namespace CsvStrmLoader.Configuration
{
    public class PluginConfiguration : BasePluginConfiguration
    {
        public string CsvUrl { get; set; } = "";
        public string OutputFolder { get; set; } = "/storage/emulated/0/strm movies";
    }
}
