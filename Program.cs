using System;
using System.IO;
using System.Threading;
using DataRayDriver.Core;
using DataRayDriver.Enums;
using DataRayDriver.Models;
using Microsoft.Extensions.Logging;

namespace DataRayDriver.Example
{
    /// <summary>
    /// Demonstrates three usage patterns for the DataRay WinCamD-LCM driver:
    ///
    ///   1. Headless automation  – camera runs silently in the background.
    ///   2. GUI mode             – the full DataRay OCX window is shown.
    ///   3. Mixed mode           – starts headless, then pops the GUI on demand.
    /// </summary>
    internal static class Program
    {
        [STAThread]   // Required for WinForms bootstrap
        static void Main(string[] args)
        {
            // ── Build a console logger ────────────────────────────────────
            using var loggerFactory = LoggerFactory.Create(builder =>
                builder.AddConsole().SetMinimumLevel(LogLevel.Debug));

            var log = loggerFactory.CreateLogger("Example");

            Console.WriteLine("DataRay WinCamD-LCM Driver Example");
            Console.WriteLine("====================================");
            Console.WriteLine("Select mode:");
            Console.WriteLine("  1 – Headless automation (no GUI)");
            Console.WriteLine("  2 – Full GUI visible");
            Console.WriteLine("  3 – Start headless, toggle GUI with [G] key");
            Console.Write("Choice [1]: ");
            var choice = Console.ReadLine()?.Trim() ?? "1";

            switch (choice)
            {
                case "2": RunWithGui(loggerFactory);   break;
                case "3": RunMixedMode(loggerFactory); break;
                default:  RunHeadless(loggerFactory);  break;
            }
        }

        // ─────────────────────────────────────────────────────────────────
        //  Mode 1: Headless automation
        // ─────────────────────────────────────────────────────────────────

        static void RunHeadless(ILoggerFactory loggerFactory)
        {
            Console.WriteLine("\n[HEADLESS] Starting camera in background…");

            var config = new DataRayDriverConfig
            {
                ShowGUI          = false,
                ClipLevel1       = 0.135,   // 1/e² for Gaussian beam width
                ClipLevel2       = 0.50,    // 50% / FWHM
                AverageCount     = 5,       // average 5 frames
                UseISO11146      = true,
                RequestImageData = false,   // image data adds overhead
                Wavelength_nm    = 1064,    // example: Nd:YAG laser
            };

            var logger = loggerFactory.CreateLogger<DataRayWinCamDriver>();

            using var cam = new DataRayWinCamDriver(config, logger);

            // ── Subscribe to events ───────────────────────────────────────
            int frameCount = 0;

            cam.DataReady += (sender, e) =>
            {
                frameCount++;
                var m = e.Measurement;

                // Print every 10th frame to avoid flooding the console
                if (frameCount % 10 == 0)
                {
                    Console.WriteLine(
                        $"Frame {frameCount,5} | " +
                        $"Xc={m.Xc,8:F1} µm  Yc={m.Yc,8:F1} µm | " +
                        $"2Wu={m.U_Width_Clip1,7:F1} µm  2Wv={m.V_Width_Clip1,7:F1} µm | " +
                        $"Ellip={m.Ellipticity:F3}  Peak={m.PeakPercent:F1}%");
                }
            };

            cam.DriverError += (sender, e) =>
                Console.WriteLine($"[ERROR] {e}");

            cam.CameraStarted += (_, _) =>
                Console.WriteLine("[EVENT] Camera started.");

            cam.CameraStopped += (_, _) =>
                Console.WriteLine("[EVENT] Camera stopped.");

            // ── Start the camera ──────────────────────────────────────────
            try
            {
                cam.Start(timeoutMs: 10_000);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[FATAL] Could not start camera: {ex.Message}");
                Console.WriteLine("  → Is the DataRay software installed?");
                Console.WriteLine("  → Is the WinCamD-LCM connected via USB?");
                return;
            }

            // ── Runtime control examples ──────────────────────────────────
            Console.WriteLine("\nCamera running. Commands:");
            Console.WriteLine("  [E]  – change exposure to 5 ms");
            Console.WriteLine("  [C]  – change clip level to FWHM (0.50/0.50)");
            Console.WriteLine("  [S]  – save image to disk");
            Console.WriteLine("  [Q]  – quit");
            Console.WriteLine();

            bool running = true;
            while (running)
            {
                if (!Console.KeyAvailable) { Thread.Sleep(50); continue; }

                switch (char.ToUpper(Console.ReadKey(true).KeyChar))
                {
                    case 'E':
                        cam.SetExposure(5.0);
                        Console.WriteLine("[CMD] Exposure set to 5 ms.");
                        break;

                    case 'C':
                        cam.SetClipLevels(0.50, 0.50);
                        Console.WriteLine("[CMD] Clip levels set to FWHM.");
                        break;

                    case 'S':
                        string path = Path.Combine(
                            Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                            $"beam_{DateTime.Now:yyyyMMdd_HHmmss}.bmp");
                        cam.SaveImage(path);
                        Console.WriteLine($"[CMD] Image saved to: {path}");
                        break;

                    case 'Q':
                        running = false;
                        break;
                }
            }

            cam.Stop();
            Console.WriteLine($"Total frames captured: {frameCount}");
        }

        // ─────────────────────────────────────────────────────────────────
        //  Mode 2: Full GUI always visible
        // ─────────────────────────────────────────────────────────────────

        static void RunWithGui(ILoggerFactory loggerFactory)
        {
            Console.WriteLine("\n[GUI] Starting camera with DataRay GUI visible…");

            var config = new DataRayDriverConfig
            {
                ShowGUI      = true,
                GUITitle     = "DataRay WinCamD-LCM – My Application",
                ClipLevel1   = 0.135,
                UseISO11146  = true,
                AverageCount = 1,
            };

            var logger = loggerFactory.CreateLogger<DataRayWinCamDriver>();

            using var cam = new DataRayWinCamDriver(config, logger);

            cam.DataReady += (_, e) =>
            {
                var m = e.Measurement;
                // You can still process measurements in code even with the GUI shown
                Console.Title = $"Xc={m.Xc:F1}µm  Yc={m.Yc:F1}µm  " +
                                $"2Wu={m.U_Width_Clip1:F1}µm";
            };

            cam.DriverError += (_, e) => Console.WriteLine($"[ERROR] {e}");

            try { cam.Start(); }
            catch (Exception ex)
            {
                Console.WriteLine($"[FATAL] {ex.Message}");
                return;
            }

            Console.WriteLine("GUI running. Press [Q] to quit.");
            while (char.ToUpper(Console.ReadKey(true).KeyChar) != 'Q') { }

            cam.Stop();
        }

        // ─────────────────────────────────────────────────────────────────
        //  Mode 3: Headless start, toggle GUI on demand
        // ─────────────────────────────────────────────────────────────────

        static void RunMixedMode(ILoggerFactory loggerFactory)
        {
            Console.WriteLine("\n[MIXED] Starting camera headless…");

            var config = new DataRayDriverConfig
            {
                ShowGUI      = false,   // start hidden
                ClipLevel1   = 0.135,
                AverageCount = 3,
                UseISO11146  = true,
            };

            var logger = loggerFactory.CreateLogger<DataRayWinCamDriver>();
            bool guiVisible = false;

            using var cam = new DataRayWinCamDriver(config, logger);

            cam.DataReady   += (_, e) => { /* process silently */ };
            cam.DriverError += (_, e) => Console.WriteLine($"[ERROR] {e}");

            try { cam.Start(); }
            catch (Exception ex)
            {
                Console.WriteLine($"[FATAL] {ex.Message}");
                return;
            }

            Console.WriteLine("Camera running headlessly.");
            Console.WriteLine("  [G] – toggle GUI window");
            Console.WriteLine("  [R] – read latest measurement now");
            Console.WriteLine("  [Q] – quit");

            bool running = true;
            while (running)
            {
                if (!Console.KeyAvailable) { Thread.Sleep(50); continue; }

                switch (char.ToUpper(Console.ReadKey(true).KeyChar))
                {
                    case 'G':
                        guiVisible = !guiVisible;
                        cam.ShowWindow(guiVisible);
                        Console.WriteLine(guiVisible
                            ? "[CMD] GUI shown."
                            : "[CMD] GUI hidden.");
                        break;

                    case 'R':
                        var m = cam.LatestMeasurement;
                        if (m == null)
                            Console.WriteLine("[CMD] No measurement yet.");
                        else
                            Console.WriteLine($"[MEASUREMENT]\n{m}");
                        break;

                    case 'Q':
                        running = false;
                        break;
                }
            }

            cam.Stop();
        }
    }
}
