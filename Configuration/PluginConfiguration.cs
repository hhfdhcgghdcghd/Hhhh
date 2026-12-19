using MediaBrowser.Model.Plugins;

namespace CsvStrmLoader.Configuration
{
    public class PluginConfiguration : BasePluginConfiguration
    {
        public string CsvUrl { get; set; } = "https://tyxotptukbzacxebiomg.supabase.co/storage/v1/object/public/CSV%20Exports/movies.csv?t=1797662703311";

        public string OutputFolder { get; set; } = "/storage/emulated/0/strm movies";
    }
}
