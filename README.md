# Balcão

[![CI](https://github.com/Mnovis/balcao/actions/workflows/ci.yml/badge.svg)](https://github.com/Mnovis/balcao/actions/workflows/ci.yml)

SaaS multiempresa para pequenos negócios. Cada empresa (hamburgueria, academia, loja de material de construção, imobiliária) tem a sua conta, liga só os módulos que usa e vê só os próprios dados, mesmo com todas as empresas no mesmo banco.

Projeto de portfólio full stack com foco em C#/.NET.

**Status:** etapa 4 de 8 concluída (agenda). Próximas etapas: financeiro, relatórios, assinatura e demonstração no ar.

## O que já funciona

- Criar a conta da empresa: quem cria vira o Dono.
- Entrar com email e senha (JWT) e sair. Quem está em mais de uma empresa escolhe em qual entrar e troca pelo topo da tela.
- **Equipe com três papéis:** Dono, Gerente e Atendente. Cada papel vê um sistema diferente, e a API recusa (403) o que o papel não pode.
- **Convite por e-mail:** o Dono ou o Gerente convida pelo email; a pessoa abre o link, cria a senha (ou confirma a dela, se já tem conta) e já entra na empresa. O link vale uma vez e por 7 dias.
- **Remover da equipe:** quem sai perde o acesso na hora, mesmo com o login ainda aberto.
- **Esqueci minha senha:** link de uso único por e-mail, que vale 1 hora.
- **E-mails em segundo plano:** a API põe o envio numa fila e responde na hora; um worker separado manda. No computador, os e-mails caem no Mailpit, uma caixa de entrada falsa.
- **Aviso diário de estoque baixo:** toda manhã, às 7h de Brasília, o Dono recebe a lista de produtos no estoque mínimo ou abaixo dele.
- Cadastrar, listar, editar e excluir clientes.
- **Módulos por empresa:** o Dono liga e desliga Pedidos, Estoque e Agenda. O menu esconde o que está desligado, e a API recusa a chamada com 403.
- **Produtos e estoque:** preço, custo, SKU único na empresa e estoque mínimo. O saldo é a soma das entradas, saídas e ajustes.
- **Pedidos e orçamentos:** itens com o preço do dia e status. O pedido baixa o estoque na hora, e o cancelamento devolve.
- **Agenda:** horários por profissional, sala ou imóvel, numa grade da semana no horário de Brasília. Marcar, remarcar, concluir e cancelar. Nunca dois horários no mesmo recurso ao mesmo tempo.
- **Lembrete 24 horas antes:** o cliente recebe um e-mail com o dia, a hora e o recurso.
- Separação total entre empresas, provada por teste automático.
- Sistema inteiro no Docker com um comando, já com quatro empresas de exemplo, as suas equipes e as suas agendas.

## Arquitetura

```mermaid
flowchart LR
    navegador[Navegador] -->|cookie httpOnly| web[Next.js<br/>web/]
    web -->|"Authorization: Bearer JWT"| api[ASP.NET Core<br/>api/]
    api -->|EF Core<br/>filtro por TenantId| banco[(PostgreSQL)]
    api -->|põe a tarefa na fila| banco
    worker[Worker.Balcao<br/>Hangfire] -->|pega as tarefas| banco
    worker -->|SMTP| mailpit[Mailpit]
```

- **Front (`web/`):** Next.js (App Router) com TypeScript, Tailwind, shadcn/ui e TanStack Query. O JWT fica num cookie `httpOnly` gravado pelo servidor do Next, que repassa as chamadas para a API. O JavaScript da página nunca vê o token.
- **API (`api/`):** ASP.NET Core (.NET 10) em camadas:
  - `Api.Balcao`: controllers, `Program.cs`, as policies de papel, a leitura da empresa do token e o filtro `[ModuloAtivo]`.
  - `Api.Balcao.Application`: services, DTOs, JWT, hash de senha, tokens de link e as tarefas da fila.
  - `Api.Balcao.Domain`: entidades com as regras de negócio, validações (FluentValidation) e contratos.
  - `Api.Balcao.Infrastructure`: EF Core, mapeamentos, migrations, repositórios, transação e envio de e-mail (MailKit).
  - `Worker.Balcao`: roda as tarefas do Hangfire (e-mails e o aviso diário) e mostra o painel da fila.
- **Banco:** PostgreSQL. Tabelas e colunas em maiúsculas (`CONVITES`, `TENANT_ID`), dinheiro em `numeric(12,2)`, quantidades em `numeric(12,3)` e datas em UTC (`timestamptz`). A fila do Hangfire fica no mesmo banco, no esquema `hangfire`.

## Como cada empresa vê só os próprios dados

1. No login, a API grava o id da empresa no JWT (claim `tenantId`).
2. Em cada chamada, a API lê esse valor do token. O front nunca envia a empresa, e os DTOs nem têm esse campo.
3. O `DataContext` aplica um **filtro global** (`HasQueryFilter`) em toda tabela de negócio: toda consulta ganha sozinha o "where da empresa logada".
4. Ao gravar, o `SaveChanges` preenche o `TenantId` com a empresa do token e impede que um registro troque de empresa.
5. Registro de outra empresa responde **404**, igual a um que não existe, para não revelar que o id existe.
6. O worker não tem login: cada tarefa escolhe a empresa do seu escopo (`TenantEscolhido`) e usa os mesmos repositórios, com o mesmo filtro.

### A prova

Os testes de integração sobem um PostgreSQL novo no Docker (Testcontainers) e a API inteira em memória (WebApplicationFactory):

| Teste | O que prova |
| --- | --- |
| `EmpresaANaoLeEditaNemApagaClientesDaEmpresaB` | A empresa A recebe 404 ao buscar, editar e apagar o cliente da B, e o cliente da B continua intacto |
| `TenantIdEnviadoPeloFrontEIgnorado` | Um `tenantId` mandado no corpo da requisição é ignorado: o cliente fica na empresa do token |
| `EmpresaANaoVeNemMudaPedidosDaEmpresaBNemUsaProdutosDela` | A empresa A não vê nem cancela pedidos da B, e não consegue vender um produto da B |
| `EmpresaANaoVeNemCancelaConvitesNemRemovePessoasDaB` | A empresa A não vê nem cancela os convites da B, e não tira ninguém da equipe da B |
| `SoODonoDeQuemTemEstoqueBaixoRecebeESoComOsProdutosDaEmpresa` | O aviso diário de uma empresa nunca traz produto de outra |
| `EmpresaANaoVeRemarcaNemCancelaHorariosDaBNemUsaRecursoDela` | A empresa A não vê nem mexe nos horários da B, e não marca horário num recurso da B |
| `TodaEntidadeComTenantIdTemFiltroGlobal` | Teste de unidade que falha se alguém criar uma tabela de negócio e esquecer o filtro |

Removendo o filtro de propósito, os testes de separação falham. Com ele, passam.

## Papéis e permissões

O papel fica no vínculo pessoa + empresa, não na pessoa: a mesma conta pode ser Gerente numa empresa e Atendente em outra.

| Pode fazer | Dono | Gerente | Atendente |
| --- | --- | --- | --- |
| Pedidos, agenda e clientes | Sim | Sim | Sim |
| Produtos e estoque | Sim | Sim | Só consulta |
| Recursos da agenda (profissional, sala, imóvel) | Sim | Sim | Só consulta |
| Convidar e remover equipe | Sim | Sim (remove só Atendentes) | Não |
| Ligar e desligar módulos | Sim | Não | Não |

Na API, cada regra é uma **policy** do ASP.NET Core (`PodeEditarEstoque`, `PodeEditarRecursos`, `PodeGerenciarEquipe`, `PodeGerenciarModulos`), registrada num lugar só (`Autorizacao/Politicas.cs`). O endpoint só declara qual policy exige: `[Authorize(Policy = Politicas.PodeEditarEstoque)]`. O front tem o espelho dessas regras (`lib/permissoes.ts`, com testes no Vitest) só para esconder os botões; quem protege é a API.

O JWT vale 1 hora, mas remover alguém da equipe precisa valer na hora. Por isso, a cada chamada, a API confere no banco se o vínculo do token ainda existe com o mesmo papel. Se não existe mais, a resposta é 401 e a pessoa precisa entrar de novo.

| Teste | O que prova |
| --- | --- |
| `AtendenteVendeEConsultaMasNaoMexeNoEstoque` | O Atendente registra pedido e consulta o estoque, mas recebe 403 ao cadastrar, editar, desativar ou lançar movimento |
| `GerenteCuidaDoEstoqueMasNaoDosModulos` | O Gerente lança entrada, mas recebe 403 ao desligar um módulo |
| `QuemSaiDaEmpresaPerdeOAcessoNaHora` | O mesmo token, ainda no prazo, recebe 401 depois que o vínculo é apagado |
| `TokenComPapelAntigoPerdeOAcesso` | Quem muda de papel precisa entrar de novo |
| `AtendenteNaoMexeNaEquipeEGerenteSoRemoveAtendente` | Ninguém remove o Dono, alguém do próprio papel ou a si mesmo |

Sem a conferência do vínculo, os testes de acesso removido falham.

## Convite: link de uso único

1. A API gera 32 bytes aleatórios (o token) e manda no link do e-mail. O banco guarda só o **hash SHA-256** do token: quem lê o banco não consegue montar o link.
2. Link errado, vencido, cancelado ou já usado recebem a mesma resposta (404, "Convite inválido ou expirado."), para não dar pistas a quem tenta adivinhar.
3. O aceite trava a linha do convite (`SELECT ... FOR UPDATE`) dentro da transação: dois cliques ao mesmo tempo, em duas abas, viram um aceite só.
4. Convidar o mesmo email de novo cancela o convite anterior. Só um link vale por vez.

A redefinição de senha usa o mesmo mecanismo, com prazo de 1 hora. O "esqueci minha senha" responde igual para quem tem e para quem não tem conta, e usar um link invalida os outros links do mesmo usuário.

| Teste | O que prova |
| --- | --- |
| `DonoConvidaAtendenteQueCriaAContaEEntra` | O e-mail sai com o nome da empresa, o aceite cria a conta e já entra, e o mesmo link não serve duas vezes |
| `QuemJaTemContaConfirmaComASenhaDela` | Conta existente confirma com a própria senha e ganha a empresa nova na lista |
| `ConviteCanceladoVencidoOuSubstituidoNaoServe` | Cancelado, vencido, substituído ou inventado: 404 |
| `DoisAceitesAoMesmoTempoSoUmPassa` | Dois aceites simultâneos: um passa e o outro recebe 404 |
| `EsqueciASenhaRecebeOLinkETrocaUmaVezSo` | A senha nova entra, a antiga não, e o link não serve duas vezes |
| `EmailSemContaTemAMesmaRespostaENaoRecebeNada` | Ninguém descobre quais emails têm conta |

Sem a trava, o teste dos dois aceites falha em todas as rodadas. Com ela, passa.

## E-mails e tarefas em segundo plano

Mandar e-mail demora, e quem clicou em "Convidar" não deve ficar esperando. A API só registra a tarefa na fila do **Hangfire** (guardada no próprio PostgreSQL) e responde na hora. O `Worker.Balcao`, um processo separado, pega a tarefa e manda o e-mail pelo MailKit. Se o envio falhar, o Hangfire tenta de novo mais tarde.

- **Na hora:** e-mail de convite e de senha nova. Cada tarefa marca `EmailEnviadoEm` depois do envio: se ela rodar de novo após uma falha, não manda um segundo e-mail.
- **Agendada:** o lembrete do horário, 24 horas antes. A tarefa leva junto o início esperado: se o horário foi remarcado ou cancelado depois, ela não manda nada (a remarcação já agendou outra). Assim a API não precisa guardar nem apagar o id da tarefa no Hangfire.
- **Repetida:** o aviso de estoque baixo, todo dia às 7h de Brasília. A tarefa põe uma tarefa por empresa na fila: se o e-mail de uma empresa falhar, só ela é tentada de novo, e as outras não recebem o aviso duas vezes.

No painel do Hangfire (http://localhost:8081) dá para ver cada tarefa, o que falhou, as novas tentativas e os lembretes agendados, e disparar qualquer um na hora.

## Pedido e estoque gravam juntos, ou nada grava

Ao confirmar um pedido, a API grava o pedido e uma saída de estoque para cada produto, tudo numa **transação**. Se um produto não tiver saldo, a resposta é 409 e nada fica gravado.

Duas vendas ao mesmo tempo poderiam ler o mesmo saldo e vender a mesma última unidade. Para evitar isso, a API **trava a linha do produto** (`SELECT ... FOR UPDATE`) antes de ler o saldo: a segunda venda espera a primeira terminar. Os produtos são travados sempre na mesma ordem, para dois pedidos não ficarem um esperando o outro (deadlock). O cancelamento trava o pedido, para dois cliques em "cancelar" não devolverem o estoque duas vezes.

| Teste | O que prova |
| --- | --- |
| `SemEstoqueRetorna409ENadaEGravado` | Pedido com um item sem saldo: 409, e nem o pedido nem as saídas ficam gravados |
| `DuasVendasDaUltimaUnidadeAoMesmoTempo` | Duas vendas simultâneas da última unidade: uma 201 e uma 409, saldo 0 |
| `SaidasAoMesmoTempoNaoDeixamOSaldoNegativo` | Dez saídas simultâneas com saldo 5: cinco passam, cinco recebem 409 |
| `DoisCancelamentosAoMesmoTempoDevolvemOEstoqueUmaVezSo` | O estoque volta uma vez só |

## Agenda: nunca dois horários no mesmo recurso

Dois horários `[inicioA, fimA)` e `[inicioB, fimB)` se sobrepõem quando `inicioA < fimB` e `inicioB < fimA`. O intervalo é fechado no início e aberto no fim: uma aula que termina às 15h não bate com outra que começa às 15h.

A API faz essa consulta antes de gravar e responde 409 com o horário que já ocupa o recurso ("Prof. Marcos já tem horário das 14:00 às 15:00 de 22/12."). Só que duas marcações chegando juntas podem passar as duas pela consulta. Aqui não há uma linha para travar, como o produto no pedido: o conflito é entre intervalos. Por isso a segunda trava fica no próprio banco, com uma **exclusion constraint** do PostgreSQL:

```sql
EXCLUDE USING gist ("RECURSO_ID" WITH =, tstzrange("INICIO", "FIM") WITH &&)
WHERE ("STATUS" <> 'Cancelado')
```

Ela funciona como um índice único para intervalos: o banco recusa um horário não cancelado que se sobreponha (`&&`) a outro do mesmo recurso, mesmo com as duas gravações ao mesmo tempo. A API transforma esse erro (`23P01`) no mesmo 409. Cancelar libera o horário.

**Fusos:** o banco guarda o instante em UTC (`timestamptz`). A tela mostra e recebe no horário de Brasília, e a conversão fica num arquivo só do front (`lib/datas.ts`, com testes no Vitest). O Brasil não tem horário de verão desde 2019, então Brasília é sempre UTC-3.

| Teste | O que prova |
| --- | --- |
| `HorarioQueEncostaPassaEHorarioQueInvadeERecusado` | 15h às 16h passa depois de 14h às 15h; 14h30 às 15h30 recebe 409 com a mensagem do conflito |
| `DezMarcacoesIguaisAoMesmoTempoSoUmaPassa` | Dez marcações simultâneas do mesmo horário: uma 201 e nove 409 |
| `CancelarLiberaOHorarioEStatusFinalNaoMuda` | Cancelado libera o horário; concluído e cancelado não mudam mais |
| `AgendaParaVinteEQuatroHorasAntesEMandaUmaVezSo` | O lembrete é agendado para 24 horas antes e não sai duas vezes |
| `CanceladoNaoRecebeERemarcadoSoRecebeODoHorarioNovo` | O lembrete de um horário cancelado ou remarcado não sai |

Sem a exclusion constraint, o teste das dez marcações falha em todas as rodadas. Com ela, passa.

Todos os testes passam:

```
Aprovado!  – Com falha: 0, Aprovado: 111, Total: 111 - Api.Balcao.UnitTests.dll
Aprovado!  – Com falha: 0, Aprovado: 72, Total: 72 - Api.Balcao.IntegrationTests.dll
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
| Mailpit (e-mails enviados) | http://localhost:8025 |
| Painel do Hangfire (fila de tarefas) | http://localhost:8081 |

O Mailpit e o painel do Hangfire só abrem no próprio computador.

Na primeira subida, com o banco vazio, a API cria as tabelas e as quatro empresas de exemplo. Os exemplos só são criados com o banco vazio: quem já tinha subido uma versão anterior precisa de `docker compose down -v` para ver as equipes e as agendas de exemplo. Esse comando apaga o banco local (todos os dados dele), e o próximo `up` cria tudo de novo.

### Logins de exemplo (dados de teste)

Todos com a senha `Balcao@2026` (variável `SENHA_DOS_EXEMPLOS` do `.env`):

| Empresa | Email | Papel | O que ver |
| --- | --- | --- | --- |
| Tijolo (hamburgueria) | `dono@tijolo.test` | Dono | Tudo: pedidos, estoque com água e blend baixos, equipe com um convite pendente, módulos |
| Tijolo | `gerente@tijolo.test` | Gerente | Estoque e equipe, sem a tela de módulos |
| Tijolo | `atendente@tijolo.test` | Atendente | Pedidos e clientes; produtos só para consulta |
| Prumo Materiais de Construção | `dono@prumo.test` | Dono | Um orçamento que virou venda, outro esperando o "Virar pedido" |
| Prumo Materiais de Construção | `atendente@prumo.test` | Atendente | A mesma Prumo, sem os botões de estoque |
| Tijolo e Prumo | `contador@exemplo.test` | Gerente nas duas | A escolha de empresa no login e a troca pelo topo |
| Anilha (academia) | `dona@anilha.test` | Dono | A semana das aulas por professor e da sala de avaliação; Pedidos e Estoque desligados |
| Chave Certa Imóveis (imobiliária) | `dona@chavecerta.test` | Dono | As visitas da semana por imóvel; Pedidos e Estoque desligados |

Para ver um convite do começo ao fim: entre como `dono@tijolo.test`, convide um email qualquer em **Equipe**, abra o e-mail no Mailpit, clique no link e crie a senha.

Para ver um lembrete: entre como `dona@anilha.test`, marque em **Agenda** um horário daqui a alguns dias para um cliente com e-mail, abra o painel do Hangfire em **Scheduled**, clique em "Enqueue now" e veja o e-mail no Mailpit.

## Desenvolvimento

Pré-requisitos: .NET SDK 10 (com a ferramenta `dotnet-ef`), Node.js 24 e Docker Desktop.

```powershell
# Banco e Mailpit
docker compose up -d postgres mailpit

# API (http://localhost:5228/scalar/v1)
Copy-Item api/Api.Balcao/appsettings.Development.example.json api/Api.Balcao/appsettings.Development.json
dotnet ef database update -p api/Api.Balcao.Infrastructure -s api/Api.Balcao
dotnet run --project api/Api.Balcao --launch-profile http

# Worker (painel da fila em http://localhost:5229)
Copy-Item api/Worker.Balcao/appsettings.Development.example.json api/Worker.Balcao/appsettings.Development.json
dotnet run --project api/Worker.Balcao

# Front (http://localhost:3000)
cd web
Copy-Item .env.example .env.local
npm install
npm run dev
```

Nos dois `appsettings.Development.json`, troque a senha do banco pela do seu `.env` e, no da API, a chave do JWT por um texto aleatório de pelo menos 32 caracteres. Esses arquivos ficam fora do Git.

### Testes

```powershell
dotnet test api/Api.Balcao.slnx   # precisa do Docker aberto (Testcontainers)
cd web; npm test                  # Vitest: total do pedido, permissões por papel e datas da agenda
```

Nos testes, os e-mails caem numa caixa em memória e as tarefas da fila rodam na hora, para o teste ler o link do e-mail logo depois da resposta. As tarefas agendadas (o lembrete) ficam guardadas com o horário, e o teste decide quando rodar, sem esperar 24 horas.

## Decisões técnicas

- **Policies por papel** no lugar de checar o papel dentro de cada método: a tabela de permissões mora num arquivo só, e o endpoint só diz o que exige.
- **Vínculo conferido a cada chamada:** uma consulta rápida a cada requisição, para que remover da equipe valha na hora e não só quando o token vencer.
- **Token de link com SHA-256, senha com PBKDF2:** o token tem 32 bytes aleatórios e ninguém adivinha por tentativa, então um hash rápido basta. A senha é escolhida por gente e pode ser fraca, por isso usa PBKDF2 com salt e 100 mil iterações.
- **Mesma resposta para tudo que poderia vazar informação:** email inexistente e senha errada no login; link errado, vencido ou usado; "esqueci minha senha" com ou sem conta.
- **Fila no próprio PostgreSQL (Hangfire):** sem um serviço a mais para manter, e com painel, novas tentativas e agendamento prontos.
- **Painel do Hangfire sem login, só no computador:** a porta abre apenas para `127.0.0.1`. Antes de ir para o ar, o painel ganha login de administrador.
- **`Newtonsoft.Json` 13 fixado:** o Hangfire aceita a versão 11, que tem uma falha de segurança conhecida; o projeto força a versão corrigida.
- **Token em cookie `httpOnly`**, gravado pelo servidor do Next: um script malicioso na página não consegue roubar o token.
- **Filtro global do EF Core** no lugar de `where TenantId` em cada consulta: um endpoint novo não tem como esquecer a separação.
- **Módulo desligado bloqueado na API:** o filtro `[ModuloAtivo]` responde 403 antes de o controller rodar.
- **Horário repetido barrado no banco:** a consulta da API dá a mensagem clara, e a exclusion constraint do PostgreSQL garante a regra mesmo com duas marcações ao mesmo tempo.
- **Datas em UTC na API, Brasília só na tela:** a API recebe e devolve instantes com fuso (`2026-12-22T17:00:00Z`), e uma só função do front converte para o horário de Brasília.
- **Calendário sem biblioteca:** a grade da semana é CSS Grid do Tailwind; as contas de data são funções pequenas e testadas.
- **Regras de negócio na entidade:** `Pedido`, `Convite`, `Agendamento` e `Perfil.PodeRemover` guardam as regras, com testes de unidade sem banco.
- **Estoque como soma de movimentos** e **preço do dia no item** do pedido.
- **Dinheiro em `decimal`**, arredondado em centavos no item. No front, o total é calculado em números inteiros.
- **Erro inesperado** registrado no log e devolvido como 500 sem detalhes da exceção.
- **Segredos fora do código:** `.env` e `appsettings.Development.json` ficam fora do Git. O repositório só tem modelos com valores falsos ou de teste.

## Stack

| Parte | Tecnologias |
| --- | --- |
| API | ASP.NET Core (.NET 10), EF Core, FluentValidation, JWT, Scalar (OpenAPI) |
| Tarefas e e-mail | Hangfire (fila no PostgreSQL), MailKit, Mailpit |
| Banco | PostgreSQL 17 |
| Front | Next.js 16, React 19, TypeScript, Tailwind CSS, shadcn/ui, TanStack Query |
| Testes | xUnit, FluentAssertions, Bogus, WebApplicationFactory, Testcontainers, Vitest |
| Infra | Docker, docker compose, GitHub Actions |
