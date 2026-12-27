param([ValidateSet('static','mixed','animated')]$Mode='mixed',[string]$Style='薄荷',[string]$Reference='-',[string]$Import='-',[string]$Retry='-',[string]$Approve,[switch]$Auto,[switch]$Test,[switch]$Strict)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
New-Item -ItemType Directory -Force build,dist | Out-Null
$env:TEMP=$env:TMP=(Resolve-Path build).Path
$csc=Join-Path $env:SystemRoot 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
function Invoke-Compiler {
 & $csc /nologo /codepage:65001 /optimize+ @args
 if ($LASTEXITCODE) {throw '编译失败'}
}
Invoke-Compiler /out:build/Forge.exe Pack.cs Forge.cs
$policy=if($Strict){'strict'}else{'normal'}
& ./build/Forge.exe $Mode $Style $Reference $Import $Retry $policy
if ($LASTEXITCODE) {throw '制图失败'}
$dir="draft/$Mode"
$bundle="$dir/theme.bin"
$id=(Get-FileHash $bundle).Hash
if($Test){
 Invoke-Compiler /out:build/Tests.exe /main:Tests Pack.cs Engine.cs App.cs Tests.cs
 & ./build/Tests.exe $bundle
 if($LASTEXITCODE){throw '测试失败'}
}
if(!$Auto -and !$Approve){Write-Output "查看 $dir/preview.png 与 sources.txt 后以相同参数附加 -Approve $id";return}
if($Approve -and $Approve -ne $id){throw '样稿不匹配'}
$names=@('安装鼠标主题.exe','卸载鼠标主题.exe')
$stage="build/$Mode"
New-Item -ItemType Directory -Force $stage | Out-Null
foreach($name in $names){
 $flag=if($name -eq $names[1]){'/define:RESTORE'}else{'/define:INSTALL'}
 $payload=if($name -eq $names[1]){"$dir/uninstall.idx"}else{$bundle}
 Invoke-Compiler /target:winexe '/resource:LICENSE,LICENSE' $flag "/resource:$payload,theme" "/out:$stage/$name" Pack.cs Engine.cs App.cs
}
$zip="$PWD/dist/CursorFoundry-$Mode-$($id.Substring(0,12)).zip"
$stream=[IO.File]::Create($zip)
try{
 $z=[IO.Compression.ZipArchive]::new($stream,'Create',$true,[Text.Encoding]::UTF8)
 try{foreach($name in $names){[void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($z,"$stage/$name",$name)}}finally{$z.Dispose()}
}finally{$stream.Dispose()}
$z=[IO.Compression.ZipFile]::OpenRead($zip)
try{
 if($z.Entries.Count -ne 2){throw 'ZIP 数量异常'}
 foreach($name in $names){
  $s=$z.GetEntry($name).Open()
  try{if((Get-FileHash -InputStream $s).Hash -ne (Get-FileHash "$stage/$name").Hash){throw 'ZIP 校验失败'}}finally{$s.Dispose()}
 }
}finally{$z.Dispose()}
Write-Output "PASS $zip"