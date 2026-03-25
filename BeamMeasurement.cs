using System;

namespace DataRayDriver.Models
{
    /// <summary>
    /// Immutable snapshot of all key beam parameters captured from a single
    /// DataRay WinCamD-LCM camera frame.
    /// All spatial values are in micrometres (µm) unless stated otherwise.
    /// </summary>
    public sealed class BeamMeasurement
    {
        // ── Centroid / position ───────────────────────────────────────────

        /// <summary>X mathematical centroid position (µm). ButtonID 171.</summary>
        public double Xc { get; init; }

        /// <summary>Y mathematical centroid position (µm). ButtonID 172.</summary>
        public double Yc { get; init; }

        /// <summary>X geometric centroid position (µm). ButtonID 173.</summary>
        public double Xg { get; init; }

        /// <summary>Y geometric centroid position (µm). ButtonID 174.</summary>
        public double Yg { get; init; }

        /// <summary>X peak position (µm). ButtonID 175.</summary>
        public double Xp { get; init; }

        /// <summary>Y peak position (µm). ButtonID 176.</summary>
        public double Yp { get; init; }

        // ── Clip-level beam widths ────────────────────────────────────────

        /// <summary>U-axis beam width at clip level A (µm). ButtonID 78.</summary>
        public double U_Width_Clip1 { get; init; }

        /// <summary>U-axis beam width at clip level B (µm). ButtonID 79.</summary>
        public double U_Width_Clip2 { get; init; }

        /// <summary>V-axis beam width at clip level A (µm). ButtonID 82.</summary>
        public double V_Width_Clip1 { get; init; }

        /// <summary>V-axis beam width at clip level B (µm). ButtonID 83.</summary>
        public double V_Width_Clip2 { get; init; }

        // ── Gaussian-fit widths ───────────────────────────────────────────

        /// <summary>U-axis Gaussian-fit beam width (µm). ButtonID 224.</summary>
        public double U_GFitWidth { get; init; }

        /// <summary>V-axis Gaussian-fit beam width (µm). ButtonID 225.</summary>
        public double V_GFitWidth { get; init; }

        // ── Beam shape ────────────────────────────────────────────────────

        /// <summary>Beam ellipticity (0–1). ButtonID 177.</summary>
        public double Ellipticity { get; init; }

        /// <summary>Orientation of the ellipse major axis (degrees). ButtonID 179.</summary>
        public double Orientation { get; init; }

        /// <summary>Ellipse major diameter 2W_Major (µm). ButtonID 180.</summary>
        public double MajorWidth { get; init; }

        /// <summary>Ellipse minor diameter 2W_Minor (µm). ButtonID 181.</summary>
        public double MinorWidth { get; init; }

        /// <summary>Ellipse mean diameter 2W_Mean (µm). ButtonID 182.</summary>
        public double MeanWidth { get; init; }

        // ── ISO 11146 ─────────────────────────────────────────────────────

        /// <summary>ISO 11146 major width (µm). ButtonID 226.</summary>
        public double MajorWidth_ISO { get; init; }

        /// <summary>ISO 11146 minor width (µm). ButtonID 227.</summary>
        public double MinorWidth_ISO { get; init; }

        /// <summary>ISO 11146 orientation angle (degrees). ButtonID 228.</summary>
        public double Orientation_ISO { get; init; }

        // ── Power / peak ─────────────────────────────────────────────────

        /// <summary>Relative power in selected units. ButtonID 178.</summary>
        public double Power { get; init; }

        /// <summary>Peak value as % of maximum possible ADC level. ButtonID 183.</summary>
        public double PeakPercent { get; init; }

        // ── Image data (optional – populated when RequestImageData = true) ─

        /// <summary>
        /// Raw 2-D pixel data as a flat short[] array in row-major order.
        /// Length = HorizontalPixels × VerticalPixels (full res) or ÷4 / ÷8
        /// for fast/reduced resolution modes.
        /// Null when <see cref="DataRayDriverConfig.RequestImageData"/> is false.
        /// </summary>
        public short[]? ImageData { get; init; }

        /// <summary>Sensor horizontal pixel count for this frame.</summary>
        public short HorizontalPixels { get; init; }

        /// <summary>Sensor vertical pixel count for this frame.</summary>
        public short VerticalPixels { get; init; }

        /// <summary>
        /// 0 = fast (quarter) resolution, 1 = full resolution, other = 1/8 resolution.
        /// Matches the return value of CaptureIsFullResolution().
        /// </summary>
        public long ResolutionMode { get; init; }

        // ── Profile data (optional – populated when RequestProfileData = true) ─

        /// <summary>
        /// X-axis (horizontal) beam profile as a 1-D array of 32-bit integers (length 2048).
        /// Null when <see cref="DataRayDriverConfig.RequestProfileData"/> is false.
        /// </summary>
        public int[]? XProfileData { get; init; }

        /// <summary>
        /// Y-axis (vertical) beam profile as a 1-D array of 32-bit integers (length 2048).
        /// Null when <see cref="DataRayDriverConfig.RequestProfileData"/> is false.
        /// </summary>
        public int[]? YProfileData { get; init; }

        // ── Metadata ─────────────────────────────────────────────────────

        /// <summary>UTC timestamp of when this measurement was captured.</summary>
        public DateTime Timestamp { get; init; } = DateTime.UtcNow;

        /// <summary>
        /// Returns a short human-readable summary of the key beam parameters.
        /// </summary>
        public override string ToString() =>
            $"[{Timestamp:HH:mm:ss.fff}] " +
            $"Xc={Xc:F1}µm  Yc={Yc:F1}µm  " +
            $"2Wu={U_Width_Clip1:F1}µm  2Wv={V_Width_Clip1:F1}µm  " +
            $"Ellip={Ellipticity:F3}  Peak={PeakPercent:F1}%";
    }
}
