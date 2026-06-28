Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
using System.Text;
public class WinFind {
  [DllImport("user32.dll")] public static extern bool EnumWindows(EnumWindowsProc enumProc, IntPtr lParam);
  [DllImport("user32.dll")] public static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int count);
  [DllImport("user32.dll")] public static extern int GetWindowTextLength(IntPtr hWnd);
  [DllImport("user32.dll")] public static extern int GetClassName(IntPtr hWnd, StringBuilder text, int count);
  [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hWnd);
  [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
  public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
}
"@

$results = [System.Collections.ArrayList]::new()
[WinFind]::EnumWindows({
  param($h, $l)
  $sb = New-Object System.Text.StringBuilder 256
  [WinFind]::GetClassName($h, $sb, 256) | Out-Null
  $cls = $sb.ToString()
  $len = [WinFind]::GetWindowTextLength($h)
  $title = ""
  if ($len -gt 0) {
    $tsb = New-Object System.Text.StringBuilder ($len + 1)
    [WinFind]::GetWindowText($h, $tsb, $len + 1) | Out-Null
    $title = $tsb.ToString()
  }
  $procId = 0
  [WinFind]::GetWindowThreadProcessId($h, [ref]$procId) | Out-Null
  $vis = [WinFind]::IsWindowVisible($h)
  if ($cls -like '*WinSwitch*' -or $cls -like '*Switcher*' -or $cls -like '*Overlay*' -or $title -like '*WinSwitch*' -or $title -like '*Switcher*') {
    $results.Add("hwnd=$h cls=$cls title=$title pid=$procId visible=$vis") | Out-Null
  }
  return $true
}, [IntPtr]::Zero) | Out-Null

Write-Host "=== WinSwitch-related windows ==="
if ($results.Count -eq 0) { Write-Host "(none found)" }
$results | ForEach-Object { Write-Host $_ }

# Also list all visible top-level windows from dotnet processes
Write-Host ""
Write-Host "=== All visible windows from dotnet processes ==="
$dotnetPids = (Get-Process dotnet -ErrorAction SilentlyContinue).Id
$allResults = [System.Collections.ArrayList]::new()
[WinFind]::EnumWindows({
  param($h, $l)
  $procId = 0
  [WinFind]::GetWindowThreadProcessId($h, [ref]$procId) | Out-Null
  if ($dotnetPids -contains $procId) {
    $sb = New-Object System.Text.StringBuilder 256
    [WinFind]::GetClassName($h, $sb, 256) | Out-Null
    $cls = $sb.ToString()
    $len = [WinFind]::GetWindowTextLength($h)
    $title = ""
    if ($len -gt 0) {
      $tsb = New-Object System.Text.StringBuilder ($len + 1)
      [WinFind]::GetWindowText($h, $tsb, $len + 1) | Out-Null
      $title = $tsb.ToString()
    }
    $vis = [WinFind]::IsWindowVisible($h)
    $allResults.Add("hwnd=$h cls=$cls title='$title' pid=$procId visible=$vis") | Out-Null
  }
  return $true
}, [IntPtr]::Zero) | Out-Null
if ($allResults.Count -eq 0) { Write-Host "(none found)" }
$allResults | ForEach-Object { Write-Host $_ }
Write-Host "=== done ==="
