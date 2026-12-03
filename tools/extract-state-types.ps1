param(
    [string]$Source = "${env:ProgramFiles(x86)}\CLARICOM\CLARiTYConfig\en.lang.xml",
    [string]$Destination = (Join-Path $PSScriptRoot "..\assets\state-types.xml")
)

if (-not (Test-Path $Source)) {
    Write-Error "Language file not found: $Source"
    exit 1
}

$document = New-Object Xml.XmlDocument
$document.Load($Source)
$ns = New-Object Xml.XmlNamespaceManager($document.NameTable)
$ns.AddNamespace("l", "http://schemas.zipher.co.uk/languagefile.xsd")
$types = $document.SelectNodes("//l:StateType", $ns)

$settings = New-Object Xml.XmlWriterSettings
$settings.Indent = $true
$settings.Encoding = New-Object Text.UTF8Encoding($false)
$settings.NewLineChars = "`r`n"

$fullDestination = if ([IO.Path]::IsPathRooted($Destination)) {
    [IO.Path]::GetFullPath($Destination)
} else {
    [IO.Path]::GetFullPath((Join-Path $PSScriptRoot $Destination))
}
$directory = Split-Path $fullDestination
if (-not (Test-Path $directory)) {
    New-Item -ItemType Directory -Force $directory | Out-Null
}

$writer = [Xml.XmlWriter]::Create($fullDestination, $settings)
try {
    $writer.WriteStartDocument()
    $writer.WriteStartElement("StateTypes")
    $writer.WriteAttributeString("source", "CLARiTYConfig en.lang.xml")
    foreach ($type in $types) {
        $writer.WriteStartElement("StateType")
        $writer.WriteAttributeString("id", $type.GetAttribute("id"))
        foreach ($state in $type.SelectNodes("l:S", $ns)) {
            $writer.WriteStartElement("S")
            $writer.WriteAttributeString("id", $state.GetAttribute("id"))
            $writer.WriteAttributeString("t", $state.GetAttribute("t"))
            $writer.WriteEndElement()
        }
        $writer.WriteEndElement()
    }
    $writer.WriteEndElement()
    $writer.WriteEndDocument()
}
finally {
    $writer.Close()
}

Write-Host "Wrote $($types.Count) state types to $fullDestination"
