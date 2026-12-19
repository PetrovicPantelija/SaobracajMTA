param([string]$n)
Add-Type -AssemblyName System.Drawing
Add-Type @"
using System; using System.Collections.Generic; using System.Runtime.InteropServices;
public class W {
 [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr dc, uint f);
 [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
 [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
 [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc cb, IntPtr l);
 public delegate bool EnumProc(IntPtr h, IntPtr l);
 public struct RECT{public int L,T,R,B;}
 [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, System.Text.StringBuilder s, int n);
 public static string Title(IntPtr h){ var s=new System.Text.StringBuilder(256); GetWindowText(h,s,256); return s.ToString(); }
 public static List<IntPtr> ForPid(uint pid){ var l=new List<IntPtr>(); EnumWindows((h,x)=>{ uint p; GetWindowThreadProcessId(h,out p); if(p==pid && IsWindowVisible(h)) l.Add(h); return true;},IntPtr.Zero); return l; }
}
"@
$p = Get-Process Saobracaj | Where-Object {$_.MainWindowHandle -ne 0} | Select-Object -First 1
$main=$p.MainWindowHandle
$mr = New-Object W+RECT; [W]::GetWindowRect($main,[ref]$mr) | Out-Null
$w=$mr.R-$mr.L; $h=$mr.B-$mr.T
$bmp = New-Object System.Drawing.Bitmap $w,$h
$g=[System.Drawing.Graphics]::FromImage($bmp)
function Draw($hw,$ox,$oy,$ww,$hh){ $b=New-Object System.Drawing.Bitmap $ww,$hh; $gg=[System.Drawing.Graphics]::FromImage($b); $dc=$gg.GetHdc(); [W]::PrintWindow($hw,$dc,2)|Out-Null; $gg.ReleaseHdc($dc); $script:g.DrawImage($b,$ox,$oy); $gg.Dispose(); $b.Dispose() }
Draw $main 0 0 $w $h
$lst=[W]::ForPid([uint32]$p.Id); [array]::Reverse($lst)
foreach($hw in $lst){ if($hw -ne $main -and [W]::Title($hw) -ne 'Logovanje'){ $r=New-Object W+RECT; [W]::GetWindowRect($hw,[ref]$r)|Out-Null; $ww=$r.R-$r.L; $hh=$r.B-$r.T; if($ww -gt 50 -and $hh -gt 50 -and $ww -lt $w){ Draw $hw ($r.L-$mr.L) ($r.T-$mr.T) $ww $hh } } }
$bmp.Save("D:\Cloude\LG\SaobracajMTA\Output\TestVideo_Cist\$n.png"); $g.Dispose(); $bmp.Dispose(); "ok $n"
