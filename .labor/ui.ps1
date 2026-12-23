function Note($t) { Write-Host "::notice::$t" }
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Windows.Forms
Add-Type 'using System;using System.Runtime.InteropServices;public class W{[DllImport("user32.dll")]public static extern bool PostMessage(IntPtr h,uint m,IntPtr w,IntPtr l);[DllImport("user32.dll")]public static extern bool SetForegroundWindow(IntPtr h);}'
$A = [System.Windows.Automation.AutomationElement]; $T = [System.Windows.Automation.TreeScope]
function All($procId) {
  $c = New-Object System.Windows.Automation.PropertyCondition($A::ProcessIdProperty, $procId)
  $A::RootElement.FindAll($T::Descendants, $c)
}
function Click($procId, $name) {
  for ($i = 0; $i -lt 15; $i++) {
    $b = All $procId | Where-Object { $_.Current.Name -eq $name -and $_.Current.NativeWindowHandle -ne 0 } | Select-Object -First 1
    if ($b) { [void][W]::PostMessage([IntPtr]$b.Current.NativeWindowHandle, 0xF5, 0, 0); return $true }
    Start-Sleep 1
  }
  Note "Knopf fehlt: $name | sichtbar: $((All $procId | ForEach-Object { $_.Current.Name } | Select-Object -First 30) -join ' ; ')"; return $false
}
foreach ($v in 'alt', 'neu') { foreach ($sc in 'echt', 'exe-getauscht') {
  Set-Content .labor/srv/scenario $sc
  $d = "ui-$v-$sc"; New-Item -ItemType Directory $d | Out-Null; Copy-Item lab/$v/NeuroSim.exe $d
  $h = (Get-FileHash $d/NeuroSim.exe).Hash
  $p = Start-Process "$PWD/$d/NeuroSim.exe" -PassThru; Start-Sleep 10; $p.Refresh()
  [void][W]::SetForegroundWindow($p.MainWindowHandle); [System.Windows.Forms.SendKeys]::SendWait('{F1}'); Start-Sleep 2
  $ok = (Click $p.Id 'Einstellungen') -and (Click $p.Id 'Jetzt nach Updates suchen') -and (Click $p.Id 'Jetzt aktualisieren')
  Start-Sleep 15; $p.Refresh()
  $msg = if ($p.HasExited) { 'Programm beendet' } else { (All $p.Id | ForEach-Object { $_.Current.Name } | Where-Object { $_ -match 'installiert|Prüfsumme|konnte' }) -join ' ; ' }
  Note "Echte NeuroSim.exe ($v), $sc | bedient=$ok | neue Version gestartet: $(Test-Path $d/gestartet.txt) | EXE ersetzt: $((Get-FileHash $d/NeuroSim.exe).Hash -ne $h) | $msg | $((Get-ChildItem $d).Name -join ',')"
  if (-not $p.HasExited) { $p.Kill(); $p.WaitForExit() }
} }
