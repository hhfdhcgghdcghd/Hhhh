using System;
using System.IO;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Model.Drawing;
using MediaBrowser.Model.Serialization;
using PrimeFlixStrmLoader.Configuration;

namespace PrimeFlixStrmLoader
{
    public class Plugin : BasePlugin<PluginConfiguration>, IHasThumbImage
    {
        private readonly Guid _id = new Guid("9d3f5a12-6b4e-4c87-a2d1-5e7f9b3c1a84");

        public Plugin(IApplicationPaths applicationPaths, IXmlSerializer xmlSerializer)
            : base(applicationPaths, xmlSerializer)
        {
            Instance = this;
        }

        public override string Name => "Prime Flix STRM Loader";

        public override Guid Id => _id;

        public override string Description => "Downloads a published Google Sheets CSV and generates .strm files for Prime Flix.";

        public static Plugin Instance { get; private set; }

        public Stream GetThumbImage()
        {
            var type = GetType();
            return type.Assembly.GetManifestResourceStream(type.Namespace + ".thumb.png");
        }

        public ImageFormat ThumbImageFormat => ImageFormat.Png;
    }
}
