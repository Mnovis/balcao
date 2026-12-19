# Balcão

[![CI](https://github.com/Mnovis/balcao/actions/workflows/ci.yml/badge.svg)](https://github.com/Mnovis/balcao/actions/workflows/ci.yml)

SaaS multiempresa para pequenos negócios. Cada empresa (hamburgueria, academia, loja de material de construção, imobiliária) tem a sua conta, liga só os módulos que usa e vê só os próprios dados, mesmo com todas as empresas no mesmo banco.

Projeto de portfólio full stack com foco em C#/.NET.

**Status:** etapa 2 de 8 concluída (pedidos, orçamentos e estoque). Próximas etapas: equipe com papéis e convites, agenda, financeiro, relatórios, assinatura e demonstração no ar.

## O que já funciona

- Criar a conta da empresa: quem cria vira o Dono.
- Entrar com email e senha (JWT) e sair.
- Cadastrar, listar, editar e excluir clientes.
- **Módulos por empresa:** o Dono liga e desliga Pedidos e Estoque. O menu esconde o que está desligado, e a API recusa a chamada com 403.
- **Produtos:** preço, custo, unidade, SKU único na empresa e estoque mínimo. Produto não é apagado, é desativado.
- **Estoque:** entradas, saídas e ajustes. O saldo é a soma dos movimentos, com histórico e aviso de estoque baixo.
- **Pedidos e orçamentos:** itens com o preço do dia e status (recebido, em preparo, pronto, entregue, cancelado). O orçamento vira pedido com um clique.
- **Baixa automática:** o pedido baixa o estoque na hora, e o cancelamento devolve.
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
  - `Api.Balcao`: controllers, `Program.cs`, a leitura da empresa do token e o filtro `[ModuloAtivo]`.
  - `Api.Balcao.Application`: services, DTOs, JWT e hash de senha.
  - `Api.Balcao.Domain`: entidades com as regras de negócio, validações (FluentValidation) e contratos.
  - `Api.Balcao.Infrastructure`: EF Core, mapeamentos, migrations, repositórios e transação.
- **Banco:** PostgreSQL. Tabelas e colunas em maiúsculas (`PEDIDOS`, `TENANT_ID`), dinheiro em `numeric(12,2)`, quantidades em `numeric(12,3)` e datas em UTC (`timestamptz`).

## Como cada empresa vê só os próprios dados

1. No login, a API grava o id da empresa no JWT (claim `tenantId`).
2. Em cada chamada, a API lê esse valor do token. O front nunca envia a empresa, e os DTOs nem têm esse campo.
3. O `DataContext` aplica um **filtro global** (`HasQueryFilter`) em toda tabela de negócio: toda consulta ganha sozinha o "where da empresa logada".
4. Ao gravar, o `SaveChanges` preenche o `TenantId` com a empresa do token e impede que um registro troque de empresa.
5. Registro de outra empresa responde **404**, igual a um que não existe, para não revelar que o id existe.

### A prova

Os testes de integração sobem um PostgreSQL novo no Docker (Testcontainers) e a API inteira em memória (WebApplicationFactory):

| Teste | O que prova |
| --- | --- |
| `EmpresaANaoLeEditaNemApagaClientesDaEmpresaB` | A empresa A recebe 404 ao buscar, editar e apagar o cliente da B, e o cliente da B continua intacto |
| `TenantIdEnviadoPeloFrontEIgnorado` | Um `tenantId` mandado no corpo da requisição é ignorado: o cliente fica na empresa do token |
| `EmpresaANaoVeNemMudaPedidosDaEmpresaBNemUsaProdutosDela` | A empresa A não vê nem cancela pedidos da B, e não consegue vender um produto da B |
| `EmpresaANaoLancaNemLeMovimentosDaEmpresaB` | A empresa A não mexe no estoque da B |
| `TodaEntidadeComTenantIdTemFiltroGlobal` | Teste de unidade que falha se alguém criar uma tabela de negócio e esquecer o filtro |

Removendo o filtro de propósito, os testes de separação falham. Com ele, passam.

## Pedido e estoque gravam juntos, ou nada grava

Ao confirmar um pedido, a API grava o pedido e uma saída de estoque para cada produto, tudo numa **transação**. Se um produto não tiver saldo, a resposta é 409 e nada fica gravado, nem o pedido nem as saídas dos outros produtos.

Duas vendas ao mesmo tempo poderiam ler o mesmo saldo e vender a mesma última unidade. Para evitar isso, a API **trava a linha do produto** (`SELECT ... FOR UPDATE`) antes de ler o saldo: a segunda venda espera a primeira terminar. Os produtos são travados sempre na mesma ordem, para dois pedidos não ficarem um esperando o outro (deadlock). O cancelamento trava o pedido, para dois cliques em "cancelar" não devolverem o estoque duas vezes.

| Teste | O que prova |
| --- | --- |
| `SemEstoqueRetorna409ENadaEGravado` | Pedido com um item sem saldo: 409, e nem o pedido nem as saídas ficam gravados |
| `DuasVendasDaUltimaUnidadeAoMesmoTempo` | Duas vendas simultâneas da última unidade: uma 201 e uma 409, saldo 0 |
| `SaidasAoMesmoTempoNaoDeixamOSaldoNegativo` | Dez saídas simultâneas com saldo 5: cinco passam, cinco recebem 409 |
| `DoisCancelamentosAoMesmoTempoDevolvemOEstoqueUmaVezSo` | O estoque volta uma vez só |

Sem a transação e a trava, esses testes falham: o pedido sem estoque fica gravado, e até 8 de 10 saídas passam com saldo 5. Com elas, todos passam:

```
Aprovado!  – Com falha: 0, Aprovado: 87, Total: 87 - Api.Balcao.UnitTests.dll
Aprovado!  – Com falha: 0, Aprovado: 38, Total: 38 - Api.Balcao.IntegrationTests.dll
```

O GitHub Actions roda esses testes, o lint, os testes do front (Vitest) e o build do front em todo push e pull request.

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

Na primeira subida, com o banco vazio, a API cria as tabelas e quatro empresas de exemplo. Para recriar os exemplos do zero, `docker compose down -v` apaga o banco local (todos os dados dele) e o próximo `up` cria tudo de novo.

### Logins de exemplo (dados de teste)

Todos com a senha `Balcao@2026` (variável `SENHA_DOS_EXEMPLOS` do `.env`):

| Empresa | Segmento | Email | Módulos ligados | O que ver |
| --- | --- | --- | --- | --- |
| Tijolo | Hamburgueria | `dono@tijolo.test` | Pedidos e Estoque | Pedidos em andamento; as bebidas baixam do estoque a cada venda; água e blend com estoque baixo |
| Prumo Materiais de Construção | Material de construção | `dono@prumo.test` | Pedidos e Estoque | Um orçamento que virou venda, outro esperando o "Virar pedido" |
| Anilha | Academia | `dona@anilha.test` | Nenhum (usa Agenda e Financeiro, nas próximas etapas) | Menu só com clientes |
| Chave Certa Imóveis | Imobiliária | `dona@chavecerta.test` | Nenhum | Menu só com clientes |

Entre como Tijolo e como Anilha em janelas anônimas diferentes: cada uma vê só os próprios dados.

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
cd web; npm test                  # Vitest: total do pedido e regras de status na tela
```

## Decisões técnicas

- **Senha com PBKDF2 e salt** (`Rfc2898DeriveBytes.Pbkdf2`, SHA-512, 100 mil iterações), o mesmo esquema do ASP.NET Core Identity. Email inexistente e senha errada recebem a mesma resposta, no mesmo tempo.
- **Token em cookie `httpOnly`**, gravado pelo servidor do Next: um script malicioso na página não consegue roubar o token.
- **Filtro global do EF Core** no lugar de `where TenantId` em cada consulta: um endpoint novo não tem como esquecer a separação.
- **Módulo desligado bloqueado na API:** o filtro `[ModuloAtivo]` responde 403 antes de o controller rodar. Esconder o menu é só conforto; quem protege é a API. Produtos ficam liberados com Pedidos ou Estoque ligado, porque são o catálogo de venda das duas coisas.
- **Regras de negócio na entidade:** o `Pedido` calcula o total e recusa mudanças de status proibidas (avançar um pedido entregue, converter um orçamento cancelado), com testes de unidade sem banco.
- **Estoque como soma de movimentos:** o saldo nunca é editado direto. Cada número tem uma entrada, saída ou ajuste que explica de onde veio.
- **Preço do dia no item:** o item do pedido guarda o preço da venda. Mudar o preço do produto depois não altera pedidos antigos.
- **Dinheiro em `decimal`**, arredondado em centavos no item. No front, o total é calculado em números inteiros, porque em JavaScript `0,1 × 3` não dá `0,3`.
- **Validação com FluentValidation** no domínio, com mensagens em português.
- **Erro inesperado** registrado no log e devolvido como 500 sem detalhes da exceção.
- **Segredos fora do código:** `.env` e `appsettings.Development.json` ficam fora do Git. O repositório só tem modelos com valores falsos ou de teste.

## Stack

| Parte | Tecnologias |
| --- | --- |
| API | ASP.NET Core (.NET 10), EF Core, FluentValidation, JWT, Scalar (OpenAPI) |
| Banco | PostgreSQL 17 |
| Front | Next.js 16, React 19, TypeScript, Tailwind CSS, shadcn/ui, TanStack Query |
| Testes | xUnit, FluentAssertions, Bogus, WebApplicationFactory, Testcontainers, Vitest |
| Infra | Docker, docker compose, GitHub Actions |
