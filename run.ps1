<#
.SYNOPSIS  Runs one workshop module. Example: ./run.ps1 01
.EXAMPLE   ./run.ps1 04 --filter "Name~Final_exam"
#>
param([Parameter(Mandatory)][string]$Module, [Parameter(ValueFromRemainingArguments)][string[]]$Rest)
$number = '{0:D2}' -f [int]$Module
$project = Get-ChildItem -Path "$PSScriptRoot/modules" -Directory -Filter "${number}_*" | Select-Object -First 1
if (-not $project) { Write-Error "No module $number."; exit 2 }
if ($number -eq '00') { dotnet run --project $project.FullName }
else { dotnet test $project.FullName --logger 'console;verbosity=detailed' --nologo @Rest }
exit $LASTEXITCODE
