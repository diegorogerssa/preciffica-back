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
- **Deploy (`.github/workflows/deploy.yml`)**: Ao fazer merge na `release`, envia os arquivos via `rsync` para `/opt/preciffica-back` na VM Azure e sobe os containers (`app`, `caddy`, `datadog-agent`) com `docker compose up -d --build`.
- **Secrets necessários no GitHub**: `VM_HOST`, `VM_USER`, `VM_SSH_KEY`, `DD_API_KEY`, `DD_SITE`.
