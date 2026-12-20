# Chhat Hopper - tiny local web server for the WebGL build.
# Browsers refuse to run Unity WebGL games from file://, so this serves this folder at http://localhost:8080
# using only Windows PowerShell (no Python or other installs needed). Close this window to stop the game server.
param([switch]$NoBrowser)
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$port = 8080
$listener = New-Object System.Net.HttpListener
while ($true) {
    try {
        $listener = New-Object System.Net.HttpListener
        $listener.Prefixes.Add("http://localhost:$port/")
        $listener.Start()
        break
    } catch {
        $port++
        if ($port -gt 8099) { Write-Host "No free port found (8080-8099)."; Read-Host "Press Enter to close"; exit 1 }
    }
}

$types = @{
    ".html" = "text/html; charset=utf-8"; ".js" = "application/javascript"; ".css" = "text/css"
    ".wasm" = "application/wasm"; ".data" = "application/octet-stream"; ".png" = "image/png"
    ".ico" = "image/x-icon"; ".json" = "application/json"; ".gz" = "application/octet-stream"
}

$url = "http://localhost:$port/"
Write-Host "Chhat Hopper is running at $url"
Write-Host "Keep this window open while you play. Close it to stop."
if (-not $NoBrowser) { Start-Process $url }

while ($listener.IsListening) {
    $ctx = $listener.GetContext()
    $res = $ctx.Response
    try {
        $path = [Uri]::UnescapeDataString($ctx.Request.Url.AbsolutePath.TrimStart('/'))
        if ($path -eq "") { $path = "index.html" }
        $file = [IO.Path]::GetFullPath((Join-Path $root $path))
        if (-not $file.StartsWith($root) -or -not (Test-Path $file -PathType Leaf)) {
            $res.StatusCode = 404
        } else {
            $name = [IO.Path]::GetFileName($file)
            $ext = [IO.Path]::GetExtension($file).ToLower()
            # Unity's .gz files: tell the browser they are gzip, with the real type underneath.
            if ($ext -eq ".gz") {
                $inner = [IO.Path]::GetExtension($name.Substring(0, $name.Length - 3)).ToLower()
                $res.AddHeader("Content-Encoding", "gzip")
                $res.ContentType = if ($types.ContainsKey($inner)) { $types[$inner] } else { "application/octet-stream" }
            } else {
                $res.ContentType = if ($types.ContainsKey($ext)) { $types[$ext] } else { "application/octet-stream" }
            }
            $bytes = [IO.File]::ReadAllBytes($file)
            $res.ContentLength64 = $bytes.Length
            $res.OutputStream.Write($bytes, 0, $bytes.Length)
        }
    } catch {
        $res.StatusCode = 500
    } finally {
        $res.OutputStream.Close()
    }
}
