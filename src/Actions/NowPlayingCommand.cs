namespace Loupedeck.NowSpinningPlugin
{
    using System;

    // A key that shows the album art of Spotify as a disc. The disc turns while music plays.
    // A push is play or pause.
    public class NowPlayingCommand : PluginDynamicCommand
    {
        public NowPlayingCommand()
            : base(displayName: "Now playing", description: "Shows the album art of Spotify as a turning disc. A push is play or pause.", groupName: "Music")
        {
        }

        protected override Boolean OnLoad()
        {
            NowPlayingMonitor.Changed += this.OnChanged;
            return true;
        }

        protected override Boolean OnUnload()
        {
            NowPlayingMonitor.Changed -= this.OnChanged;
            return true;
        }

        private void OnChanged() => this.ActionImageChanged();

        protected override void RunCommand(String actionParameter) => NowPlayingMonitor.PlayPause();

        protected override String GetCommandDisplayName(String actionParameter, PluginImageSize imageSize) => String.Empty;

        protected override BitmapImage GetCommandImage(String actionParameter, PluginImageSize imageSize)
        {
            try
            {
                using (var b = new BitmapBuilder(imageSize))
                {
                    DiscRenderer.Draw(b, NowPlayingMonitor.ArtDataUri, NowPlayingMonitor.PreviousArtDataUri, NowPlayingMonitor.Angle, NowPlayingMonitor.Speed, NowPlayingMonitor.Transition, NowPlayingMonitor.Direction);
                    return b.ToImage();
                }
            }
            catch (Exception ex)
            {
                PluginLog.Error(ex, "Could not draw the now playing key");
                return null;
            }
        }
    }
}
