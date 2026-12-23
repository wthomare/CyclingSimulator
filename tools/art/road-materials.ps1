$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -Path "$PSScriptRoot\RoadBaker.cs"
[RoadBaker]::Bake((Resolve-Path "$PSScriptRoot\..\..\src\Game").Path)
