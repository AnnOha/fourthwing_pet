# Rebuilds Dragon.exe from Dragon.cs with the compiler that ships with Windows.
$fw = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
Push-Location $PSScriptRoot
& "$fw\csc.exe" /nologo /target:winexe /optimize+ /codepage:65001 /out:Dragon.exe /resource:tairn.bin,tairn.bin /resource:sgaeyl.bin,sgaeyl.bin /resource:andarna.bin,andarna.bin `
  "/r:$fw\WPF\PresentationFramework.dll" "/r:$fw\WPF\PresentationCore.dll" "/r:$fw\WPF\WindowsBase.dll" `
  "/r:$fw\System.Xaml.dll" /r:System.Windows.Forms.dll /r:System.Drawing.dll Dragon.cs
Pop-Location
