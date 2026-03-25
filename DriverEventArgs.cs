using System;

namespace DataRayDriver.Models
{
    /// <summary>
    /// Raised every time the DataRay OCX fires its <c>DataReady</c> event
    /// and the driver has finished collecting the current frame's measurements.
    /// </summary>
    public sealed class DataReadyEventArgs : EventArgs
    {
        /// <summary>All beam parameters for this frame.</summary>
        public BeamMeasurement Measurement { get; }

        public DataReadyEventArgs(BeamMeasurement measurement)
        {
            Measurement = measurement ?? throw new ArgumentNullException(nameof(measurement));
        }
    }

    /// <summary>
    /// Raised when the driver encounters a non-fatal error (e.g. a single
    /// bad frame). The camera keeps running. For fatal errors the driver
    /// stops itself and then raises this event followed by
    /// <see cref="Core.DataRayWinCamDriver.CameraStopped"/>.
    /// </summary>
    public sealed class DriverErrorEventArgs : EventArgs
    {
        /// <summary>Human-readable description of what went wrong.</summary>
        public string Message { get; }

        /// <summary>Underlying exception, if available.</summary>
        public Exception? Inner { get; }

        /// <summary>True when the error is fatal and the driver has stopped.</summary>
        public bool IsFatal { get; }

        public DriverErrorEventArgs(string message, Exception? inner = null, bool isFatal = false)
        {
            Message = message;
            Inner   = inner;
            IsFatal = isFatal;
        }

        public override string ToString() =>
            IsFatal
                ? $"[FATAL] {Message}" + (Inner != null ? $" — {Inner.Message}" : "")
                : $"[ERROR] {Message}" + (Inner != null ? $" — {Inner.Message}" : "");
    }
}
