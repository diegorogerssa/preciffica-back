# Preciffica — Backend (`preciffica-back`)

API REST do **Preciffica**, desenvolvida em **.NET 10** com **SQLite**, para gestão comercial, precificação de receitas/produtos, pedidos, clientes e métricas financeiras.

---

## Stack Tecnológica
- **Runtime**: .NET 10 (`net10.0`) / ASP.NET Core Web API
- **Banco de Dados**: SQLite (`Microsoft.EntityFrameworkCore.Sqlite`) com migrations automáticas no startup
- **Infraestrutura**: Docker, Docker Compose, Caddy (proxy reverso) e Datadog Agent (APM/Logs)
- **CI/CD**: GitHub Actions (`ci.yml` para PRs e `deploy.yml` para deploy na VM Azure via `rsync` + SSH)

---

## Arquitetura (`Preciffica.sln`)
- **`Domain`**: Entidades, enums, contratos, interfaces de repositório, `ResultsData<T>` (`Domain/Results`) e modelos de cálculo de precificação.
- **`Application`**: Handlers de casos de uso organizados por módulo (`Products`, `Recipes`, `Orders`, `Clients`, `Dashboard`, `Settings`) e serviços de aplicação (`RecipePricingService`), injetados diretamente via DI.
- **`Infrastructure`**: `DataContext` (EF Core + SQLite), mapeamentos, migrations (`Infrastructure/Data/Migrations`) e repositórios.
- **`App`**: API Web (`Controllers/`, `Program.cs`, `Dockerfile`, `appsettings.json`).

---

## Padrão de Resposta da API
Todos os endpoints retornam o envelope JSON `ResultsData<T>` (via `BaseApiController`):

```json
{
  "isSuccess": true,
  "message": "",
  "data": {}
}
```
- **Sucesso**: HTTP `200 OK` com `isSuccess: true` e os dados em `data`.
- **Erro**: HTTP `400 Bad Request` com `isSuccess: false`, descrição em `message` e `data: null`.

---

## Endpoints Disponíveis

| Módulo | Método | Rota | Descrição |
|---|---|---|---|
| **Dashboard** | `GET` | `/api/dashboard/summary` | Resumo geral de métricas |
| | `GET` | `/api/dashboard/financial` | Desempenho financeiro |
| | `GET` | `/api/dashboard/top-products` | Produtos mais vendidos |
| **Products** | `GET` | `/api/products` | Lista produtos/insumos |
| | `POST` | `/api/products` | Cria produto/insumo |
| | `PUT` | `/api/products/{id}` | Atualiza produto/insumo |
| | `DELETE` | `/api/products/{id}` | Remove produto/insumo |
| **Recipes** | `GET` | `/api/recipes` | Lista receitas |
| | `POST` | `/api/recipes` | Cria receita |
| | `PUT` | `/api/recipes/{id}` | Atualiza receita |
| | `DELETE` | `/api/recipes/{id}` | Remove receita |
| | `POST` | `/api/recipes/calculate-pricing` | Calcula custo e preço sugerido |
| **Orders** | `GET` | `/api/orders` | Lista pedidos |
| | `POST` | `/api/orders` | Cria pedido |
| | `PUT` | `/api/orders/{id}` | Atualiza pedido |
| | `DELETE` | `/api/orders/{id}` | Remove pedido |
| **Clients** | `GET` | `/api/clients` | Lista clientes |
| | `POST` | `/api/clients` | Cadastra cliente |
| | `PUT` | `/api/clients/{id}` | Atualiza cliente |
| | `DELETE` | `/api/clients/{id}` | Remove cliente |
| **Settings** | `GET` | `/api/settings` | Obtém configurações globais |
| | `PUT` | `/api/settings` | Atualiza configurações globais |
| **Health** | `GET` | `/health` | Verifica disponibilidade da API e conexão com o SQLite |

---

## Como Rodar Localmente

```bash
dotnet restore Preciffica.sln
dotnet build Preciffica.sln
dotnet run --project App/App.csproj
```

As migrations do SQLite são aplicadas automaticamente ao iniciar a aplicação.

---

## Fluxo Git e Deploy
- **Branches principais**: `main`, `develop`, `release`.
- **CI (`.github/workflows/ci.yml`)**: Roda `restore`, `build` e `test` em todo Pull Request.
- **Deploy (`.github/workflows/deploy.yml`)**: Ao fazer merge na `main`, gera um snapshot consistente pré-deploy em `/opt/preciffica-back/backups` (mantendo os últimos 10), sincroniza os arquivos via `rsync` para `/opt/preciffica-back` na VM Azure, sobe os containers (`app`, `litestream`, `caddy`, `datadog-agent`) com `docker compose up -d --build` e valida `GET /health`.
- **Secrets necessários no GitHub**: `VM_HOST`, `VM_USER`, `VM_SSH_KEY`, `DD_API_KEY`, `DD_SITE`, `JWT_SECRET`, `CORS_ORIGINS`, `CLOUDINARY_CLOUD_NAME`, `CLOUDINARY_API_KEY`, `CLOUDINARY_API_SECRET`, `BREVO_API_KEY`, `EMAIL_FROM`, `FRONTEND_URL`, `LITESTREAM_ACCESS_KEY_ID`, `LITESTREAM_SECRET_ACCESS_KEY`, `LITESTREAM_BUCKET`, `LITESTREAM_ENDPOINT`, `LITESTREAM_REGION`.

---

## Backup Automático (Litestream + Backblaze B2) e Rollback Manual

O banco SQLite (`/opt/preciffica-back/data/preciffica.db`) opera em modo **WAL** (`PRAGMA journal_mode=WAL;`) e conta com duas camadas de proteção:

1. **Replicação contínua para Backblaze B2 (`litestream.yml` + sidecar `litestream`)**:
   - Sincroniza alterações do WAL a cada `10s` e snapshots a cada `24h` (retenção de `168h` / 7 dias).
   - No bucket privado do Backblaze B2, mantenha **Lifecycle Settings** em **"Keep only the last version of the file"**.
   - Os 5 secrets necessários no GitHub Actions são:
     - `LITESTREAM_ACCESS_KEY_ID` (`keyID` da Application Key restrita ao bucket)
     - `LITESTREAM_SECRET_ACCESS_KEY` (`applicationKey`)
     - `LITESTREAM_BUCKET` (nome do bucket privado)
     - `LITESTREAM_ENDPOINT` (hostname S3 do bucket, ex.: `s3.us-west-004.backblazeb2.com`)
     - `LITESTREAM_REGION` (região extraída do endpoint, ex.: `us-west-004`)
   - Em desenvolvimento local sem credenciais `LITESTREAM_*`, o container entra em espera sem quebrar a subida da API.
2. **Snapshots consistentes pré-deploy**:
   - Antes de cada deploy na `main`, o workflow cria um backup online consistente (`sqlite3 .backup`) em `/opt/preciffica-back/backups/pre-deploy-YYYYMMDD-HHMMSS.db` (mantendo os últimos 10).

### Como acionar o Rollback Manual pelo GitHub
1. No GitHub, acesse **Actions -> Rollback Preciffica Database & App -> Run workflow**.
2. Escolha `backup_source`:
   - `latest-pre-deploy`: restaura o último snapshot criado antes de um deploy.
   - `specific-pre-deploy`: informe o nome do arquivo em `backup_filename` (ex.: `pre-deploy-20261205-215000.db`).
   - `b2`: restaura do Backblaze B2 via Litestream (opcionalmente informe `b2_timestamp` em UTC ISO-8601, ex.: `2026-12-05T21:30:00Z`, para Point-in-Time Recovery).
3. Opcionalmente informe `git_ref` (commit, tag ou branch) para voltar o código junto com o banco.
4. Digite `ROLLBACK` no campo `confirm` e execute. O workflow cria antes um backup de segurança `pre-rollback-*.db`, para `app` e `litestream`, restaura o banco com permissões `1654:1654`, sobe os containers e valida `GET /health`.

### Como testar restore localmente
```bash
docker run --rm \
  -e LITESTREAM_ACCESS_KEY_ID="<keyID>" \
  -e LITESTREAM_SECRET_ACCESS_KEY="<applicationKey>" \
  -e LITESTREAM_BUCKET="<bucket>" \
  -e LITESTREAM_ENDPOINT="s3.us-west-004.backblazeb2.com" \
  -e LITESTREAM_REGION="us-west-004" \
  -v "$(pwd)/litestream.yml:/etc/litestream.yml:ro" \
  -v "$(pwd)/tmp-restore:/restore" \
  litestream/litestream:0.5 \
  restore -config /etc/litestream.yml -o /restore/preciffica-restored.db /data/preciffica.db
```
