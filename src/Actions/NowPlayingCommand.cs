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

        // The service asks for a picture only when the key is on the page that the keypad shows.
        // So when nobody asked for a picture for a short time, the key is not visible. The plugin then
        // reports a new picture only one time each second (to see when the key is visible again), and
        // the animation costs almost nothing.
        private Int64 _lastAskedTicks;
        private Int64 _lastToldTicks;

        private void OnChanged()
        {
            var now = DateTime.UtcNow.Ticks;
            var visible = now - System.Threading.Interlocked.Read(ref this._lastAskedTicks) < TimeSpan.TicksPerSecond * 3 / 2;
            if (!visible && now - this._lastToldTicks < TimeSpan.TicksPerSecond)
            {
                return;
            }

            this._lastToldTicks = now;
            this.ActionImageChanged();
        }

        protected override void RunCommand(String actionParameter) => NowPlayingMonitor.PlayPause();

        protected override String GetCommandDisplayName(String actionParameter, PluginImageSize imageSize) => String.Empty;

        // The pictures of one full turn of the current disc, as PNG data. At full speed the key sends
        // these again and draws nothing new. The list is emptied when the album art changes.
        private readonly Object _gate = new Object();
        private readonly System.Collections.Generic.Dictionary<Int32, Byte[]> _turn = new System.Collections.Generic.Dictionary<Int32, Byte[]>();
        private String _turnArt;

        protected override BitmapImage GetCommandImage(String actionParameter, PluginImageSize imageSize)
        {
            try
            {
                System.Threading.Interlocked.Exchange(ref this._lastAskedTicks, DateTime.UtcNow.Ticks);
                var art = NowPlayingMonitor.ArtDataUri;
                var angle = NowPlayingMonitor.Angle;
                var speed = NowPlayingMonitor.Speed;
                var transition = NowPlayingMonitor.Transition;

                // A disc at full speed with no change of track: use the kept picture for this angle.
                if (art != null && speed >= 1 && transition >= 1)
                {
                    var step = (Int32)Math.Round(angle / NowPlayingMonitor.StepDegrees) % (Int32)(360 / NowPlayingMonitor.StepDegrees);
                    lock (this._gate)
                    {
                        if (!ReferenceEquals(art, this._turnArt))
                        {
                            this._turn.Clear();
                            this._turnArt = art;
                        }

                        if (!this._turn.TryGetValue(step, out var png))
                        {
                            using (var b = new BitmapBuilder(imageSize))
                            {
                                DiscRenderer.Draw(b, art, null, step * NowPlayingMonitor.StepDegrees, 1, 1, 1);
                                png = b.ToArray();
                            }

                            this._turn[step] = png;
                        }

                        return BitmapImage.FromArray(png);
                    }
                }

                using (var b = new BitmapBuilder(imageSize))
                {
                    DiscRenderer.Draw(b, art, NowPlayingMonitor.PreviousArtDataUri, angle, speed, transition, NowPlayingMonitor.Direction);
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
