#!/usr/bin/env bash
# Os dados de exemplo da própria versão que está no ar (dez empresas), e um vídeo, uma logo e uma capa feitos aqui
set -euo pipefail
set -a; . /tmp/ensaio.env; set +a
image="sipat-online-api:$(git -C /tmp/antes rev-parse --short=12 HEAD)"
docker run --rm --network sipat-online-production_data -e ASPNETCORE_ENVIRONMENT=Development \
  -e "ConnectionStrings__SipatOnline=Host=postgres;Port=5432;Database=sipat_online;Username=sipat_online;Password=$POSTGRES_PASSWORD" \
  -e SipatOnline__Tenant__Id=11111111-1111-1111-1111-111111111111 -e SipatOnline__Tenant__Key=microsoft-demo -e SipatOnline__Tenant__Name=Microsoft \
  -e "SipatOnline__Tenant__BaseDomain=$BASE" -e "SipatOnline__Tenant__PlatformHost=$PLATFORM_HOST" -e SipatOnline__DevelopmentProxy__Host=localhost \
  -e SipatOnline__Learning__DevelopmentSampleEnabled=true -e SipatOnline__DemoPresentation__Enabled=true -e SipatOnline__DemoPresentation__VideoSizeBytes=1000000 \
  -e SipatOnline__Learning__DevelopmentSampleParticipant__LoginIdentifier=participante.demo -e SipatOnline__Learning__DevelopmentSampleParticipant__DisplayName=Participante \
  -e "SipatOnline__Learning__DevelopmentSampleParticipant__Password=$PESSOAS_SENHA" \
  -e SipatOnline__BootstrapAdmin__LoginIdentifier=admin.demo -e SipatOnline__BootstrapAdmin__DisplayName=Administradora -e "SipatOnline__BootstrapAdmin__Password=$PESSOAS_SENHA" \
  -e "SipatOnline__PlatformOperator__LoginIdentifier=$PLATFORM_OPERATOR_LOGIN_IDENTIFIER" -e SipatOnline__PlatformOperator__DisplayName=Operacao \
  -e "SipatOnline__PlatformOperator__Password=$PLATFORM_OPERATOR_PASSWORD" \
  "$image" --initialize-database > /tmp/saida/dados.log 2>&1 || { tail -30 /tmp/saida/dados.log; exit 1; }
mkdir -p /tmp/midia && chmod 777 /tmp/midia
ff() { docker run --rm --user 0 -v /tmp/midia:/midia --entrypoint ffmpeg "$image" -v error -y "$@"; }
ff -f lavfi -i testsrc2=size=1280x720:rate=25:duration=20 -f lavfi -i sine=frequency=440:duration=20 -c:v libx264 -preset veryfast -pix_fmt yuv420p -c:a aac -shortest -movflags +faststart /midia/video.mp4
ff -f lavfi -i color=c=0x1d4ed8:size=480x160 -frames:v 1 /midia/logo.png
ff -f lavfi -i testsrc=size=1600x900 -frames:v 1 /midia/capa.jpg
ls -la /tmp/midia
bash ensaio/banco.sh antes
