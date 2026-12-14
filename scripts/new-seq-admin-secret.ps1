<#
.SYNOPSIS
    Maakt k8s/seq-admin.sops.yaml: het Seq-admin-wachtwoord als Kubernetes Secret, versleuteld met SOPS/age.

.DESCRIPTION
    Vraagt het wachtwoord (niet zichtbaar), bouwt het Secret en versleutelt het direct via stdin,
    zodat het wachtwoord nooit onversleuteld op schijf komt. Het resultaat mag gecommit worden;
    Flux ontsleutelt het in het cluster met de age-sleutel uit secret flux-system/sops-age.

    Vereist: sops (winget install SecretsOPerationS.SOPS). Draai vanuit de root van de repo.
    Ontsleutelen om te controleren (vereist de privésleutel): sops decrypt k8s/seq-admin.sops.yaml

.NOTES
    Seq gebruikt dit wachtwoord alleen bij de allereerste start. Later wijzigen gaat via de Seq-UI.
#>
$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
$target = 'k8s/seq-admin.sops.yaml'
Push-Location $repoRoot
try {
    if (-not (Get-Command sops -ErrorAction SilentlyContinue)) {
        # Terminal (bv. in Rider) gestart vóór de installatie? PATH opnieuw inlezen.
        $env:Path = [Environment]::GetEnvironmentVariable('Path', 'Machine') + ';' +
                    [Environment]::GetEnvironmentVariable('Path', 'User')
    }
    if (-not (Get-Command sops -ErrorAction SilentlyContinue)) {
        throw 'sops niet gevonden. Installeer met: winget install -e --id SecretsOPerationS.SOPS'
    }

    $secure = Read-Host -AsSecureString 'Seq admin-wachtwoord'
    $bstr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
    try {
        $password = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($bstr)
    }
    finally {
        [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr)
    }
    if ([string]::IsNullOrWhiteSpace($password)) { throw 'Wachtwoord mag niet leeg zijn.' }

    # Base64 in 'data' voorkomt YAML-escaping problemen met speciale tekens.
    $b64 = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($password))
    $manifest = @"
apiVersion: v1
kind: Secret
metadata:
  name: seq-admin
  namespace: default
type: Opaque
data:
  password: $b64
"@

    $encrypted = $manifest | sops encrypt --filename-override $target --input-type yaml --output-type yaml
    if ($LASTEXITCODE -ne 0) { throw "sops encrypt mislukt (exit $LASTEXITCODE)" }

    [IO.File]::WriteAllText((Join-Path $repoRoot $target), (($encrypted -join "`n") + "`n"))
    Write-Host "Versleuteld opgeslagen in $target. Dit bestand mag gecommit worden."
}
finally {
    Remove-Variable password, b64, manifest -ErrorAction SilentlyContinue
    Pop-Location
}
