Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
public static class K2 {
  [DllImport("user32.dll")] public static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, IntPtr dwExtraInfo);
  [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  [DllImport("user32.dll")] public static extern int GetWindowText(IntPtr h, System.Text.StringBuilder s, int n);
}
"@

# Open two Explorer windows to ensure a multi-window app exists
Start-Process explorer.exe
Start-Sleep -Milliseconds 500
Start-Process explorer.exe
Start-Sleep -Milliseconds 1000

# Check foreground window
$fg = [K2]::GetForegroundWindow()
$pid = 0
[K2]::GetWindowThreadProcessId($fg, [ref]$pid) | Out-Null
$sb = New-Object System.Text.StringBuilder 256
[K2]::GetWindowText($fg, $sb, 256) | Out-Null
Write-Host "Foreground before: hwnd=$fg pid=$pid title='$($sb.ToString())'"

$VK_MENU = 0x12
$VK_BACKTICK = 0xC0  # VK_OEM_3 = `
$KEYUP = 0x0002

# Press Alt+` to cycle same-app windows
[K2]::keybd_event($VK_MENU, 0, 0, 0)          # Alt down
[K2]::keybd_event($VK_BACKTICK, 0, 0, 0)      # ` down -> first cycle
[K2]::keybd_event($VK_BACKTICK, 0, $KEYUP, 0) # ` up
Start-Sleep -Milliseconds 800

# Check foreground after first cycle
$fg2 = [K2]::GetForegroundWindow()
$pid2 = 0
[K2]::GetWindowThreadProcessId($fg2, [ref]$pid2) | Out-Null
$sb2 = New-Object System.Text.StringBuilder 256
[K2]::GetWindowText($fg2, $sb2, 256) | Out-Null
Write-Host "Foreground after 1st cycle: hwnd=$fg2 pid=$pid2 title='$($sb2.ToString())'"

# Press ` again for second cycle
[K2]::keybd_event($VK_BACKTICK, 0, 0, 0)
[K2]::keybd_event($VK_BACKTICK, 0, $KEYUP, 0)
Start-Sleep -Milliseconds 800

$fg3 = [K2]::GetForegroundWindow()
$pid3 = 0
[K2]::GetWindowThreadProcessId($fg3, [ref]$pid3) | Out-Null
$sb3 = New-Object System.Text.StringBuilder 256
[K2]::GetWindowText($fg3, $sb3, 256) | Out-Null
Write-Host "Foreground after 2nd cycle: hwnd=$fg3 pid=$pid3 title='$($sb3.ToString())'"

# Release Alt
[K2]::keybd_event($VK_MENU, 0, $KEYUP, 0)
Write-Host "Done"
