# Preciffica (`preciffica-back`) — Regras do Projeto

## Objetivo do Produto
O **Preciffica** é uma aplicação web para substituir e simplificar planilhas de precificação de receitas/produtos e fluxo de caixa, oferecendo gestão comercial prática (insumos, receitas, pedidos, clientes e dashboard financeiro). Sempre se referir ao produto para o usuário final como **Preciffica**.

## Stack & Arquitetura

### Backend (.NET 9.0)
Solução `Preciffica.sln` organizada em camadas:
- **`Domain`**: Entidades, enums, contratos, interfaces de repositório, `Result` pattern (`Domain/Results`) e serviços de domínio (ex.: `RecipePricingCalculation`).
- **`Application`**: Casos de uso / Handlers organizados por módulo (`Products`, `Recipes`, `Orders`, `Clients`, `Dashboard`, `Settings`) e serviços de aplicação.
- **`Infrastructure`**: Persistência com Entity Framework Core e SQLite (`Microsoft.EntityFrameworkCore.Sqlite`), utilizando banco em arquivo local (ex.: `preciffica.db`).
- **`App`**: API Web ASP.NET Core (`Controllers/`, `Program.cs`, `Dockerfile`).

## Especificações e Mudanças Planejadas
Consultar [docs/specs.md](docs/specs.md) para as decisões técnicas e alterações pendentes de implementação (como migração para SQLite e remoção do MediatR).

## Diretrizes de Desenvolvimento
1. **Manter separação de camadas**: Regras de negócio puras ficam no `Domain`; orquestração e casos de uso no `Application`; acesso a dados no `Infrastructure`; endpoints finos no `App`.
2. **Padrão de retorno**: Utilizar o `Result` pattern do `Domain/Results` nos handlers da camada `Application`.
3. **Consistência de Contratos**: Manter contratos de entrada/saída da API claros e bem tipados.
4. **Foco em praticidade**: Priorizar fluxos simples e diretos para o usuário final (evitar formulários ou etapas desnecessárias).
5. **Idioma**: Código, nomes de classes, métodos e propriedades em **inglês**; textos de interface (UI) e comunicação com o usuário em **português (PT-BR)**.
6. **Testes Unitários**: Toda funcionalidade já existente ou nova deve possuir testes unitários cobrindo regras de negócio, fluxos principais e cenários de falha/erro.

## Fluxo de Trabalho Git
1. **Branches Principais**: O repositório utiliza `main`, `develop` e `release`.
2. **Início de Nova Task**:
   - Estar na branch `develop` atualizada com o remoto.
   - **Sempre perguntar ao usuário** se deve criar uma nova branch (`feat/...`, `fix/...`, `refactor/...`, `docs/...`) a partir da `develop` antes de começar.
3. **Commits**: Utilizar mensagens claras no padrão **Conventional Commits** (ex.: `feat: ...`, `fix: ...`, `docs: ...`, `test: ...`, `refactor: ...`).
4. **Arquivos Ignorados**: Nunca commitar arquivos sensíveis ou gerados localmente (`.env`, `*.db`, `bin/`, `obj/`).
5. **Finalização e Pull Request**:
   - Garantir que o código compila e que os testes unitários passam.
   - Garantir que a branch está atualizada com o remoto.
   - Executar `git add`, `git commit`, `git push` e **criar um Pull Request** detalhando na descrição tudo que foi feito, para revisão manual do usuário.
