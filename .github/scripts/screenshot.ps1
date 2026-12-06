# Starts FileParser, captures its window, prints the PNG as base64 between markers (for reviewing the layout in CI)
Add-Type -AssemblyName System.Drawing
Add-Type @'
using System; using System.Runtime.InteropServices;
public static class W {
  [StructLayout(LayoutKind.Sequential)] public struct R { public int L, T, Ri, B; }
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out R r);
  [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr dc, uint f);
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
}
'@
$p = Start-Process -FilePath $args[0] -PassThru
for ($i = 0; $i -lt 30 -and $p.MainWindowHandle -eq 0; $i++) { Start-Sleep -Milliseconds 500; $p.Refresh() }
Start-Sleep -Seconds 2
$h = $p.MainWindowHandle
$r = New-Object W+R; [W]::GetWindowRect($h, [ref]$r) | Out-Null
$bmp = New-Object System.Drawing.Bitmap ($r.Ri - $r.L), ($r.B - $r.T)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$dc = $g.GetHdc(); [W]::PrintWindow($h, $dc, 2) | Out-Null; $g.ReleaseHdc($dc)
$file = Join-Path $env:RUNNER_TEMP 'window.png'
$bmp.Save($file, [System.Drawing.Imaging.ImageFormat]::Png)
$p.Kill()
Write-Host "Window: $($bmp.Width) x $($bmp.Height)"
Write-Host '--- PNG BASE64 START ---'
Write-Host ([Convert]::ToBase64String([IO.File]::ReadAllBytes($file)))
Write-Host '--- PNG BASE64 END ---'
