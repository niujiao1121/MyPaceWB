# Ignore only the PE timestamp and the per-build module GUID emitted by .NET Framework csc.
# Work on a byte array. Never rewrite the DLL.
param([Parameter(Mandatory)][string]$Path)
$ErrorActionPreference = 'Stop'
$bytes = [IO.File]::ReadAllBytes((Resolve-Path -LiteralPath $Path).Path)
$stream = [IO.MemoryStream]::new($bytes, $false)
$pe = [Reflection.PortableExecutable.PEReader]::new($stream)
try {
    $reader = [Reflection.Metadata.PEReaderExtensions]::GetMetadataReader($pe)
    $id = $reader.GetGuid($reader.GetModuleDefinition().Mvid).ToByteArray()
    $hex = [Convert]::ToHexString($bytes)
    $guid = [Convert]::ToHexString($id)
    $index = $hex.IndexOf($guid, [StringComparison]::Ordinal)
    if ($index -lt 0 -or $index % 2 -or $index -ne $hex.LastIndexOf($guid, [StringComparison]::Ordinal)) {
        throw 'Ambiguous MVID'
    }
    [array]::Clear($bytes, ($index / 2), 16)
    [array]::Clear($bytes, ($pe.PEHeaders.CoffHeaderStartOffset + 4), 4)
    [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes))
} finally { $pe.Dispose(); $stream.Dispose() }
