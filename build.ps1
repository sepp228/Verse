$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $f = "$env:windir\Microsoft.NET\Framework64\v4.0.30319"
    $m = "$env:windir\System32\WinMetadata"
    $runtime = (Get-ChildItem "$env:windir\Microsoft.NET\assembly\GAC_MSIL\System.Runtime" -Recurse -Filter System.Runtime.dll | Select-Object -First 1).FullName
    $refs = @($runtime, "$f\WPF\PresentationCore.dll", "$f\WPF\PresentationFramework.dll", "$f\WPF\WindowsBase.dll",
        'System.Xaml.dll','System.Web.Extensions.dll','System.Windows.Forms.dll','System.Drawing.dll',"$f\System.Numerics.dll",
        "$m\Windows.Media.winmd","$m\Windows.Foundation.winmd","$m\Windows.Storage.winmd","$m\Windows.AI.winmd")
    $flags = $refs | ForEach-Object { "/r:$_" }
    New-Item -ItemType Directory -Force bin/VerseData | Out-Null
    if ((Get-FileHash VerseData/yamnet.onnx).Hash -ne 'd3835ffbbd4a1bb3e777f0ca217b5007907f5171dd5d17c4236b95b2af8f908e') { throw 'Invalid model file' }
    & "$f\csc.exe" /nologo /utf8output /optimize+ /target:winexe /nowarn:0649 /out:bin\Verse.exe /win32manifest:assets\verse.manifest /win32icon:assets\verse.ico /resource:assets\brand.png,brand.png @flags src\*.cs
    if ($LASTEXITCODE -ne 0) { throw 'Build failed. Close Verse before rebuilding.' }
    Copy-Item VerseData/* bin/VerseData -Force
    Write-Output 'Built bin/Verse.exe'
} finally { Pop-Location }
