#!/usr/bin/env bash
# A máquina do GitHub faz o papel da VM: SSH para ela mesma, certificado próprio e um "R2" local (MinIO).
set -euo pipefail
base=127-0-0-1.sslip.io
sudo apt-get update -q > /dev/null
sudo apt-get install -y -q openssh-server > /dev/null
sudo systemctl enable --now ssh > /dev/null 2>&1
mkdir -p ~/.ssh /tmp/saida && chmod 700 ~/.ssh && chmod go-w ~
ssh-keygen -q -t ed25519 -N '' -f ~/.ssh/ensaio
cat ~/.ssh/ensaio.pub >> ~/.ssh/authorized_keys && chmod 600 ~/.ssh/authorized_keys
ssh-keyscan -T 10 127.0.0.1 > ~/.ssh/ensaio_hosts 2> /dev/null
for name in "" ops. aspire. microsoft-demo. google-demo. ensaio1. ensaio2. parceira1.; do echo "127.0.0.1 $name$base" | sudo tee -a /etc/hosts > /dev/null; done
sudo mkdir -p /etc/letsencrypt/live/sipat-online
openssl req -x509 -newkey rsa:2048 -nodes -days 3 -subj /CN=ensaio -addext "subjectAltName=DNS:$base,DNS:*.$base" \
  -keyout /tmp/privkey.pem -out /tmp/fullchain.pem 2> /dev/null
sudo cp /tmp/privkey.pem /tmp/fullchain.pem /etc/letsencrypt/live/sipat-online/
sudo cp /tmp/fullchain.pem /usr/local/share/ca-certificates/ensaio.crt && sudo update-ca-certificates > /dev/null 2>&1
senha() { echo "Ensaio$(openssl rand -hex 9)a1"; }
r2="$(openssl rand -hex 16)"
(umask 077; cat > /tmp/ensaio.env <<ENV
BASE=$base
DEPLOY_HOST=127.0.0.1
DEPLOY_USER=$USER
DEPLOY_APP_PATH=/opt/sipat-online/app
DEPLOY_SSH_KEY_FILE=$HOME/.ssh/ensaio
DEPLOY_KNOWN_HOSTS_FILE=$HOME/.ssh/ensaio_hosts
TENANT_BASE_DOMAIN=$base
PLATFORM_HOST=ops.$base
SITE_HOST=$base
POSTGRES_PASSWORD=$(openssl rand -hex 16)
PLATFORM_OPERATOR_LOGIN_IDENTIFIER=operacao.ensaio
PLATFORM_OPERATOR_DISPLAY_NAME=Operacao
PLATFORM_OPERATOR_PASSWORD=$(senha)
PLATFORM_OPERATOR_2_LOGIN_IDENTIFIER=segunda.operacao
PLATFORM_OPERATOR_2_DISPLAY_NAME=Segunda
PLATFORM_OPERATOR_2_PASSWORD=$(senha)
PESSOAS_SENHA=$(senha)
DEPLOY_ENVIRONMENT=production
ALLOW_UNSIGNED_IMAGES=true
CERTIFICATE_MODE=manual
VIDEO_STORAGE_PROVIDER=R2
R2_SERVICE_URL=http://172.28.0.1:9000
R2_VIDEO_BUCKET=sipat-videos
R2_ACCESS_KEY_ID=ensaio
R2_SECRET_ACCESS_KEY=$r2
R2_DIRECT_UPLOAD=true
R2_BACKUP_BUCKET=sipat-backup
VIDEO_COPY=true
VIDEO_COPY_MIN_FREE_GB=1
CAPTIONS_CLOUDFLARE_ACCOUNT_ID=$(openssl rand -hex 16)
CAPTIONS_CLOUDFLARE_API_TOKEN=ensaio$(openssl rand -hex 17)
QUOTE_MAIL_HOST=mail.invalid
QUOTE_MAIL_USER=ensaio@example.com
QUOTE_MAIL_PASSWORD=$(openssl rand -hex 8)
QUOTE_MAIL_FROM=ensaio@example.com
QUOTE_MAIL_TO=ensaio@example.com
PAYMENT_VAULT_KEY=$(openssl rand -base64 32)
ASPIRE_DASHBOARD=true
ASPIRE_BROWSER_TOKEN=$(openssl rand -hex 16)
NODE_EXTRA_CA_CERTS=/tmp/fullchain.pem
ENV
)
docker run -d --name r2 --restart unless-stopped --network host -e MINIO_ROOT_USER=ensaio -e MINIO_ROOT_PASSWORD="$r2" \
  cgr.dev/chainguard/minio@sha256:634c989a2f1029162fc2676c263caa181213b9410449968532f750a6fb77532d server /data > /dev/null
for i in $(seq 1 30); do curl -fs http://127.0.0.1:9000/minio/health/ready > /dev/null && break; sleep 1; done
for bucket in sipat-videos sipat-backup; do
  AWS_ACCESS_KEY_ID=ensaio AWS_SECRET_ACCESS_KEY="$r2" AWS_DEFAULT_REGION=us-east-1 aws --endpoint-url http://127.0.0.1:9000 s3 mb "s3://$bucket"
done
git worktree add -q --detach /tmp/antes origin/main
echo "no ar: $(git -C /tmp/antes log -1 --format='%h %s'); nova: $(git log -1 --format='%h %s' HEAD~1)"
docker compose version; free -g | sed -n 2p; df -h / | tail -1
