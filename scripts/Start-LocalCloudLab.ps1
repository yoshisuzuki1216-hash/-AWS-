$ErrorActionPreference = 'Stop'
$publishDirectory = Split-Path -Parent $MyInvocation.MyCommand.Path
$dataDirectory = Join-Path $publishDirectory 'App_Data'
$keyDirectory = Join-Path $dataDirectory 'ssh-host-keys'

New-Item -ItemType Directory -Path $keyDirectory -Force | Out-Null
$env:Lab__DatabasePath = Join-Path $dataDirectory 'localcloudlab.db'
$env:ASPNETCORE_URLS = 'http://127.0.0.1:51920'
$env:ASPNETCORE_HTTPS_PORT = ''

$process = Start-Process -FilePath (Join-Path $publishDirectory 'LocalCloudLab.exe') -WorkingDirectory $publishDirectory -PassThru
$ready = $false
for ($attempt = 0; $attempt -lt 50; $attempt++) {
	if ($process.HasExited) {
		throw "LocalCloudLab exited with code $($process.ExitCode)."
	}

	$client = [System.Net.Sockets.TcpClient]::new()
	try {
		$client.Connect('127.0.0.1', 51920)
		$ready = $true
		break
	}
	catch [System.Net.Sockets.SocketException] {
		Start-Sleep -Milliseconds 200
	}
	finally {
		$client.Dispose()
	}
}

if (-not $ready) {
	throw 'LocalCloudLab did not start listening on 127.0.0.1:51920.'
}

Start-Process 'http://127.0.0.1:51920'
Wait-Process -Id $process.Id
