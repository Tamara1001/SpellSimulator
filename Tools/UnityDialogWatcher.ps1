# Vigila los carteles modales de Unity que traban el Editor cuando lo manejan agentes sin nadie mirando
# y los responde solo: "Packages with Errors" -> Dismiss, "Recovering Scene Backups" -> No.
# Uso: powershell -File Tools/UnityDialogWatcher.ps1 [-Minutes 120]
param([int]$Minutes = 120)

Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
Add-Type @'
using System; using System.Runtime.InteropServices;
public static class UdwMouse {
  [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
  [DllImport("user32.dll")] public static extern void mouse_event(int f, int x, int y, int d, int e);
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
}
'@

$answers = @{ 'Packages with Errors' = 'Dismiss'; 'Recovering Scene Backups' = 'No' }
$A = [System.Windows.Automation.AutomationElement]
$Tree = [System.Windows.Automation.TreeScope]
$until = (Get-Date).AddMinutes($Minutes)

function Press($window, $label) {
    $all = $window.FindAll($Tree::Descendants, [System.Windows.Automation.Condition]::TrueCondition)
    foreach ($e in $all) {
        if ($e.Current.Name -ne $label) { continue }
        try {
            $inv = $e.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern)
            $inv.Invoke(); return $true
        } catch {
            $r = $e.Current.BoundingRectangle
            [UdwMouse]::SetForegroundWindow([IntPtr]$window.Current.NativeWindowHandle) | Out-Null
            Start-Sleep -Milliseconds 200
            [UdwMouse]::SetCursorPos([int]($r.X + $r.Width / 2), [int]($r.Y + $r.Height / 2)) | Out-Null
            Start-Sleep -Milliseconds 150
            [UdwMouse]::mouse_event(2, 0, 0, 0, 0); [UdwMouse]::mouse_event(4, 0, 0, 0, 0)
            return $true
        }
    }
    return $false
}

while ((Get-Date) -lt $until) {
    $unity = Get-Process Unity -ErrorAction SilentlyContinue
    foreach ($p in $unity) {
        $cond = New-Object System.Windows.Automation.PropertyCondition($A::ProcessIdProperty, $p.Id)
        $wins = $A::RootElement.FindAll($Tree::Children, $cond)
        foreach ($w in $wins) {
            foreach ($title in $answers.Keys) {
                $hit = $w.Current.Name -eq $title
                if (-not $hit) {
                    # El cartel puede ser hijo de la ventana principal.
                    $tc = New-Object System.Windows.Automation.PropertyCondition($A::NameProperty, $title)
                    $child = $w.FindFirst($Tree::Children, $tc)
                    if ($child) { $w = $child; $hit = $true }
                }
                if ($hit -and (Press $w $answers[$title])) {
                    "$(Get-Date -Format HH:mm:ss) [$($p.Id)] '$title' -> $($answers[$title])"
                }
            }
        }
    }
    Start-Sleep -Seconds 3
}
