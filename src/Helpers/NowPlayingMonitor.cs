namespace Loupedeck.NowSpinningPlugin
{
    using System;
    using System.Diagnostics;
    using System.IO;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;

    // Reads from Spotify what plays now (state and album art), and keeps the angle of the turning disc.
    public static class NowPlayingMonitor
    {
        private const Int32 PollMs = 1000;
        private const Int32 FrameMs = 50;
        private const Double DegreesPerSecond = 120;

        // The step of the disc for each frame at full speed: 120 degrees each second / 20 frames each second.
        public const Double StepDegrees = 6;
        private const Double EaseSeconds = 0.35; // The disc gets to its new speed in about one second.
        private const Double TransitionSeconds = 0.7; // The time in which the old disc rolls out and the new disc rolls in.

        private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        private static CancellationTokenSource _cts;
        private static readonly System.Collections.Generic.List<String> History = new System.Collections.Generic.List<String>();
        private static String _artUrl;
        private static String _trackId;
        private static volatile Boolean _dirty;

        public static Boolean Playing { get; private set; }

        // The album art as a data URI for an SVG image. Null when there is no track.
        public static String ArtDataUri { get; private set; }

        // The album art of the track before this one. It is used while the discs change places.
        public static String PreviousArtDataUri { get; private set; }

        // 0 = the change of discs starts, 1 = the change is complete.
        public static Double Transition { get; private set; } = 1;

        // 1 = to the next track, -1 = back to the track before.
        public static Int32 Direction { get; private set; } = 1;

        public static Double Angle { get; private set; }

        // 0 = stopped, 1 = full speed.
        public static Double Speed { get; private set; }

        public static event Action Changed;

        public static void Start()
        {
            Stop();
            _cts = new CancellationTokenSource();
            var token = _cts.Token;
            Task.Run(() => PollLoop(token));
            Task.Run(() => FrameLoop(token));
        }

        public static void Stop()
        {
            _cts?.Cancel();
            _cts = null;
        }

        public static void PlayPause()
        {
            if (ArtDataUri == null && !Playing)
            {
                return; // Spotify is closed. Do not start it.
            }

            Playing = !Playing; // The key reacts immediately. The next poll confirms the real state.
            _dirty = true;
            Run("/usr/bin/osascript", "-e", "if application \"Spotify\" is running then tell application \"Spotify\" to playpause");
        }

        private static async Task PollLoop(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    var answer = Run("/usr/bin/osascript",
                        "-e", "if application \"Spotify\" is running then",
                        "-e", "tell application \"Spotify\"",
                        "-e", "try",
                        "-e", "return (player state as text) & \"|\" & (id of current track) & \"|\" & (artwork url of current track) & \"|\" & (artist of current track)",
                        "-e", "end try",
                        "-e", "end tell",
                        "-e", "end if",
                        "-e", "return \"\"")?.Trim() ?? "";

                    var parts = answer.Split('|');
                    var playing = parts.Length >= 4 && parts[0] == "playing";
                    var trackId = parts.Length >= 4 ? parts[1] : null;
                    var url = parts.Length >= 4 && parts[2].StartsWith("http") ? parts[2] : null;

                    // While the Spotify DJ talks, Spotify reports a voice clip: no real track and no album art.
                    var dj = parts.Length >= 4 && url == null && (parts[1].StartsWith("spotify:media:") || parts[3].StartsWith("DJ"));

                    if (playing != Playing)
                    {
                        Playing = playing;
                        _dirty = true;
                    }

                    if (trackId != _trackId)
                    {
                        _trackId = trackId;

                        // A track that is equal to the one before the last track means: the user went back.
                        var back = trackId != null && History.Count >= 2 && History[History.Count - 2] == trackId;
                        if (back)
                        {
                            History.RemoveAt(History.Count - 1);
                        }
                        else if (trackId != null && !dj)
                        {
                            History.Add(trackId);
                            if (History.Count > 100)
                            {
                                History.RemoveAt(0);
                            }
                        }

                        var art = ArtDataUri;
                        if (url != _artUrl)
                        {
                            _artUrl = url;
                            art = url == null ? null : await LoadArt(url).ConfigureAwait(false);
                        }

                        if (dj)
                        {
                            art = DiscRenderer.DjDisc;
                        }

                        PreviousArtDataUri = ArtDataUri;
                        ArtDataUri = art;
                        Direction = back ? -1 : 1;
                        Transition = 0;
                        _dirty = true;
                    }
                }
                catch (Exception ex)
                {
                    PluginLog.Error(ex, "Now playing poll failed");
                }

                await Task.Delay(PollMs).ConfigureAwait(false);
            }
        }

        private static async Task FrameLoop(CancellationToken token)
        {
            var clock = Stopwatch.StartNew();
            var last = clock.Elapsed.TotalSeconds;
            while (!token.IsCancellationRequested)
            {
                await Task.Delay(FrameMs).ConfigureAwait(false);
                var now = clock.Elapsed.TotalSeconds;
                var dt = Math.Min(0.5, now - last);
                last = now;

                var target = Playing && ArtDataUri != null ? 1.0 : 0.0;
                Speed += (target - Speed) * (1 - Math.Exp(-dt / EaseSeconds));
                if (Math.Abs(target - Speed) < 0.003)
                {
                    Speed = target;
                }

                var moving = Speed > 0;
                if (Speed >= 1)
                {
                    // At full speed the disc goes one fixed step each frame. The pictures of one turn are
                    // then always the same, so the key can keep them and use them again.
                    Angle = ((Math.Round(Angle / StepDegrees) * StepDegrees) + StepDegrees) % 360;
                }
                else if (moving)
                {
                    Angle = (Angle + (Speed * DegreesPerSecond * dt)) % 360;
                }

                if (Transition < 1)
                {
                    Transition = Math.Min(1, Transition + (dt / TransitionSeconds));
                    if (Transition >= 1)
                    {
                        PreviousArtDataUri = null;
                    }

                    _dirty = true;
                }

                if (moving || _dirty)
                {
                    _dirty = false;
                    Changed?.Invoke();
                }
            }
        }

        // Gets the album art and makes it small, so that each frame is fast to draw.
        private static async Task<String> LoadArt(String url)
        {
            try
            {
                var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "Caches", "NowSpinning");
                Directory.CreateDirectory(dir);
                var full = Path.Combine(dir, "art-full.jpg");
                var small = Path.Combine(dir, "art.jpg");
                File.WriteAllBytes(full, await Http.GetByteArrayAsync(url).ConfigureAwait(false));
                Run("/usr/bin/sips", "-Z", "160", "-s", "format", "jpeg", full, "--out", small);
                var file = File.Exists(small) ? small : full;
                return "data:image/jpeg;base64," + Convert.ToBase64String(File.ReadAllBytes(file));
            }
            catch (Exception ex)
            {
                PluginLog.Error(ex, "Could not load the album art");
                return null;
            }
        }

        private static String Run(String file, params String[] args)
        {
            try
            {
                var info = new ProcessStartInfo(file)
                {
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                };
                foreach (var arg in args)
                {
                    info.ArgumentList.Add(arg);
                }

                using var process = Process.Start(info);
                var output = process.StandardOutput.ReadToEnd();
                process.WaitForExit(5000);
                return output;
            }
            catch (Exception ex)
            {
                PluginLog.Error(ex, $"Could not run {file}");
                return null;
            }
        }
    }
}
