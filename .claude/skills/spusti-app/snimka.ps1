<#
.SYNOPSIS
    Spustí aplikáciu v testovacom profile (data\Test.db so vzorovými dátami), prekliká sa na želané okno
    a uloží jeho snímku do PNG.

.DESCRIPTION
    Tlačidlá sa stláčajú správou BM_CLICK podľa ich textu — netreba myš, klávesnicu ani okno v popredí.
    Sníma sa práve aktívne okno aplikácie (najvrchnejší modálny dialóg) cez PrintWindow, takže nevadí,
    keď ho prekrýva iné okno.

.EXAMPLE
    .\snimka.ps1 -Vystup hlavne-menu.png
.EXAMPLE
    .\snimka.ps1 -Klik 'Materiály' -Vystup materialy.png
.EXAMPLE
    .\snimka.ps1 -Klik 'Výrobky' -Zoznam          # len vypíše tlačidlá okna Výrobky, nič neuloží
#>
param(
    # Texty tlačidiel, ktoré sa postupne stlačia (vždy v práve aktívnom okne). Stačí začiatok textu, bez diakritiky.
    [string[]]$Klik = @(),
    # Cieľový PNG súbor. Bez neho sa snímka neuloží.
    [string]$Vystup,
    # Vypíše titulok a tlačidlá aktívneho okna (na zistenie, čo sa dá stlačiť ďalej).
    [switch]$Zoznam,
    # Nezostavovať — použiť existujúci Debug build.
    [switch]$BezBuildu,
    # Začať s čistou Test.db (zmaže ju, aplikácia ju znova naplní vzorovými dátami).
    [switch]$CisteData,
    # Zväčšenie rozhrania v percentách (100, 110, 125, 150, 175, 200), s ktorým sa aplikácia spustí.
    # Po skončení sa vráti pôvodné nastavenie. Bez prepínača platí to, čo je uložené v data\zvacsenie.txt.
    [int]$Zvacsenie = 0,
    # Aplikáciu po skončení nezatvárať.
    [switch]$Nechaj
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$project = Join-Path $root 'src\Kalkulacie.App'
$exe = Join-Path $project 'bin\Debug\net10.0-windows\win-x64\Kalkulacie.App.exe'

Add-Type -AssemblyName System.Drawing
Add-Type -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

public static class Okna
{
    private delegate bool EnumProc(IntPtr hwnd, IntPtr lParam);
    [StructLayout(LayoutKind.Sequential)] private struct RECT { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll")] private static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumProc proc, IntPtr lParam);
    [DllImport("user32.dll")] private static extern bool EnumChildWindows(IntPtr parent, EnumProc proc, IntPtr lParam);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
    [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr hwnd, int index);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern bool IsWindowEnabled(IntPtr hwnd);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr hwnd, StringBuilder text, int max);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr hwnd, StringBuilder text, int max);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hwnd, out RECT rect);
    [DllImport("user32.dll")] private static extern bool PostMessage(IntPtr hwnd, uint msg, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] private static extern bool PrintWindow(IntPtr hwnd, IntPtr hdc, uint flags);
    [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(IntPtr hwnd, int attr, out RECT rect, int size);

    public static void Init() { SetProcessDPIAware(); }

    public static string Text(IntPtr hwnd)
    {
        var sb = new StringBuilder(512);
        GetWindowText(hwnd, sb, sb.Capacity);
        return sb.ToString();
    }

    private static string Class(IntPtr hwnd)
    {
        var sb = new StringBuilder(256);
        GetClassName(hwnd, sb, sb.Capacity);
        return sb.ToString();
    }

    /// Aktívne okno procesu: viditeľné a povolené okno najvyššej úrovne (modálny dialóg zakáže svojho vlastníka).
    public static IntPtr Active(int pid)
    {
        IntPtr found = IntPtr.Zero;
        EnumWindows((hwnd, _) =>
        {
            uint owner;
            GetWindowThreadProcessId(hwnd, out owner);
            if (owner != pid || !IsWindowVisible(hwnd) || !IsWindowEnabled(hwnd)) return true;
            // Úvodná obrazovka a pomocné okná nemajú titulkový pruh
            if ((GetWindowLong(hwnd, -16 /* GWL_STYLE */) & 0x00C00000 /* WS_CAPTION */) != 0x00C00000) return true;
            found = hwnd;                               // EnumWindows ide od najvrchnejšieho
            return false;
        }, IntPtr.Zero);
        return found;
    }

    /// Viditeľné tlačidlá okna: text → handle.
    public static List<KeyValuePair<string, IntPtr>> Buttons(IntPtr window)
    {
        var list = new List<KeyValuePair<string, IntPtr>>();
        EnumChildWindows(window, (hwnd, _) =>
        {
            if (IsWindowVisible(hwnd) && Class(hwnd).IndexOf("BUTTON", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                var text = Text(hwnd).Replace("&", "");
                if (text.Length > 0) list.Add(new KeyValuePair<string, IntPtr>(text, hwnd));
            }
            return true;
        }, IntPtr.Zero);
        return list;
    }

    public static bool Enabled(IntPtr hwnd) { return IsWindowEnabled(hwnd); }

    public static void Click(IntPtr button) { PostMessage(button, 0x00F5 /* BM_CLICK */, IntPtr.Zero, IntPtr.Zero); }

    public static void Close(IntPtr window) { PostMessage(window, 0x0010 /* WM_CLOSE */, IntPtr.Zero, IntPtr.Zero); }

    /// Obdĺžnik okna a jeho viditeľného rámu (Windows okolo rámu pridáva neviditeľný okraj): 2× left, top, right, bottom.
    public static int[] Bounds(IntPtr window)
    {
        RECT full, frame;
        GetWindowRect(window, out full);
        if (DwmGetWindowAttribute(window, 9 /* DWMWA_EXTENDED_FRAME_BOUNDS */, out frame, Marshal.SizeOf(typeof(RECT))) != 0)
            frame = full;
        return new[] { full.Left, full.Top, full.Right, full.Bottom, frame.Left, frame.Top, frame.Right, frame.Bottom };
    }

    public static void Print(IntPtr window, IntPtr hdc) { PrintWindow(window, hdc, 2 /* PW_RENDERFULLCONTENT */); }
}
'@
[Okna]::Init()

function Normalize([string]$text) {
    $decomposed = $text.Normalize([Text.NormalizationForm]::FormD)
    (-join ($decomposed.ToCharArray() | Where-Object {
        [Globalization.CharUnicodeInfo]::GetUnicodeCategory($_) -ne [Globalization.UnicodeCategory]::NonSpacingMark
    })).ToLowerInvariant().Trim()
}

function Wait-ActiveWindow([int]$processId, [IntPtr]$differentFrom = [IntPtr]::Zero, [int]$seconds = 30) {
    $deadline = (Get-Date).AddSeconds($seconds)
    while ((Get-Date) -lt $deadline) {
        $window = [Okna]::Active($processId)
        if ($window -ne [IntPtr]::Zero -and $window -ne $differentFrom) { return $window }
        Start-Sleep -Milliseconds 150
    }
    return [IntPtr]::Zero
}

# Snímka okna do PNG, orezaná na viditeľný rám.
function Save-Window([IntPtr]$window, [string]$path) {
    $b = [Okna]::Bounds($window)
    $bitmap = [Drawing.Bitmap]::new($b[2] - $b[0], $b[3] - $b[1])
    try {
        $graphics = [Drawing.Graphics]::FromImage($bitmap)
        $hdc = $graphics.GetHdc()
        try { [Okna]::Print($window, $hdc) } finally { $graphics.ReleaseHdc($hdc); $graphics.Dispose() }
        $crop = [Drawing.Rectangle]::new($b[4] - $b[0], $b[5] - $b[1], $b[6] - $b[4], $b[7] - $b[5])
        $cropped = $bitmap.Clone($crop, $bitmap.PixelFormat)
        try { $cropped.Save($path, [Drawing.Imaging.ImageFormat]::Png) } finally { $cropped.Dispose() }
    }
    finally { $bitmap.Dispose() }
}

if (-not $BezBuildu) {
    dotnet build $project -c Debug --nologo -v quiet | Out-Host
    if ($LASTEXITCODE -ne 0) { Write-Error 'Build zlyhal.'; exit 1 }
}
if (-not (Test-Path $exe)) { Write-Error "Nenašiel som $exe — spustite bez -BezBuildu."; exit 1 }

if ($CisteData) {
    $testDb = Join-Path (Split-Path $exe) 'data\Test.db'
    foreach ($suffix in '', '-wal', '-shm') { Remove-Item "$testDb$suffix" -ErrorAction SilentlyContinue }
}

# Zväčšenie si aplikácia číta z data\zvacsenie.txt (UiZoom) — na čas snímky ho prepísať a potom vrátiť
$zoomFile = Join-Path (Split-Path $exe) 'data\zvacsenie.txt'
$savedZoom = if (Test-Path $zoomFile) { Get-Content $zoomFile -Raw } else { $null }
if ($Zvacsenie -gt 0) {
    New-Item -ItemType Directory -Force (Split-Path $zoomFile) | Out-Null
    Set-Content $zoomFile "$Zvacsenie" -NoNewline
}

$process = Start-Process $exe -ArgumentList '--test-data' -PassThru
$failed = $false
try {
    $window = Wait-ActiveWindow $process.Id
    if ($window -eq [IntPtr]::Zero) { throw 'Hlavné okno sa do 30 s neobjavilo.' }
    Start-Sleep -Milliseconds 400

    foreach ($label in $Klik) {
        $wanted = Normalize $label
        $buttons = [Okna]::Buttons($window)
        $button = $buttons | Where-Object { (Normalize $_.Key) -eq $wanted } | Select-Object -First 1
        if (-not $button) { $button = $buttons | Where-Object { (Normalize $_.Key).StartsWith($wanted) } | Select-Object -First 1 }
        if (-not $button) {
            throw "V okne '$([Okna]::Text($window))' nie je tlačidlo '$label'. Dostupné: $(($buttons | ForEach-Object Key) -join ' | ')"
        }
        if (-not [Okna]::Enabled($button.Value)) { throw "Tlačidlo '$($button.Key)' je neaktívne." }

        [Okna]::Click($button.Value)
        # Tlačidlo buď otvorí nové okno, alebo len zmení obsah aktuálneho — počkať chvíľu na oboje
        $next = Wait-ActiveWindow $process.Id $window 2
        if ($next -ne [IntPtr]::Zero) { $window = $next }
        Start-Sleep -Milliseconds 500
    }

    Write-Host "Okno: $([Okna]::Text($window))"
    if ($Zoznam) {
        Write-Host 'Tlačidlá:'
        [Okna]::Buttons($window) | ForEach-Object {
            Write-Host ("  {0}{1}" -f $_.Key, $(if ([Okna]::Enabled($_.Value)) { '' } else { '  (neaktívne)' }))
        }
    }
    if ($Vystup) {
        $target = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Vystup)
        Save-Window $window $target
        Write-Host "Snímka: $target"
    }
}
catch {
    $failed = $true
    Write-Host "CHYBA: $($_.Exception.Message)" -ForegroundColor Red
}
finally {
    if (-not $Nechaj -and -not $process.HasExited) {
        # Zatvárať od najvrchnejšieho okna, nech aplikácia skončí riadne (uloží, čo má)
        for ($i = 0; $i -lt 10 -and -not $process.HasExited; $i++) {
            $top = [Okna]::Active($process.Id)
            if ($top -eq [IntPtr]::Zero) { break }
            [Okna]::Close($top)
            $process.WaitForExit(700) | Out-Null
        }
        if (-not $process.HasExited) { $process.Kill() }
    }
    if ($Zvacsenie -gt 0) {
        if ($null -eq $savedZoom) { Remove-Item $zoomFile -ErrorAction SilentlyContinue }
        else { Set-Content $zoomFile $savedZoom -NoNewline }
    }
}
if ($failed) { exit 1 }
