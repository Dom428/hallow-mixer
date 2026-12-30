# Builds plugin\bin\HallowMicChain.dll (x64 VST2 for Equalizer APO) and the offline test host, with LLVM-MinGW.
#   .\plugin\build-plugin.ps1 [-Test]      (-Test also runs the offline tests)
param([switch]$Test, [string]$Llvm = "$env:LOCALAPPDATA\HallowDev\llvm-mingw-20261117-ucrt-x86_64")
$ErrorActionPreference = 'Stop'
$cc = Join-Path $Llvm 'bin\x86_64-w64-mingw32-clang.exe'
if (-not (Test-Path $cc)) { throw "LLVM-MinGW not found at $Llvm" }
$src = $PSScriptRoot; $bin = Join-Path $src 'bin'; New-Item -ItemType Directory -Force $bin | Out-Null
$dll = Join-Path $bin 'HallowMicChain.dll'
# static: no libgcc/libunwind/libc++ DLLs; only Windows' own KERNEL32 and the Universal CRT (part of Windows 10/11)
# RNNoise 0.2 (rnnoise\, unchanged from github.com/xiph/rnnoise): picks SSE4.1 or AVX2 by itself, so only those two files are built for them
$rn = Join-Path $src 'rnnoise'; $obj = Join-Path $bin 'obj'; New-Item -ItemType Directory -Force $obj | Out-Null
$def = '-DRNN_ENABLE_X86_RTCD', '-DCPU_INFO_BY_C', "-I$rn"
$objs = foreach ($f in Get-ChildItem $rn -Recurse -Filter *.c) {
    $o = Join-Path $obj ($f.BaseName + '.o'); $simd = @(if ($f.BaseName -eq 'nnet_sse4_1') { '-msse4.1' } elseif ($f.BaseName -eq 'nnet_avx2') { '-mavx2', '-mfma' } else { '-msse2' })
    & $cc -O3 -std=gnu11 -w @simd @def -c $f.FullName -o $o; if ($LASTEXITCODE -ne 0) { throw "$($f.Name) failed" }; $o
}
& $cc -O2 -std=c11 -Wall -Wextra -Wno-unused-parameter -msse2 "-I$rn" -shared -static -s `
    -o $dll (Join-Path $src 'HallowMicChain.c') @objs '-Wl,--no-insert-timestamp'
if ($LASTEXITCODE -ne 0) { throw 'plugin build failed' }
Remove-Item -Recurse -Force $obj
"Built $dll ($([math]::Round((Get-Item $dll).Length / 1KB)) KB)"
$testExe = Join-Path $bin 'chaintest.exe'
& $cc -O2 -std=c11 -Wall -static -o $testExe (Join-Path $src 'chaintest.c')
if ($LASTEXITCODE -ne 0) { throw 'test host build failed' }
"Imports:"; & (Join-Path $Llvm 'bin\llvm-readobj.exe') --coff-imports $dll | Select-String 'Name:' | Sort-Object -Unique
"Exports:"; & (Join-Path $Llvm 'bin\llvm-readobj.exe') --coff-exports $dll | Select-String 'Name:'
if ($Test) { & $testExe $dll; if ($LASTEXITCODE -ne 0) { throw "offline tests failed ($LASTEXITCODE)" } }
