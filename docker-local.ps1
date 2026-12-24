param(
    [ValidateSet('up', 'seed', 'reset', 'status', 'logs', 'stop', 'site')]
    [string]$Action = 'up',
    [switch]$Build,
    [switch]$ConfirmReset
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$envFile = Join-Path $root '.env.docker.local'
$credentialsFile = Join-Path $root '.docker-local-credentials.txt'
$project = 'sipat-online-dev'
$apiImage = 'sipat-online-dev-api:local'
$webImage = "$project-web"
# the public site (landing page and checkout) has an image of its own, apart from the platform's
$siteImage = "$project-site"

function Invoke-Compose {
    $previousErrorActionPreference = $ErrorActionPreference
    try {
        $ErrorActionPreference = 'Continue'
        & docker compose --project-directory $root --project-name $project --file (Join-Path $root 'compose.yaml') --env-file $envFile @args
        $exitCode = $LASTEXITCODE
    }
    finally {
        $ErrorActionPreference = $previousErrorActionPreference
    }
    if ($exitCode -ne 0) {
        throw "Docker Compose falhou (codigo $exitCode)."
    }
}

function Test-LocalTenant([string]$HostName) {
    $probe = @'
const fs = require('fs');
const https = require('https');
const host = process.argv[2];
const paths = ['/app/SipatOnline.Web/node_modules/.vite/basic-ssl-demo/_cert.pem', '/app/SipatOnline.Web/node_modules/.vite/basic-ssl/_cert.pem', '/app/node_modules/.vite/basic-ssl-demo/_cert.pem', '/app/node_modules/.vite/basic-ssl/_cert.pem'];
const pem = fs.readFileSync(paths.find(path => fs.existsSync(path)), 'utf8');
const certificate = pem.match(/-----BEGIN CERTIFICATE-----[\s\S]*?-----END CERTIFICATE-----/)[0];
const request = https.get({ hostname: '127.0.0.1', port: 5173, servername: host, path: '/api/tenant/branding', headers: { host }, ca: certificate }, response => {
  response.resume();
  response.on('end', () => { if (response.statusCode !== 200) { console.error(`HTTP ${response.statusCode}`); process.exitCode = 1; } });
});
request.on('error', error => { console.error(error.message); process.exitCode = 1; });
request.setTimeout(4000, () => request.destroy(new Error('timeout')));
'@
    $previousErrorActionPreference = $ErrorActionPreference
    try {
        $ErrorActionPreference = 'Continue'
        $output = @($probe | & docker compose --project-directory $root --project-name $project `
            --file (Join-Path $root 'compose.yaml') --env-file $envFile exec -T web node - $HostName 2>&1)
        $exitCode = $LASTEXITCODE
    }
    finally {
        $ErrorActionPreference = $previousErrorActionPreference
    }
    return [pscustomobject]@{ Success = ($exitCode -eq 0); Detail = ($output -join ' ') }
}

function New-LocalPassword {
    $bytes = New-Object byte[] 24
    $random = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    try {
        $random.GetBytes($bytes)
    }
    finally {
        $random.Dispose()
    }
    return 'Aa1!' + ([BitConverter]::ToString($bytes).Replace('-', ''))
}

if ($Build -and $Action -ne 'up') {
    throw '-Build pode ser usado apenas com up.'
}
if ($ConfirmReset -and $Action -ne 'reset') {
    throw '-ConfirmReset pode ser usado apenas com reset.'
}
if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
    throw 'Docker nao encontrado. Instale e inicie o Docker Desktop.'
}
& docker info --format '{{.ServerVersion}}' 2>$null | Out-Null
if ($LASTEXITCODE -ne 0) {
    throw 'Docker Desktop nao esta pronto. Inicie-o e tente novamente.'
}

if (-not (Test-Path -LiteralPath $envFile)) {
    if ($Action -ne 'up') {
        throw 'Ambiente local nao configurado. Execute .\docker-local.ps1 up primeiro.'
    }
    if (Test-Path -LiteralPath $credentialsFile) {
        throw 'Arquivo de credenciais ja existe sem configuracao; nao sera sobrescrito.'
    }
    $volumeName = "${project}_postgres-data"
    $existingVolumes = & docker volume ls --quiet --filter "name=^${volumeName}$"
    if ($LASTEXITCODE -ne 0) {
        throw 'Nao foi possivel verificar o volume local do banco.'
    }
    if ($existingVolumes -contains $volumeName) {
        throw 'O volume do banco ja existe sem o arquivo de configuracao. Recupere .env.docker.local; ele nao sera substituido.'
    }
    $databasePassword = New-LocalPassword
    $participantPassword = New-LocalPassword
    $adminPassword = New-LocalPassword
    $operatorPassword = New-LocalPassword
    # the demo display names say "demonstracao" with its accents, built from char codes so this file stays ASCII (Windows PowerShell 5.1)
    $demo = 'demonstra' + [char]0x00E7 + [char]0x00E3 + 'o'
    $configuration = @(
        'POSTGRES_DB=sipat_online'
        'POSTGRES_USER=sipat_online'
        "POSTGRES_PASSWORD=$databasePassword"
        'POSTGRES_PORT=5438'
        'API_PORT=8088'
        'WEB_PORT=5188'
        'LOCAL_BIND_ADDRESS=127.0.0.1'
        "SIPAT_API_IMAGE=$apiImage"
        'TENANT_ID=11111111-1111-1111-1111-111111111111'
        'TENANT_KEY=microsoft-demo'
        'TENANT_NAME=Microsoft'
        'TENANT_BASE_DOMAIN=localhost'
        'PLATFORM_HOST=ops.localhost'
        'DEVELOPMENT_SAMPLE_ENABLED=true'
        'DEMO_PRESENTATION_ENABLED=false'
        'DEMO_VIDEO_SIZE_BYTES=0'
        'DEVELOPMENT_SAMPLE_PARTICIPANT_LOGIN_IDENTIFIER=participante.demo'
        "DEVELOPMENT_SAMPLE_PARTICIPANT_DISPLAY_NAME=Participante de $demo"
        "DEVELOPMENT_SAMPLE_PARTICIPANT_PASSWORD=$participantPassword"
        'BOOTSTRAP_ADMIN_LOGIN_IDENTIFIER=admin.demo'
        "BOOTSTRAP_ADMIN_DISPLAY_NAME=Administrador de $demo"
        "BOOTSTRAP_ADMIN_PASSWORD=$adminPassword"
        'PLATFORM_OPERATOR_LOGIN_IDENTIFIER=operador.demo'
        "PLATFORM_OPERATOR_DISPLAY_NAME=Operador de $demo"
        "PLATFORM_OPERATOR_PASSWORD=$operatorPassword"
    )
    $credentials = @(
        'SIPAT Online - credenciais locais de desenvolvimento'
        'Somente para uso local. Nao compartilhar nem usar em producao.'
        ''
        'Empresa: https://microsoft-demo.localhost:5188'
        "Participante: participante.demo / $participantPassword"
        "Administrador da empresa: admin.demo / $adminPassword"
        ''
        'Operacao: https://ops.localhost:5188'
        "Operador da plataforma: operador.demo / $operatorPassword"
        ''
        'PostgreSQL: localhost:5438, banco e usuario sipat_online'
        "Senha PostgreSQL: $databasePassword"
        ''
        'O seed nao altera a senha de contas ja existentes.'
    )
    $encoding = New-Object System.Text.UTF8Encoding($false)
    [System.IO.File]::WriteAllLines($envFile, $configuration, $encoding)
    [System.IO.File]::WriteAllLines($credentialsFile, $credentials, $encoding)
    Write-Host "Configuracao e credenciais locais criadas em $credentialsFile"
}
elseif (-not (Test-Path -LiteralPath $credentialsFile)) {
    Write-Warning 'O documento local de credenciais nao foi encontrado; ele nao sera recriado com senhas possivelmente incorretas.'
}

$settings = @{}
Get-Content -LiteralPath $envFile | ForEach-Object {
    if ($_ -match '^\s*([A-Za-z_][A-Za-z0-9_]*)=(.*)$') {
        $settings[$Matches[1]] = $Matches[2]
    }
}
foreach ($key in $settings.Keys) {
    if ([Environment]::GetEnvironmentVariable($key, 'Process')) {
        throw "A variavel $key esta definida no processo e sobrescreveria a configuracao local. Remova-a antes de continuar."
    }
    $apiImage = $settings['SIPAT_API_IMAGE']
    $webPort = $settings['WEB_PORT']
    if (-not $apiImage -or $webPort -notmatch '^\d+$' -or [int]$webPort -lt 1 -or [int]$webPort -gt 65535) {
        throw 'SIPAT_API_IMAGE e WEB_PORT validos sao obrigatorios no arquivo local.'
    }
}
$sitePort = if ($settings['SITE_PORT']) { $settings['SITE_PORT'] } else { '5190' }
if ($sitePort -notmatch '^\d+$' -or [int]$sitePort -lt 1 -or [int]$sitePort -gt 65535) {
    throw 'SITE_PORT invalida no arquivo local.'
}

function Wait-LocalSite {
    for ($attempt = 0; $attempt -lt 15; $attempt++) {
        try {
            $response = Invoke-WebRequest -Uri "http://127.0.0.1:$sitePort/" -UseBasicParsing -TimeoutSec 4
            if ($response.StatusCode -eq 200) { return }
        }
        catch { }
        Start-Sleep -Seconds 1
    }
    throw "O site nao respondeu em http://localhost:$sitePort"
}

function Set-LocalSetting([string]$Key, [string]$Value) {
    $escapedKey = [regex]::Escape($Key)
    $lines = @(Get-Content -LiteralPath $envFile -Encoding UTF8)
    $found = $false
    for ($index = 0; $index -lt $lines.Count; $index++) {
        if ($lines[$index] -match "^\s*$escapedKey=") {
            $lines[$index] = "$Key=$Value"
            $found = $true
        }
    }
    if (-not $found) {
        $lines += "$Key=$Value"
    }
    $encoding = New-Object System.Text.UTF8Encoding($false)
    [System.IO.File]::WriteAllLines($envFile, $lines, $encoding)
    $settings[$Key] = $Value
}

# The database, its migrations and seeds, then the applications, until they answer: the same for up and reset.
function Start-LocalStack {
    Write-Host 'Iniciando PostgreSQL e verificando migrations e seed...'
    Invoke-Compose up -d --wait postgres
    Invoke-Compose run --rm --no-deps db-init
    Invoke-Compose up -d --no-build api web site
    $ready = $false
    for ($attempt = 0; $attempt -lt 30; $attempt++) {
        $probe = Test-LocalTenant $settings['PLATFORM_HOST']
        if ($probe.Success) {
            $ready = $true
            break
        }
        Start-Sleep -Seconds 2
    }
    if (-not $ready) {
        throw "O portal nao respondeu corretamente: $($probe.Detail)"
    }
    Write-Host "Operacional: https://$($settings['PLATFORM_HOST']):$webPort ; empresa: https://$($settings['TENANT_KEY']).$($settings['TENANT_BASE_DOMAIN']):$webPort"
    Wait-LocalSite
    Write-Host "Site: http://localhost:$sitePort"
    Write-Host "Credenciais locais: $credentialsFile"
}

function Update-DemoCredentials {
    if (-not (Test-Path -LiteralPath $credentialsFile)) {
        throw "Arquivo local de credenciais nao encontrado: $credentialsFile"
    }
    $existing = [System.IO.File]::ReadAllText($credentialsFile)
    $marker = '## Contas da apresentacao demo (somente ambiente local)'
    $markerIndex = $existing.IndexOf($marker, [StringComparison]::Ordinal)
    if ($markerIndex -ge 0) {
        $existing = $existing.Substring(0, $markerIndex).TrimEnd()
    }
    $existing = [regex]::Replace(
        $existing,
        '(?im)^Participante:\s+participante\.demo\s*/[^\r\n]*(?:\r?\n)?',
        '')
    $section = [System.Collections.Generic.List[string]]::new()
    $section.Add($marker)
    $section.Add('Empresas ficticias de demonstracao; nao representam contas das empresas reais.')
    $section.Add('Senha compartilhada pelos colaboradores abaixo: ' + $settings['DEVELOPMENT_SAMPLE_PARTICIPANT_PASSWORD'])
    foreach ($company in @(
        @('microsoft-demo', 'Microsoft'), @('google-demo', 'Google'), @('amazon-demo', 'Amazon'),
        @('apple-demo', 'Apple'), @('meta-demo', 'Meta'), @('oracle-demo', 'Oracle'),
        @('ibm-demo', 'IBM'), @('netflix-demo', 'Netflix'), @('adobe-demo', 'Adobe'),
        @('salesforce-demo', 'Salesforce')
    )) {
        $section.Add("$($company[1]): https://$($company[0]).localhost:$($settings['WEB_PORT'])")
        $section.Add('  Colaboradores: maria.jose (Maria Jose Oliveira) e jose.maria (Jose Maria Santos)')
    }
    $encoding = New-Object System.Text.UTF8Encoding($false)
    $temporaryCredentialsFile = Join-Path $root ".docker-local-credentials.$([guid]::NewGuid().ToString('N')).tmp"
    $backupCredentialsFile = Join-Path $root ".docker-local-credentials.$([guid]::NewGuid().ToString('N')).backup.tmp"
    $replaced = $false
    try {
        [System.IO.File]::WriteAllText(
            $temporaryCredentialsFile,
            $existing.TrimEnd() + [Environment]::NewLine + [Environment]::NewLine +
            ($section -join [Environment]::NewLine) + [Environment]::NewLine,
            $encoding)
        [System.IO.File]::Replace($temporaryCredentialsFile, $credentialsFile, $backupCredentialsFile)
        $replaced = $true
    }
    finally {
        if (Test-Path -LiteralPath $temporaryCredentialsFile) {
            Remove-Item -LiteralPath $temporaryCredentialsFile -Force
        }
        if ($replaced -and (Test-Path -LiteralPath $backupCredentialsFile)) {
            Remove-Item -LiteralPath $backupCredentialsFile -Force
        }
    }
}

switch ($Action) {
    'up' {
        $previousErrorActionPreference = $ErrorActionPreference
        try {
            $ErrorActionPreference = 'Continue'
            & docker image inspect $apiImage $webImage *> $null
            $imagesAvailable = $LASTEXITCODE -eq 0
            & docker image inspect $siteImage *> $null
            $siteImageAvailable = $LASTEXITCODE -eq 0
        }
        finally {
            $ErrorActionPreference = $previousErrorActionPreference
        }
        if ($Build -or -not $imagesAvailable) {
            Write-Host 'Construindo imagens locais...'
            Invoke-Compose build api web site
        }
        elseif (-not $siteImageAvailable) {
            Write-Host 'Construindo a imagem do site...'
            Invoke-Compose build site
        }
        Start-LocalStack
    }
    'site' {
        # only the site: the platform's containers are not touched
        Invoke-Compose build site
        Invoke-Compose up -d --no-build --no-deps site
        Wait-LocalSite
        Write-Host "Site: http://localhost:$sitePort"
    }
    'seed' {
        Invoke-Compose up -d --wait postgres
        Invoke-Compose run --rm --no-deps db-init
    }
    'reset' {
        if (-not $ConfirmReset) {
            throw 'O reset apaga todos os dados do PostgreSQL local. Revise o escopo e execute novamente com -ConfirmReset.'
        }
        if (-not (Test-Path -LiteralPath $credentialsFile)) {
            throw "Arquivo local de credenciais nao encontrado: $credentialsFile"
        }
        $databaseVolume = "${project}_postgres-data"
        $videoPath = Join-Path $env:TEMP "$project-demo-video-$([guid]::NewGuid().ToString('N')).mp4"
        try {
            # what can fail for a reason outside this computer comes first: until the volume goes away nothing was lost
            Write-Host 'Baixando a amostra publica de video da demonstracao...'
            Invoke-WebRequest -Uri 'https://interactive-examples.mdn.mozilla.net/media/cc0-videos/flower.mp4' `
                -OutFile $videoPath -TimeoutSec 60 -UseBasicParsing
            $videoSize = (Get-Item -LiteralPath $videoPath).Length
            if ($videoSize -lt 1024) {
                throw 'O video de demonstracao baixado nao e um MP4 valido; nenhum dado foi apagado.'
            }
            Invoke-Compose build api web site

            Write-Host "Parando os servicos locais e apagando somente $databaseVolume..."
            Invoke-Compose rm --stop --force api postgres
            & docker volume rm $databaseVolume
            if ($LASTEXITCODE -ne 0) { throw "Nao foi possivel remover o volume local do PostgreSQL ($databaseVolume)." }
            Set-LocalSetting 'TENANT_KEY' 'microsoft-demo'
            Set-LocalSetting 'TENANT_NAME' 'Microsoft'
            Set-LocalSetting 'DEMO_PRESENTATION_ENABLED' 'true'
            Set-LocalSetting 'DEMO_VIDEO_SIZE_BYTES' "$videoSize"
            Start-LocalStack

            # the one video every course of the demonstration plays (DemoVideo.Id)
            $videoFile = ([guid]'c5000000-0000-4000-8000-000000000001').ToString('N') + '.video'
            Invoke-Compose exec -T api mkdir -p /app/platform-course-videos
            Invoke-Compose cp $videoPath "api:/app/platform-course-videos/$videoFile"
            Update-DemoCredentials
            Write-Host "Demonstracao pronta: as empresas e as contas estao em $credentialsFile"
        }
        finally {
            if (Test-Path -LiteralPath $videoPath) {
                Remove-Item -LiteralPath $videoPath -Force
            }
        }
    }
    'status' { Invoke-Compose ps }
    'logs' { Invoke-Compose logs --tail 100 -f api web }
    'stop' { Invoke-Compose stop }
}
