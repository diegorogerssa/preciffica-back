# Especificações e Mudanças Planejadas — Preciffica (`preciffica-back`)

Este documento centraliza o histórico de decisões técnicas já concluídas e as melhorias planejadas no backend para dar suporte completo à usabilidade, integridade de dados e contratos reais consumidos pelo frontend.

> **Ordem de execução definida**: `1. Receitas` → `2. Ingredientes` → `3. Pedidos` → `4. Clientes` → `5. Dashboard` *(+ validações e padronização de API)*.

---

## Melhorias de Usabilidade, Contratos e Integridade (Backlog)

### 1. Receitas (`RecipesController`, `CreateRecipeHandler`, `UpdateRecipeHandler`, `RecipeRepository`)

#### 1.1. [x] Suporte completo à edição de receitas (`PUT /api/recipes/{id}`) (Concluído)
- **Problema atual**: `UpdateRecipeCommand`, `UpdateRecipeHandler` e `RecipeRepository.UpdateRecipe` atualizam apenas `Name` e `Cost`.
- **Ação**:
  - Expandir `UpdateRecipeCommand` para receber todos os campos da receita: `Name`, `Cost`, `FinalPrice`, `SuggestedPrice`, `SuggestedPlatformPrice`, `ImageUrl`, `FinalWeight`, `Description` (opcional), `FixedCostsPercentage`, `VariableCostsPercentage`, `CardFeePercentage`, `PlatformFeePercentage` e `Ingredients` (`List<RecipeIngredientInput>`).
  - Atualizar `RecipeRepository.UpdateRecipe` para sincronizar a coleção `RecipeProducts` (adicionar novos, atualizar quantidades e remover ingredientes retirados) dentro de uma transação/SaveChanges consistente.
  - Criar endpoint `GET /api/recipes/{id}` para consulta detalhada individual.

#### 1.2. [x] Persistir todos os campos da Ficha Técnica e regra de precificação (Concluído)
- **Problema atual**: A entidade `Recipe` já possui `FixedCostsPercentage`, `VariableCostsPercentage`, `CardFeePercentage`, `PlatformFeePercentage`, `SuggestedPrice` e `FinalPrice`, mas `CreateRecipeCommand`/`CreateRecipeHandler` não populam os percentuais nem o preço sugerido, e `RecipeDto` não retorna esses campos. Além disso, faltam `FinalWeight` (peso final em gramas) e `Description` (descrição opcional para cardápio).
- **Definições de negócio**:
  - **Cálculo por margem sobre o preço de venda**: `custoComImpostos / (1 - lucroTotal% - taxas%)`, usando `GlobalSettings` (`CompanyProfitPercentage + SalaryProfitPercentage`).
  - **Dois preços sugeridos**: calcular e retornar `SuggestedPrice` (**Venda Direta**, com custos + margem + cartão) e `SuggestedPlatformPrice` (**Plataforma/iFood**, incluindo também `PlatformFeePercentage`).
  - **Modo de atualização de custo ao mudar preço de ingrediente**: persistir preferência configurável pelo usuário (ex.: `AutoRecalculateRecipeCost` em `GlobalSettings`) para alternar entre:
    1. Recalcular automaticamente `Cost` e preços sugeridos das receitas afetadas (preservando `FinalPrice` manual); ou
    2. Manter `Cost` congelado e retornar flag `HasOutdatedIngredientCost` no `RecipeDto` comparando `Recipe.Cost` com o custo atual dos ingredientes.
- **Ação**:
  - Adicionar `FinalWeight` (`decimal`) e `Description` (`string?`, opcional) à entidade `Recipe` + `AutoRecalculateRecipeCost` (`bool`) em `GlobalSettings` + gerar migration EF Core.
  - Atualizar `CreateRecipeCommand`, `CreateRecipeHandler`, `RecipeDto` e `RecipeRepository.GetAllRecipes` para persistir e retornar todos os campos.

#### 1.3. [x] Validação no upload de imagens (`POST /api/recipes/upload-image`) (Concluído)
- **Ação**: Validar extensão/content-type permitido (`image/jpeg`, `image/png`, `image/webp`) e tamanho máximo do arquivo (ex.: 5 MB) antes de enviar ao Cloudinary.

---

### 2. Ingredientes / Produtos (`ProductsController`, `ProductRepository`, `PriceHistory`)

#### 2.1. [x] Persistir o campo `Unit` (unidade de medida) (Concluído)
- **Problema atual**: `Product.Unit` existe na entidade com default `"g"`, mas `CreateProductCommand`, `UpdateProductCommand`, `CreateProductHandler`, `UpdateProductHandler` e `ProductRepository.UpdateProduct` não recebem nem atualizam `Unit`.
- **Ação**: Incluir `Unit` nos commands, handlers e no `UpdateProduct`, validando os valores permitidos (`g`, `kg`, `ml`, `l`, `un`).

#### 2.2. [x] Histórico real de preços e compras (Concluído)
- **Problema atual**: A entidade `PriceHistory` já existe no domínio, mas não há endpoints nem registro automático quando o preço de um ingrediente é atualizado.
- **Ação**:
  - Expor `GET /api/products/{id}/price-history` retornando a lista ordenada por `PurchaseDate`.
  - Expor `POST /api/products/{id}/purchases` (ou registrar automaticamente no `PUT /api/products/{id}` quando preço/fornecedor mudar) salvando `Price`, `Supplier` e `PurchaseDate` em `PriceHistory` e atualizando o preço atual do `Product`.
  - Avaliar/recalcular o impacto no custo das receitas que utilizam o ingrediente atualizado (ou expor quais receitas foram impactadas).

#### 2.3. [x] Proteção contra exclusão de ingrediente em uso (Concluído)
- **Ação**: Antes de excluir um `Product`, verificar se existe vínculo em `RecipeProducts` e retornar erro de negócio claro em português (ex.: *"Não é possível excluir este ingrediente pois ele está vinculado a uma ou mais receitas."*).

---

### 3. Pedidos (`OrdersController`, `CreateOrderHandler`, `UpdateOrderHandler`, `OrderRepository`)

#### 3.1. [x] Suporte a múltiplos itens por pedido e cálculo financeiro real (Concluído)
- **Problema atual**:
  - `Order` aceita apenas um único `RecipeId` (sem quantidade e sem suporte a carrinho com múltiplos itens).
  - `CreateOrderHandler` grava valores **mockados** em `Order.Price` (`CompanyProfit = 10`, `ProfitSalary = 5`, `TaxExpenses = 2`, `ValueCardFee = 1`, `ValuePlatformFeeId = 1`).
- **Ação**:
  - Modelar entidade `OrderItem` (`OrderId`, `RecipeId`, `Quantity`, `UnitPrice`, `UnitCost`) + migration, substituindo ou evoluindo o vínculo único `RecipeId`.
  - Receber em `CreateOrderCommand`: lista de itens (`recipeId`, `quantity`), `saleType` (`direct` / `platform`), `deliveryFee` e `date`.
  - Calcular `TotalValue`, taxas (`CardFee`, `PlatformFeeAmount`), `NetProfit`, `CompanyProfit` e `SalaryProfit` no backend com base nos preços reais das receitas e nas `GlobalSettings`.

#### 3.2. [x] Gestão de status, detalhes e filtros de pedidos (Concluído)
- **Problema atual**: `UpdateOrderCommand` e `OrderRepository.UpdateOrder` não permitem alterar `Status`, e não há endpoint `GET /api/orders/{id}` nem filtros.
- **Definições de negócio**:
  - **Status suportados (`StatusOrderEnum`)**: `Pendente`, `Em Preparo`, `Concluído` e `Cancelado`.
  - **Taxa de Entrega (`DeliveryFee`)**: deve compor o **Faturamento Total** do pedido e do Dashboard.
  - **Edição/Exclusão livre**: permitir editar (`PUT /api/orders/{id}`) e excluir (`DELETE /api/orders/{id}`) pedidos independentemente do status atual (inclusive `Concluído`).
- **Ação**:
  - Garantir `StatusOrderEnum` com os 4 status (`Pending`, `InPreparation`, `Completed`, `Cancelled`) e permitir atualização via `PATCH /api/orders/{id}/status` ou `PUT /api/orders/{id}`.
  - Persistir `DeliveryFee` na entidade `Order` (+ migration) e incluí-la no cálculo de `TotalValue` e no `TotalRevenue` do Dashboard (desconsiderando pedidos com status `Cancelled`).
  - Expor `GET /api/orders/{id}` com detalhamento completo dos itens, valores e cliente.
  - Adicionar filtros opcionais em `GET /api/orders` (`status`, `clientId`, `startDate`, `endDate`).

---

### 4. Clientes (`ClientsController`, `ClientRepository`, `CreateClientHandler`, `UpdateClientHandler`)

#### 4.1. [x] Persistência real de E-mail, Telefone, Localização e Data de Cadastro (Concluído)
- **Problema atual**:
  - `CreateClientHandler` só salva `Name` (descarta `Email`, `Phone` e `Location`).
  - `UpdateClientHandler` salva `Email` dentro de `Nickname` e ignora `Phone` e `Location`.
  - `ClientRepository.GetAllClients` retorna `Email` copiando `Address.Phone` (ou `"email@example.com"` fixo) e `RegistrationYear = 2024` hardcoded.
- **Ação**:
  - Garantir campos dedicados para `Email`, `Phone`, `Location` e `CreatedAt` na entidade de cliente/usuário (ou mapeamento consistente com `Address`) + migration.
  - Corrigir `CreateClientHandler`, `UpdateClientHandler` e `ClientRepository` para persistir e retornar os dados reais.
  - Permitir que `Email` e `Location` sejam opcionais.

#### 4.2. [x] Histórico de pedidos por cliente e proteção na exclusão (Concluído)
- **Ação**:
  - Criar endpoint `GET /api/clients/{id}/orders` (ou reutilizar `GET /api/orders?clientId={id}`) para alimentar o botão "Ver Histórico" no frontend.
  - Validar em `DeleteClient` se o cliente possui pedidos vinculados, retornando mensagem amigável em vez de erro de banco.

---

### 5. Dashboard (`DashboardController`, `OrderRepository`)

#### 5.1. [x] Corrigir métricas, contratos e filtros por período (Concluído)
- **Problema atual**:
  - `GetDashboardMetrics` calcula `TotalRevenue` e `NetProfit` a partir de valores mockados de `Order.Price`, e calcula `StockAlertsCount` usando `PackageQuantity < 5` (que é tamanho da embalagem, não saldo de estoque).
  - Contratos de `FinancialPerformance` (`Day`, `Revenue`, `Cost`) e `TopSellingProduct` (`Name`, `Quantity`) divergem das interfaces do frontend (`month`/`revenue`/`expenses`/`profit` e `revenue`).
- **Definição de negócio**: Controle de estoque será omitido por hora — remover `StockAlertsCount` do resumo do Dashboard.
- **Ação**:
  - Alinhar os DTOs de `FinancialPerformance` e `TopSellingProduct` com o frontend (incluindo `Profit` e `Revenue` por produto).
  - Corrigir o cálculo de `TotalRevenue`, `NetProfit` e `MarginPercentage` usando os valores reais dos pedidos.
  - Suportar parâmetro de período nos endpoints do dashboard (ex.: `?days=7` ou `?startDate=...&endDate=...`).
  - Remover `StockAlertsCount` de `DashboardMetrics` e `GetDashboardMetrics`.

---

### 6. Qualidade de API, Validações e Padronização (Concluído)
- [x] Padronizar todas as mensagens de erro retornadas pela API em **português** (atualmente mistura `"Recipe not found"`, `"Client not found"`, `"Product not found"` com `"Nenhum arquivo enviado."`).
- [x] Adicionar validação de entrada nos Commands (campos obrigatórios, valores negativos, percentuais fora de 0–100) retornando `400 Bad Request` com mensagens claras.
- [x] Adicionar endpoints `GET /{id}` nos controllers que hoje possuem apenas listagem (`Products`, `Recipes`, `Orders`, `Clients`).

---

## Histórico de Especificações Concluídas

- [x] **1. Banco de Dados: Migrar de PostgreSQL para SQLite** (Concluído no PR #1) — Substituído `Npgsql` por `Microsoft.EntityFrameworkCore.Sqlite` com `preciffica.db`.
- [x] **2. Simplificação da Aplicação: Remover MediatR** (Concluído) — Handlers injetados diretamente nos Controllers da camada `App`.
- [x] **3. Atualização de Runtime: Migrar para .NET 10** (Concluído) — Todos os projetos atualizados para `net10.0`.
- [x] **4. Observabilidade: Integração com Datadog** (Concluído) — Instrumentação via `Datadog.Trace` e Datadog Agent (`DD_API_KEY`, `DD_SITE`, `DD_SERVICE`, `DD_ENV`).
- [x] **5. Repositório: Verificar e Configurar `.gitignore`** (Concluído) — Proteção de `.env`, `*.db`, `bin/`, `obj/` e pastas de IDE.
- [x] **6. Padronização de Nomes: Renomear `MetrikaHub` para `Preciffica`** (Concluído) — Solution, banco de dados e documentação atualizados.
