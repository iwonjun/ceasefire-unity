# 방금 켠 측정 창을 다른 창들 뒤로 보내고, 쓰던 창을 다시 앞에 둔다. 가려져 있어도 그리기는 그대로 한다
param([string]$Where = '*CFPerf*')
Add-Type @"
using System;using System.Runtime.InteropServices;
public class W{[DllImport("user32.dll")]public static extern IntPtr GetForegroundWindow();[DllImport("user32.dll")]public static extern bool SetForegroundWindow(IntPtr h);[DllImport("user32.dll")]public static extern bool SetWindowPos(IntPtr h,IntPtr a,int x,int y,int w,int d,uint f);}
"@
$was = [W]::GetForegroundWindow(); $end = (Get-Date).AddSeconds(25)
while ((Get-Date) -lt $end) {
    $p = Get-Process Ceasefire -ErrorAction SilentlyContinue | Where-Object { $_.Path -like $Where -and $_.MainWindowHandle -ne 0 } | Select-Object -First 1
    if ($p) { [void][W]::SetWindowPos($p.MainWindowHandle, [IntPtr]1, 0, 0, 0, 0, 0x13); if ([W]::GetForegroundWindow() -eq $p.MainWindowHandle) { [void][W]::SetForegroundWindow($was) } }
    Start-Sleep -Milliseconds 60
}
