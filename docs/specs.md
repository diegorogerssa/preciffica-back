# Especificações e Mudanças Planejadas — Preciffica (`preciffica-back`)

Este documento centraliza as decisões técnicas e alterações planejadas para simplificar o projeto antes/durante a implementação.

## 1. Banco de Dados: Migrar de PostgreSQL para SQLite
- **Objetivo**: Eliminar a necessidade de servidor/Docker para uso individual.
- **Ação**:
  - Substituir `Npgsql.EntityFrameworkCore.PostgreSQL` por `Microsoft.EntityFrameworkCore.Sqlite` na camada `Infrastructure`.
  - Configurar connection string para arquivo local (ex.: `Data Source=metrikahub.db`).
  - Remover migrations antigas (se existirem) e gerar nova migration inicial para SQLite.

## 2. Simplificação da Aplicação: Remover MediatR
- **Objetivo**: Reduzir boilerplate e indireção, deixando o código mais direto e fácil de manter.
- **Ação**:
  - Remover o pacote `MediatR` dos projetos `Domain` e `Application`.
  - Substituir Commands/Queries/Handlers mediados por serviços de aplicação ou handlers injetados diretamente nos Controllers da camada `App`.

## 3. Atualização de Runtime: Migrar para .NET 10
- **Objetivo**: Manter o backend na versão mais recente do .NET.
- **Ação**:
  - Atualizar o `TargetFramework` de `net9.0` para `net10.0` em todos os `.csproj` (`Domain`, `Application`, `Infrastructure`, `App`).
  - Atualizar os pacotes NuGet (`Microsoft.AspNetCore.OpenApi`, `Microsoft.EntityFrameworkCore.*`, etc.) para versões compatíveis com `.NET 10`.
  - Atualizar a imagem base no `App/Dockerfile` (se aplicável).

## 4. Observabilidade: Integração com Datadog
- **Objetivo**: Monitorar métricas, traces (APM) e logs do backend.
- **Ação Técnica**:
  - **Backend (.NET)**: Adicionar o **Datadog Agent** (no `compose.yaml` ou local) e configurar instrumentação automática (`Datadog.Trace`) via variáveis de ambiente (`DD_API_KEY`, `DD_SITE`, `DD_SERVICE`, `DD_ENV`).
- **O que depende do usuário (Tokens, Acessos e Passo a Passo)**:
  1. **Identificar o Site (`DD_SITE`)**: Verifique a URL do seu painel Datadog (ex.: `app.datadoghq.com` → `datadoghq.com`; `us5.datadoghq.com` → `us5.datadoghq.com`).
  2. **Gerar `DD_API_KEY` (Backend / Agent)**:
     - No painel do Datadog, vá em **Organization Settings** → **API Keys**.
     - Crie ou copie uma API Key e salve em um arquivo `.env` local (nunca commitar no Git).

## 5. Repositório: Verificar e Configurar `.gitignore`
- **Objetivo**: Garantir que nenhum arquivo sensível ou desnecessário seja versionado.
- **Ação**:
  - Verificar se existe `.gitignore` na raiz do repositório (`preciffica-back/`).
  - Se não existir, criar e incluir: `.env`, `*.db`, `*.sqlite`, `bin/`, `obj/`, pastas de IDE (`.vs/`, `.idea/`), logs e arquivos temporários.
