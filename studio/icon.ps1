Add-Type -AssemblyName System.Drawing
$b=[Drawing.Bitmap]::new(64,64)
$g=[Drawing.Graphics]::FromImage($b)
$g.SmoothingMode='AntiAlias'
$g.FillEllipse([Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(0,103,99)),0,0,63,63)
$p=[Drawing.Pen]::new([Drawing.Color]::Aquamarine,5)
$p.StartCap=$p.EndCap='Round'
$i=14
foreach($h in 5,13,21,13,5){ $g.DrawLine($p,$i,(32-$h),$i,(32+$h)); $i+=9 }
$f=[IO.File]::Create("$PSScriptRoot\voice.ico")
try{[Drawing.Icon]::FromHandle($b.GetHicon()).Save($f)}finally{$f.Dispose();$p.Dispose();$g.Dispose();$b.Dispose()}
