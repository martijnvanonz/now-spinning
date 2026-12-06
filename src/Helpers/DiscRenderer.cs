namespace Loupedeck.NowSpinningPlugin
{
    using System;
    using System.Globalization;
    using System.Text;

    // Draws the key picture. The picture is made as SVG, so that it has smooth edges.
    public static class DiscRenderer
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        // Use this value as the art to draw the disc for the DJ voice.
        public const String DjDisc = "dj";

        private const Double Radius = 55;
        private const Double KeySize = 116;

        private const String SvgStart = "<svg xmlns='http://www.w3.org/2000/svg' xmlns:xlink='http://www.w3.org/1999/xlink' width='{0}' height='{1}' viewBox='0 0 116 116'>";

        // Draws the album art as a round disc that fills the key.
        // "angle" is in degrees. "speed" is 0 (stopped) to 1 (full speed); a stopped disc is a little darker.
        // "transition" is 0 to 1. With direction 1 (next track), the old disc rolls out to the left and
        // the new disc rolls in from the right. With direction -1 (back), they roll the other way.
        public static void Draw(BitmapBuilder b, String art, String previousArt, Double angle, Double speed, Double transition, Int32 direction)
        {
            var svg = new StringBuilder();
            svg.Append(String.Format(Inv, SvgStart, b.Width, b.Height));
            svg.Append("<defs><clipPath id='disc'><circle cx='58' cy='58' r='55'/></clipPath></defs>");
            svg.Append("<rect width='116' height='116' fill='#08080a'/>");

            if (transition >= 1)
            {
                AppendDisc(svg, art, 0, angle, speed);
            }
            else
            {
                // Slow start and slow end.
                var e = transition * transition * (3 - (2 * transition));
                // A disc that rolls a distance d turns d / radius (in radians).
                var rollDegrees = KeySize / Radius * 180 / Math.PI;
                var d = direction >= 0 ? -1 : 1;
                AppendDisc(svg, previousArt, d * KeySize * e, angle + (d * rollDegrees * e), speed);
                AppendDisc(svg, art, -d * KeySize * (1 - e), angle - (d * rollDegrees * (1 - e)), speed);
            }

            // This last element is necessary: the service draws some pictures wrong when an image is near the end.
            svg.Append("<rect width='116' height='116' fill='none' stroke='#08080a' stroke-width='1'/>");
            svg.Append("</svg>");

            b.Clear(new BitmapColor(8, 8, 10));
            b.DrawImage(BitmapImage.FromSvg(svg.ToString()), 0, 0, b.Width, b.Height, BitmapRotation.None);
        }

        private static void AppendDisc(StringBuilder svg, String art, Double shiftX, Double angle, Double speed)
        {
            svg.Append(String.Format(Inv, "<g transform='translate({0:0.##} 0)'>", shiftX));
            if (art == DjDisc)
            {
                // The DJ voice: a blue disc with a green ring that pulses one time each second,
                // and a small green ring that moves around inside it.
                var pulse = (Math.Sin(angle * Math.PI / 180 * 3) + 1) / 2;
                var ring = 27 + (5 * pulse);
                svg.Append("<circle cx='58' cy='58' r='55' fill='#2456c4'/>");
                svg.Append("<circle cx='58' cy='40' r='40' fill='#4f83f0' fill-opacity='0.35'/>");
                svg.Append(String.Format(Inv, "<circle cx='58' cy='58' r='{0:0.##}' fill='none' stroke='#63e38f' stroke-opacity='{1:0.##}' stroke-width='10'/>", ring + 13, 0.12 + (0.2 * pulse)));
                svg.Append(String.Format(Inv, "<circle cx='58' cy='58' r='{0:0.##}' fill='none' stroke='#63e38f' stroke-width='6.5'/>", ring));
                svg.Append(String.Format(Inv, "<circle cx='58' cy='{0:0.##}' r='11' fill='none' stroke='#63e38f' stroke-width='6.5' transform='rotate({1:0.##} 58 58)'/>", 58 - ring + 11, angle));
                svg.Append(String.Format(Inv, "<circle cx='58' cy='58' r='55' fill='#08080a' fill-opacity='{0:0.###}'/>", 0.45 * (1 - speed)));
                svg.Append("<circle cx='58' cy='58' r='54.5' fill='none' stroke='#2a2c35' stroke-width='1'/>");
                svg.Append("</g>");
                return;
            }

            if (art != null)
            {
                svg.Append("<g clip-path='url(#disc)'>");
                svg.Append(String.Format(Inv, "<image x='2' y='2' width='112' height='112' preserveAspectRatio='xMidYMid slice' transform='rotate({1:0.##} 58 58)' xlink:href='{0}' href='{0}'/>", art, angle));
                svg.Append("</g>");
                svg.Append(String.Format(Inv, "<circle cx='58' cy='58' r='55' fill='#08080a' fill-opacity='{0:0.###}'/>", 0.45 * (1 - speed)));
            }
            else
            {
                svg.Append("<circle cx='58' cy='58' r='55' fill='#17181e'/>");
                svg.Append("<circle cx='58' cy='58' r='40' fill='none' stroke='#23252d' stroke-width='1.5'/><circle cx='58' cy='58' r='28' fill='none' stroke='#23252d' stroke-width='1.5'/>");
            }

            // The hole in the middle, and a thin line on the edge.
            svg.Append("<circle cx='58' cy='58' r='11' fill='#08080a' fill-opacity='0.55'/>");
            svg.Append("<circle cx='58' cy='58' r='5.5' fill='#08080a'/>");
            svg.Append("<circle cx='58' cy='58' r='54.5' fill='none' stroke='#2a2c35' stroke-width='1'/>");
            svg.Append("</g>");
        }
    }
}
