param([switch]$ManagedExit, [string]$Method, [string]$TestPlatform, [string]$Filter='', [Parameter(Mandatory=$true)][string]$Label, [string]$Project='D:\Fork\Windrunner')
$ErrorActionPreference='Stop'
$resolved=[IO.Path]::GetFullPath($Project).TrimEnd('\','/')
foreach($process in Get-CimInstance Win32_Process -Filter "Name='Unity.exe'") {
 if($process.ExecutablePath -match '[\\/]Unity Hub[\\/]resources[\\/]unity.exe$' -and $process.CommandLine -match '\sserve\s*$'){continue}
 if($process.CommandLine -match '\s--internal-auth-broker-serve\s*$'){continue}
 $match=[regex]::Match($process.CommandLine,'(?i)"?-projectpath"?\s+(?:"([^"]+)"|([^\s"]+))')
 if(!$match.Success){throw "Cannot identify project for Editor PID $($process.ProcessId); refusing concurrent access."}
 $other=if($match.Groups[1].Success){$match.Groups[1].Value}else{$match.Groups[2].Value}
 if([IO.Path]::GetFullPath($other).TrimEnd('\','/') -ieq $resolved){throw "Editor PID $($process.ProcessId) is using target project."}
}
$log=Join-Path 'D:\Fork\Windrunner\Logs\BonusObjectives' "$Label.log"
[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($log)) | Out-Null
if(Test-Path -LiteralPath $log){throw 'Choose a fresh validation label.'}
$arguments=@('-batchmode','-projectPath',"`"$resolved`"",'-logFile',"`"$log`"")
if($TestPlatform){$xml=Join-Path 'D:\Fork\Windrunner\Logs\BonusObjectives' "$Label.xml";$arguments+=@('-runTests','-testPlatform',$TestPlatform,'-testResults',"`"$xml`"");if($Filter){$arguments+=@('-testFilter',$Filter)}}else{if(!$ManagedExit){$arguments+='-quit'};$arguments+=@('-executeMethod',$Method)}
$p=Start-Process 'C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe' -ArgumentList $arguments -WindowStyle Hidden -PassThru
$p.WaitForExit()
Write-Output "Unity exit=$($p.ExitCode); log=$log"
if($p.ExitCode -ne 0){throw 'Unity validation failed; inspect the log.'}
if($TestPlatform){[xml]$r=Get-Content -LiteralPath $xml;$run=$r.'test-run';Write-Output "result=$($run.result) total=$($run.total) passed=$($run.passed) failed=$($run.failed)";if($run.result -ne 'Passed' -or [int]$run.total -eq 0){throw 'Tests did not pass.'}}
