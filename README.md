# SIPAT Online

Plataforma EAD para apoiar empresas na realização da **Semana Interna de Prevenção de Acidentes do Trabalho (SIPAT)**. Participantes acompanham conteúdos e progresso; equipes administrativas gerenciam empresas, cursos e atividades.

[![CI](https://github.com/healthfy-app/sipat-online/actions/workflows/ci.yml/badge.svg)](https://github.com/healthfy-app/sipat-online/actions/workflows/ci.yml)

> Projeto em desenvolvimento. A hospedagem de vídeo para produção e os critérios oficiais de participação ainda precisam ser definidos. A demonstração local não comprova participação oficial.

## O que já existe

- Portal por empresa com identidade visual própria.
- Níveis: operação, administrador da empresa, coordenador (por unidade) e colaborador, que são todos. Dados isolados por empresa e, para o coordenador, por unidade.
- Catálogo de cursos, editor de conteúdo, gamificação opcional e progresso de aprendizagem.
- API .NET, frontend React/TypeScript e persistência PostgreSQL.

## Tecnologias

| Camada | Stack |
| --- | --- |
| API e domínio | .NET 10, C# 14, ASP.NET Core |
| Web | React, TypeScript, Vite |
| Dados | PostgreSQL, Entity Framework Core |
| Testes | xUnit, Vitest, Testing Library e Testcontainers |
| Execução | Docker Compose; Azure VM + Terraform para implantação de referência |

A solução é um monólito modular: `src/Modules` contém os módulos de negócio; `src/Api`, `src/Infrastructure` e `src/Web` hospedam as camadas de execução. Os testes ficam em `tests/`.

## Rodar localmente

Requisitos: Docker Desktop com o engine ativo. Na raiz do repositório, execute:

```powershell
.\docker-local.ps1 up
```

Abra `https://ops.localhost:5188`. Na primeira execução, o script prepara o banco, as imagens e as credenciais de desenvolvimento. Os acessos locais são gravados em `.docker-local-credentials.txt`, arquivo privado e ignorado pelo Git. O navegador pode solicitar confirmação do certificado HTTPS local.

Para reconstruir após alterações:

```powershell
.\docker-local.ps1 up -Build
```

### Painel de logs, requisições e métricas

Junto com a aplicação sobe o **Aspire Dashboard**. Abra `http://localhost:18888` (sem login):

- **Traces**: cada requisição, do middleware ao endpoint e às consultas SQL (e às chamadas ao R2). Filtre por `sipat.tenant.id` (empresa) ou `enduser.id` (usuário).
- **Structured logs**: os logs da API, pesquisáveis; os erros do navegador aparecem como `Erro no navegador`.
- **Metrics**: tempo e quantidade de requisições (`http.server.request.duration`), memória, CPU e banco.

O painel guarda tudo só na memória (some ao reiniciar) e roda sem autenticação, por isso escuta apenas em `127.0.0.1`: é só para desenvolvimento. Para desligar, coloque `OTEL_EXPORTER_OTLP_ENDPOINT=` (vazio) no `.env.docker.local`. Uma API rodando com `dotnet run` também aparece nele se você definir `OTEL_EXPORTER_OTLP_ENDPOINT=http://localhost:18889`. Em produção vem desligado; veja a seção 7 de [deploy/CLOUDFLARE-VM.md](deploy/CLOUDFLARE-VM.md).

Outros comandos úteis: `.\docker-local.ps1 status`, `logs` e `stop`. Para conhecer a apresentação ponta a ponta e os dados de demonstração, consulte [docs/MVP-DEMO.md](docs/MVP-DEMO.md).

## Desenvolver e validar

Com SDK .NET 10, Node.js 24 e Docker disponíveis:

```powershell
dotnet restore SipatOnline.slnx
dotnet format whitespace SipatOnline.slnx --verify-no-changes --no-restore
dotnet test SipatOnline.slnx
```

No frontend:

```powershell
Set-Location src\Web\SipatOnline.Web
npm ci
npm run lint
npm test
npm run build
```

`npm run lint` executa o type-check do TypeScript. O CI também constrói as imagens de produção da API e do portal. Testes PostgreSQL usam Testcontainers e precisam do Docker ativo.

## CI e implantação

O workflow [CI](.github/workflows/ci.yml) valida formatação, testes .NET, type-check/testes/build do frontend e imagens Docker em cada pull request para `dev` ou `main`.

A implantação de referência usa uma VM Azure de nó único, Terraform, DNS e Nginx. Veja [deploy/README.md](deploy/README.md) para provisionamento, configuração TLS, operação e limitações. O deploy prepara a VM e escreve nela o `deploy/.env.production` a partir do ambiente GitHub `production`. O mínimo para alcançá-la (a lista completa está em [deploy/PIPELINE-VM.md](deploy/PIPELINE-VM.md)):

| Tipo | Nome | Valor |
| --- | --- | --- |
| Variável | `DEPLOY_HOST` | Host ou IP da VM |
| Variável | `DEPLOY_USER` | Usuário SSH de implantação |
| Variável | `DEPLOY_APP_PATH` | Pasta absoluta do sistema na VM, por exemplo `/opt/sipat-online/app` |
| Secret | `DEPLOY_SSH_PRIVATE_KEY` | Chave privada autorizada na VM |
| Secret | `DEPLOY_SSH_KNOWN_HOSTS` | Chave pública/fingerprint SSH confiável da VM |

Todo merge na `main` dispara o workflow [Deploy production](.github/workflows/deploy-production.yml): ele monta e assina as imagens no GitHub, aplica as migrations e troca a versão na VM, que não tem clone do repositório nem compila nada. Os testes já rodaram no pull request; para repeti-los antes de subir, rode o workflow à mão com `run_tests`. A opção `rollback` volta para a versão anterior. A implantação não provisiona infraestrutura nem configura domínio por você.

## Segurança

Nunca versione `.env`, `deploy/.env.production`, credenciais locais, tokens, chaves privadas ou arquivos Terraform de estado. Use GitHub Secrets para a automação e User Secrets/variáveis de ambiente no desenvolvimento. Revise [deploy/README.md](deploy/README.md) e configure backups externos testados antes de armazenar dados reais.
