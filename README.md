# Balcão

[![CI](https://github.com/Mnovis/balcao/actions/workflows/ci.yml/badge.svg)](https://github.com/Mnovis/balcao/actions/workflows/ci.yml)

SaaS multiempresa para pequenos negócios. Cada empresa (hamburgueria, academia, loja de material de construção, imobiliária) tem a sua conta e vê só os próprios dados, mesmo com todas as empresas no mesmo banco.

Projeto de portfólio full stack com foco em C#/.NET.

**Status:** etapa 1 de 8 concluída (empresa, login e clientes). Próximas etapas: pedidos e estoque, equipe com papéis e convites, agenda, financeiro, relatórios, assinatura e demonstração no ar.

## O que já funciona

- Criar a conta da empresa: quem cria vira o Dono.
- Entrar com email e senha (JWT) e sair.
- Cadastrar, listar, editar e excluir clientes.
- Separação total entre empresas, provada por teste automático.
- Sistema inteiro no Docker com um comando, já com quatro empresas de exemplo.

## Arquitetura

```mermaid
flowchart LR
    navegador[Navegador] -->|cookie httpOnly| web[Next.js<br/>web/]
    web -->|"Authorization: Bearer JWT"| api[ASP.NET Core<br/>api/]
    api -->|EF Core<br/>filtro por TenantId| banco[(PostgreSQL)]
```

- **Front (`web/`):** Next.js (App Router) com TypeScript, Tailwind, shadcn/ui e TanStack Query. O JWT fica num cookie `httpOnly` gravado pelo servidor do Next, que repassa as chamadas para a API. O JavaScript da página nunca vê o token.
- **API (`api/`):** ASP.NET Core (.NET 10) em camadas:
  - `Api.Balcao`: controllers, `Program.cs` e a leitura da empresa do token.
  - `Api.Balcao.Application`: services, DTOs, JWT e hash de senha.
  - `Api.Balcao.Domain`: entidades, validações (FluentValidation) e contratos.
  - `Api.Balcao.Infrastructure`: EF Core, mapeamentos, migrations e repositórios.
- **Banco:** PostgreSQL. Tabelas e colunas em maiúsculas (`CLIENTES`, `TENANT_ID`), datas em UTC (`timestamptz`).

## Como cada empresa vê só os próprios dados

1. No login, a API grava o id da empresa no JWT (claim `tenantId`).
2. Em cada chamada, a API lê esse valor do token. O front nunca envia a empresa, e os DTOs nem têm esse campo.
3. O `DataContext` aplica um **filtro global** (`HasQueryFilter`) em toda tabela de negócio: toda consulta ganha sozinha o "where da empresa logada".
4. Ao gravar, o `SaveChanges` preenche o `TenantId` com a empresa do token e impede que um registro troque de empresa.
5. Cliente de outra empresa responde **404**, igual a um cliente que não existe, para não revelar que o id existe.

### A prova

Os testes de integração sobem um PostgreSQL novo no Docker (Testcontainers) e a API inteira em memória (WebApplicationFactory):

| Teste | O que prova |
| --- | --- |
| `EmpresaANaoLeEditaNemApagaClientesDaEmpresaB` | A empresa A recebe 404 ao buscar, editar e apagar o cliente da B, e o cliente da B continua intacto |
| `TenantIdEnviadoPeloFrontEIgnorado` | Um `tenantId` mandado no corpo da requisição é ignorado: o cliente fica na empresa do token |
| `ClientesSemLoginRetorna401` | Sem token, nada de clientes |
| `TodaEntidadeComTenantIdTemFiltroGlobal` | Teste de unidade que falha se alguém criar uma tabela de negócio e esquecer o filtro |

Removendo o filtro de propósito, os dois primeiros testes falham. Com ele, passam:

```
Aprovado!  – Com falha: 0, Aprovado: 44, Total: 44 - Api.Balcao.UnitTests.dll
Aprovado!  – Com falha: 0, Aprovado:  6, Total:  6 - Api.Balcao.IntegrationTests.dll
```

O GitHub Actions roda esses testes, o lint e o build do front em todo push e pull request.

## Como rodar

Pré-requisito: Docker Desktop.

```powershell
Copy-Item .env.example .env
docker compose up -d --build
```

| Serviço | Endereço |
| --- | --- |
| Front | http://localhost:3000 |
| API (documentação Scalar) | http://localhost:8080/scalar/v1 |
| Health check | http://localhost:8080/api/health |

Na primeira subida, a API cria as tabelas e quatro empresas de exemplo.

### Logins de exemplo (dados de teste)

Todos com a senha `Balcao@2026` (variável `SENHA_DOS_EXEMPLOS` do `.env`):

| Empresa | Segmento | Email |
| --- | --- | --- |
| Tijolo | Hamburgueria | `dono@tijolo.test` |
| Anilha | Academia | `dona@anilha.test` |
| Prumo Materiais de Construção | Material de construção | `dono@prumo.test` |
| Chave Certa Imóveis | Imobiliária | `dona@chavecerta.test` |

Entre como Tijolo e como Anilha em janelas anônimas diferentes: cada uma vê só os próprios clientes.

## Desenvolvimento

Pré-requisitos: .NET SDK 10 (com a ferramenta `dotnet-ef`), Node.js 24 e Docker Desktop.

```powershell
# Banco
docker compose up -d postgres

# API (http://localhost:5228/scalar/v1)
Copy-Item api/Api.Balcao/appsettings.Development.example.json api/Api.Balcao/appsettings.Development.json
dotnet ef database update -p api/Api.Balcao.Infrastructure -s api/Api.Balcao
dotnet run --project api/Api.Balcao --launch-profile http

# Front (http://localhost:3000)
cd web
Copy-Item .env.example .env.local
npm install
npm run dev
```

No `appsettings.Development.json`, troque a senha do banco pela do seu `.env` e a chave do JWT por um texto aleatório de pelo menos 32 caracteres. Esse arquivo fica fora do Git.

### Testes

```powershell
dotnet test api/Api.Balcao.slnx   # precisa do Docker aberto (Testcontainers)
```

## Decisões técnicas

- **Senha com PBKDF2 e salt** (`Rfc2898DeriveBytes.Pbkdf2`, SHA-512, 100 mil iterações), o mesmo esquema do ASP.NET Core Identity. Email inexistente e senha errada recebem a mesma resposta, no mesmo tempo.
- **Token em cookie `httpOnly`**, gravado pelo servidor do Next: um script malicioso na página não consegue roubar o token.
- **Filtro global do EF Core** no lugar de `where TenantId` em cada consulta: um endpoint novo não tem como esquecer a separação.
- **Validação com FluentValidation** no domínio, com mensagens em português.
- **Erro inesperado** registrado no log e devolvido como 500 sem detalhes da exceção.
- **Segredos fora do código:** `.env` e `appsettings.Development.json` ficam fora do Git. O repositório só tem modelos com valores falsos ou de teste.

## Stack

| Parte | Tecnologias |
| --- | --- |
| API | ASP.NET Core (.NET 10), EF Core, FluentValidation, JWT, Scalar (OpenAPI) |
| Banco | PostgreSQL 17 |
| Front | Next.js 16, React 19, TypeScript, Tailwind CSS, shadcn/ui, TanStack Query |
| Testes | xUnit, FluentAssertions, Bogus, WebApplicationFactory, Testcontainers |
| Infra | Docker, docker compose, GitHub Actions |
