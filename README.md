# DataRay WinCamD-LCM Driver

A clean C# driver library for the **DataRay WinCamD-LCM** beam profile camera
using the DataRay OCX ActiveX component.

---

## Requirements

| Requirement | Detail |
|---|---|
| Visual Studio | 2022 or later |
| .NET | .NET Framework 4.8 (required by the OCX COM interop) |
| Platform | **x64 only** (match your installed 64-bit DataRay OCX) |
| DataRay Software | Must be installed — the OCX is registered automatically by the installer |
| Camera | DataRay WinCamD-LCM connected via USB |

---

## Project structure

```
DataRayDriver.sln
│
├── DataRayDriver/                   ← Driver library (reference this in your app)
│   ├── DataRayDriver.csproj
│   ├── Core/
│   │   └── DataRayWinCamDriver.cs   ← Main public API
│   ├── Forms/
│   │   ├── DataRayHostForm.cs       ← STA WinForms OCX host
│   │   └── DataRayHostForm.Designer.cs
│   ├── Models/
│   │   ├── BeamMeasurement.cs       ← Immutable per-frame data
│   │   ├── DataRayDriverConfig.cs   ← Configuration
│   │   └── DriverEventArgs.cs       ← Event argument types
│   ├── Enums/
│   │   ├── WinCamDButtonID.cs       ← OCX button/parameter IDs
│   │   └── WinCamDProfileID.cs      ← OCX profile IDs
│   └── Properties/
│       └── AssemblyInfo.cs
│
└── DataRayDriver.Example/           ← Console app showing all three usage modes
    ├── DataRayDriver.Example.csproj
    └── Program.cs
```

---

## First-time setup (COM Reference)

The `.csproj` includes a `<COMReference>` placeholder for the DataRay OCX.
After installing the DataRay software, do the following **once**:

1. Open `DataRayDriver.sln` in Visual Studio.
2. Right-click **DataRayDriver** project → **Add** → **COM Reference…**
3. Find **"DataRayOCX Control Library"** in the list and tick it.
4. Click **OK**. Visual Studio generates `Interop.DATARAYOCXLib.dll` and
   `AxInterop.DATARAYOCXLib.dll` automatically.
5. Remove the `<COMReference>` placeholder in the `.csproj` if VS added a
   duplicate entry.

> **Tip:** If the OCX doesn't appear in the COM list, run this from an
> elevated command prompt, then restart Visual Studio:
> ```
> regsvr32 "C:\Program Files\DataRay\DataRayOcx.ocx"
> ```

---

## Quick start

```csharp
using DataRayDriver.Core;
using DataRayDriver.Models;

// 1. Configure
var config = new DataRayDriverConfig
{
    ShowGUI      = false,           // true = show the DataRay OCX window
    ClipLevel1   = 0.135,           // 1/e² beam width
    ClipLevel2   = 0.50,            // FWHM
    AverageCount = 5,
    UseISO11146  = true,
    Wavelength_nm = 1064,
};

// 2. Create driver
using var cam = new DataRayWinCamDriver(config);

// 3. Subscribe to events
cam.DataReady += (sender, e) =>
{
    BeamMeasurement m = e.Measurement;
    Console.WriteLine($"Xc={m.Xc:F1} µm  2Wu={m.U_Width_Clip1:F1} µm");
};

cam.DriverError += (sender, e) => Console.Error.WriteLine(e);

// 4. Start
cam.Start(timeoutMs: 10_000);   // blocks until OCX is ready

// 5. Read a single value directly
double xc = cam.GetOcxResult(WinCamDButtonID.Xc);

// 6. Change settings at runtime
cam.SetExposure(2.5);           // 2.5 ms
cam.SetClipLevels(0.135, 0.50);
cam.SetAverageCount(10);

// 7. Show / hide GUI on demand
cam.ShowWindow(true);

// 8. Save current image
cam.SaveImage(@"C:\beam.bmp");

// 9. Stop
cam.Stop();
```

---

## Threading model

The DataRay OCX **must** live on an STA thread with a Windows message loop.
The driver handles this transparently:

- A dedicated `Thread` (named `"DataRay-STA"`) is created with `ApartmentState.STA`
  and runs `Application.Run(hostForm)` internally.
- All public methods that touch the OCX (`SetExposure`, `SetClipLevels`, etc.)
  marshal onto that STA thread automatically.
- `DataReady` events are raised on a **thread-pool thread** so your handlers
  never block the STA thread.

---

## Key API reference

### `DataRayDriverConfig`

| Property | Default | Description |
|---|---|---|
| `ShowGUI` | `false` | Show the DataRay OCX window |
| `ClipLevel1` | `0.135` | Clip A (1/e² Gaussian width) |
| `ClipLevel2` | `0.50` | Clip B (FWHM) |
| `ClipMode1/2` | `0` | 0 = clip method, 1 = 4-sigma |
| `AverageCount` | `1` | Frames to average |
| `UseISO11146` | `true` | Include ISO 11146 measurements |
| `Exposure_ms` | `0` | Camera exposure (0 = unchanged) |
| `Gain` | `0` | Camera gain 1.0–5.7 (0 = unchanged) |
| `Wavelength_nm` | `0` | Laser wavelength (0 = unchanged) |
| `RequestImageData` | `false` | Populate `BeamMeasurement.ImageData` |
| `RequestProfileData` | `false` | Populate `XProfileData`/`YProfileData` |

### `BeamMeasurement` (all spatial values in µm)

| Property | OCX Button ID | Description |
|---|---|---|
| `Xc`, `Yc` | 171, 172 | Mathematical centroid |
| `Xg`, `Yg` | 173, 174 | Geometric centroid |
| `Xp`, `Yp` | 175, 176 | Peak position |
| `U_Width_Clip1/2` | 78, 79 | U-axis clip widths |
| `V_Width_Clip1/2` | 82, 83 | V-axis clip widths |
| `U_GFitWidth` | 224 | U Gaussian-fit width |
| `V_GFitWidth` | 225 | V Gaussian-fit width |
| `MajorWidth/MinorWidth` | 180, 181 | Ellipse axes |
| `Ellipticity` | 177 | 0–1 |
| `Orientation` | 179 | Degrees |
| `MajorWidth_ISO` | 226 | ISO 11146 major width |
| `Power` | 178 | Relative power |
| `PeakPercent` | 183 | % of max ADC |
| `ImageData` | — | Raw pixel array (optional) |
| `XProfileData/YProfileData` | — | 1-D profile arrays (optional) |
