# Balcão

[![CI](https://github.com/Mnovis/balcao/actions/workflows/ci.yml/badge.svg)](https://github.com/Mnovis/balcao/actions/workflows/ci.yml)
[![Deploy](https://github.com/Mnovis/balcao/actions/workflows/deploy.yml/badge.svg)](https://github.com/Mnovis/balcao/actions/workflows/deploy.yml)

SaaS multiempresa para pequenos negócios. Cada empresa (hamburgueria, academia, loja de material de construção, imobiliária) tem a sua conta, liga só os módulos que usa e vê só os próprios dados, mesmo com todas as empresas no mesmo banco.

Projeto de portfólio full stack com foco em C#/.NET.

**Demonstração no ar:** https://balcao-mauve.vercel.app (clique em uma empresa em "Entrar como demo"; a primeira visita pode demorar cerca de 1 minuto, porque a API dorme sem uso). Documentação da API: https://balcao-api-ugwu.onrender.com/scalar/v1

**Status:** as 8 etapas estão concluídas.

![Os três fluxos de ponta a ponta: criar a empresa e ligar módulos, a atendente vender e o estoque baixar, e a imobiliária no plano Grátis chegar ao Assinar o Pro](docs/fluxos.gif)

*Gravado pelos próprios testes do Playwright.*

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
- **Módulos por empresa:** o Dono liga e desliga Pedidos, Estoque, Agenda, Financeiro e Relatórios. O menu esconde o que está desligado, e a API recusa a chamada com 403.
- **Produtos e estoque:** preço, custo, SKU único na empresa e estoque mínimo. O saldo é a soma das entradas, saídas e ajustes.
- **Pedidos e orçamentos:** itens com o preço do dia e status. O pedido baixa o estoque na hora, e o cancelamento devolve.
- **Agenda:** horários por profissional, sala ou imóvel, numa grade da semana no horário de Brasília. Marcar, remarcar, concluir e cancelar. Nunca dois horários no mesmo recurso ao mesmo tempo.
- **Lembrete 24 horas antes:** o cliente recebe um e-mail com o dia, a hora e o recurso.
- **Financeiro:** o caixa do mês com receitas e despesas, o que foi recebido e pago, o que falta e o que venceu. Dar baixa, editar e excluir o que está em aberto.
- **Pedido entregue vira receita** sozinho, na mesma gravação da entrega.
- **Mensalidades:** cliente, valor e dia do vencimento. O lançamento de cada mês aparece sozinho, e quem atrasa recebe um aviso por e-mail.
- **Painel:** a tela inicial do Dono e do Gerente, com faturamento por dia, pedidos por status, os mais vendidos, a ocupação da agenda e os clientes novos, cada número comparado com o período anterior. Filtro de 7 dias, 30 dias, este mês, mês passado ou datas livres.
- **Exportar para CSV:** os lançamentos e os pedidos do período, num arquivo que o Excel em português abre com acentos e vírgula nos centavos.
- **Resumo semanal por e-mail:** todo domingo às 18h, o Dono e os Gerentes recebem os números da semana.
- **Planos Grátis e Pro:** o Grátis deixa ligar 2 módulos; o Pro libera todos. Quando o Pro acaba, nada é apagado: o que passa do limite fica bloqueado até o próximo pagamento.
- **Assinatura pelo Stripe** em modo de teste: checkout, portal do cliente para trocar o cartão ou cancelar, e webhook com a assinatura do aviso conferida.
- **Administrador da plataforma:** vê todas as empresas, o plano e o tamanho de cada uma, sem os dados de negócio.
- Separação total entre empresas, provada por teste automático.
- Sistema inteiro no Docker com um comando, já com quatro empresas de exemplo, as suas equipes, agendas, caixas e 60 dias de histórico para o painel.
- **Entrar como demo:** um botão por empresa de exemplo na tela de login, que entra como o Dono sem digitar senha. Na demonstração no ar, os dados voltam ao início toda madrugada.
- **Logs estruturados (Serilog):** uma linha por requisição com a rota, o status, o tempo e a empresa. No ar, sai em JSON.
- **Testes de ponta a ponta (Playwright):** três fluxos num navegador de verdade, contra o sistema inteiro no Docker, em todo push.
- **Deploy automático:** com o CI verde na `main`, o GitHub Actions aplica as migrations no Neon, publica a API no Render e o front na Vercel, nessa ordem.

## Arquitetura

```mermaid
flowchart LR
    navegador[Navegador] -->|cookie httpOnly| web[Next.js<br/>web/]
    web -->|"Authorization: Bearer JWT"| api[ASP.NET Core<br/>api/]
    api -->|EF Core<br/>filtro por TenantId| banco[(PostgreSQL)]
    api -->|põe a tarefa na fila| banco
    worker[Worker.Balcao<br/>Hangfire] -->|pega as tarefas| banco
    worker -->|SMTP| mailpit[Mailpit]
    api -->|checkout e portal| stripe[Stripe<br/>modo de teste]
    stripe -->|webhook assinado| api
```

- **Front (`web/`):** Next.js (App Router) com TypeScript, Tailwind, shadcn/ui, TanStack Query e Recharts nos gráficos do painel. O JWT fica num cookie `httpOnly` gravado pelo servidor do Next, que repassa as chamadas para a API. O JavaScript da página nunca vê o token.
- **API (`api/`):** ASP.NET Core (.NET 10) em camadas:
  - `Api.Balcao`: controllers, `Program.cs`, as policies de papel, a leitura da empresa do token e o filtro `[ModuloAtivo]`.
  - `Api.Balcao.Application`: services, DTOs, JWT, hash de senha, tokens de link e as tarefas da fila.
  - `Api.Balcao.Domain`: entidades com as regras de negócio, validações (FluentValidation) e contratos.
  - `Api.Balcao.Infrastructure`: EF Core, mapeamentos, migrations, repositórios, transação, envio de e-mail (MailKit) e a conversa com o Stripe (Stripe.net).
  - `Worker.Balcao`: roda as tarefas do Hangfire (e-mails, as rotinas da manhã e o resumo de domingo) e mostra o painel da fila.
- **Banco:** PostgreSQL. Tabelas e colunas em maiúsculas (`CONVITES`, `TENANT_ID`), dinheiro em `numeric(12,2)`, quantidades em `numeric(12,3)`, instantes em UTC (`timestamptz`) e vencimentos como dia do calendário (`date`). A fila do Hangfire fica no mesmo banco, no esquema `hangfire`.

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
| `EmpresaANaoVeNemPagaLancamentosDaBNemUsaClienteDela` | A empresa A não vê o caixa da B, não dá baixa nem exclui um lançamento dela, e não lança com um cliente da B |
| `AtendenteSoConsultaEEmpresaANaoMexeNasMensalidadesDaB` | A empresa A não vê nem desativa as mensalidades da B |
| `EmpresaBNaoVeOsNumerosDaAEPeriodoInvalidoDa400` | O painel de uma empresa soma só os dados dela |
| `SegundaChamadaVemDoCacheMasSoDaPropriaEmpresa` | Duas empresas pedindo o mesmo período nunca recebem o painel guardado da outra |
| `CsvDeLancamentosEPedidosComVirgulaDataDeBrasiliaESoDaPropriaEmpresa` | O CSV de uma empresa nunca traz linha de outra |
| `DonoEGerenteRecebemOsNumerosDoPainelSoDaPropriaEmpresa` | O resumo de domingo de uma empresa só tem os números dela |
| `TodaEntidadeComTenantIdTemFiltroGlobal` | Teste de unidade que falha se alguém criar uma tabela de negócio e esquecer o filtro |

Removendo o filtro de propósito, os testes de separação falham. Com ele, passam.

## Papéis e permissões

O papel fica no vínculo pessoa + empresa, não na pessoa: a mesma conta pode ser Gerente numa empresa e Atendente em outra.

| Pode fazer | Dono | Gerente | Atendente |
| --- | --- | --- | --- |
| Pedidos, agenda e clientes | Sim | Sim | Sim |
| Produtos e estoque | Sim | Sim | Só consulta |
| Recursos da agenda (profissional, sala, imóvel) | Sim | Sim | Só consulta |
| Financeiro e mensalidades | Sim | Sim | Só consulta |
| Painel, CSV e resumo semanal | Sim | Sim | Não |
| Convidar e remover equipe | Sim | Sim (remove só Atendentes) | Não |
| Ligar e desligar módulos | Sim | Não | Não |
| Plano e assinatura | Sim | Não | Não |

Na API, cada regra é uma **policy** do ASP.NET Core (`PodeEditarEstoque`, `PodeEditarRecursos`, `PodeEditarFinanceiro`, `PodeVerRelatorios`, `PodeGerenciarEquipe`, `PodeGerenciarModulos`, `PodeGerenciarPlano`), registrada num lugar só (`Autorizacao/Politicas.cs`). O endpoint só declara qual policy exige: `[Authorize(Policy = Politicas.PodeEditarEstoque)]`. O front tem o espelho dessas regras (`lib/permissoes.ts`, com testes no Vitest) só para esconder os botões; quem protege é a API.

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
- **Repetidas:** às 6h de Brasília, a rotina do financeiro gera as mensalidades do mês e avisa quem está com mensalidade vencida; às 7h, o aviso de estoque baixo; aos domingos às 18h, o resumo da semana para o Dono e os Gerentes. Cada uma põe uma tarefa por empresa na fila: se uma empresa falhar, só ela é tentada de novo, e as outras não recebem nada duas vezes.

No painel do Hangfire (http://localhost:8081) dá para ver cada tarefa, o que falhou, as novas tentativas, os lembretes agendados e as rotinas repetidas, e disparar qualquer uma na hora.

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

Ela funciona como um índice único para intervalos: o banco recusa um horário não cancelado que se sobreponha (`&&`) a outro do mesmo recurso, mesmo com as duas gravações ao mesmo tempo. A API transforma esse erro (`23P01`) no mesmo 409. Com várias marcações juntas, o PostgreSQL às vezes desfaz o empate com um deadlock (`40P01`): esse também vira 409, com o pedido para conferir a agenda e tentar de novo. Cancelar libera o horário.

**Fusos:** o banco guarda o instante em UTC (`timestamptz`). A tela mostra e recebe no horário de Brasília, e a conversão fica num arquivo só do front (`lib/datas.ts`, com testes no Vitest). O Brasil não tem horário de verão desde 2019, então Brasília é sempre UTC-3.

| Teste | O que prova |
| --- | --- |
| `HorarioQueEncostaPassaEHorarioQueInvadeERecusado` | 15h às 16h passa depois de 14h às 15h; 14h30 às 15h30 recebe 409 com a mensagem do conflito |
| `DezMarcacoesIguaisAoMesmoTempoSoUmaPassa` | Dez marcações simultâneas do mesmo horário: uma 201 e nove 409 |
| `CancelarLiberaOHorarioEStatusFinalNaoMuda` | Cancelado libera o horário; concluído e cancelado não mudam mais |
| `AgendaParaVinteEQuatroHorasAntesEMandaUmaVezSo` | O lembrete é agendado para 24 horas antes e não sai duas vezes |
| `CanceladoNaoRecebeERemarcadoSoRecebeODoHorarioNovo` | O lembrete de um horário cancelado ou remarcado não sai |

Sem a exclusion constraint, o teste das dez marcações falha em todas as rodadas. Com ela, passa.

## Financeiro: o pedido avisa, o financeiro reage

Quando um pedido chega em Entregue, o `PedidoService` publica o evento `PedidoEntregue`. Ele não sabe que o Financeiro existe: quem reage é a classe `ReceitaDoPedido`, registrada como `IReagirA<PedidoEntregue>`, que cria a receita já paga com o total do pedido. Outro módulo pode reagir ao mesmo evento amanhã sem mexer no pedido.

O evento roda dentro da transação da entrega: se a receita não grava, a entrega também não. Um índice único em `PEDIDO_ID` garante uma receita por pedido, mesmo se o evento chegar duas vezes. Com o Financeiro desligado, a entrega não cria receita.

**Vencimento é dia, pagamento é instante:** o vencimento é um dia do calendário (`date`, sem hora nem fuso) e o pagamento é o momento da baixa (`timestamptz`, em UTC). Vencido quer dizer não pago e com vencimento antes de hoje, no calendário de Brasília. Lançamento pago não muda, e a receita de um pedido só muda pelo pedido.

**Mensalidades:** a tabela `MENSALIDADES` guarda a regra (cliente, valor, dia de 1 a 28), e cada mês vira um lançamento comum. O cadastro já gera o primeiro mês. Depois, a rotina das 6h gera o mês de cada mensalidade ativa e manda um e-mail, uma vez só, a quem tem mensalidade vencida. Um índice único em `(MENSALIDADE_ID, VENCIMENTO)` impede o mesmo mês duas vezes, mesmo com a rotina rodando de novo depois de uma falha.

| Teste | O que prova |
| --- | --- |
| `PedidoEntregueViraUmaReceitaPagaQueSoMudaPeloPedido` | Em preparo e pronto não viram venda; entregue vira uma receita com o total, que não se edita nem exclui |
| `OMesmoEventoDuasVezesViraUmaReceitaSo` | Teste de unidade: o evento repetido não duplica a receita |
| `ResumoDoMesSomaCentavosESeparaOVencido` | Recebido, a receber, pago, a pagar e vencido, somados no banco sem perder centavo |
| `CadastrarGeraOMesAtualOuOProximoSeODiaJaPassou` | O primeiro mês da mensalidade sai no dia certo |
| `GerarDuasVezesNaoDuplicaNemGeraDesativadaNemDeOutraEmpresa` | A rotina rodando duas vezes deixa um lançamento por mês, e só na empresa dela |
| `VencidaAvisaOClienteUmaVezSoEPagaNoPrazoOuSemEmailNao` | O aviso de vencida sai uma vez, e só para quem deve e tem e-mail |

## Painel: o banco soma, a tela desenha

O painel nunca manda milhares de linhas para o navegador somar. Cada bloco é uma consulta de soma e agrupamento feita no PostgreSQL pelo EF Core (`RelatorioRepository`), e a API devolve só o resultado: um valor por dia, uma contagem por status, os 5 mais vendidos, as horas por recurso. O front (`/painel`) só desenha, com o Recharts.

**O dia é o de Brasília, não o de UTC.** Um pedido às 23h30 de Brasília já é o dia seguinte em UTC. Por isso o agrupamento usa `AT TIME ZONE 'America/Sao_Paulo'` no próprio SQL, e o filtro de período chega como dias do calendário (`?de=2026-12-01&ate=2026-12-31`), que a API converte para instantes UTC só na consulta.

**De onde vem cada número:**

- **Faturamento:** receitas recebidas no Financeiro, pelo dia do pagamento. Vale para os quatro negócios: venda entregue, mensalidade, comissão.
- **Pedidos por status:** pedidos feitos no período (orçamentos ficam de fora), cancelados incluídos.
- **Mais vendidos:** os 5 que mais faturaram em pedidos entregues.
- **Ocupação da agenda:** horas marcadas (sem as canceladas) divididas pelas horas abertas, das 8h às 20h, de segunda a sábado, por recurso.
- **Clientes novos:** cadastros por dia.

Cada número vem com o do período anterior de mesmo tamanho, para a comparação. O bloco de um módulo desligado não aparece, e com Relatórios desligado a API responde 403.

**Índices:** uma consulta por período precisa de um índice que comece pela empresa e siga pela data. A etapa criou `(TENANT_ID, PAGO_EM)` em `LANCAMENTOS` e `(TENANT_ID, DATA_CADASTRO)` em `CLIENTES` (pedidos e horários já tinham os seus). O `EXPLAIN` do faturamento mostra o PostgreSQL usando o índice novo:

```
HashAggregate
  Group Key: (("PAGO_EM" AT TIME ZONE 'America/Sao_Paulo'))::date
  ->  Bitmap Heap Scan on "LANCAMENTOS"
        Filter: ("TIPO" = 'Receita')
        ->  Bitmap Index Scan on "IX_LANCAMENTOS_TENANT_ID_PAGO_EM"
              Index Cond: (("TENANT_ID" = ...) AND ("PAGO_EM" >= ...) AND ("PAGO_EM" < ...))
```

**Cache de 60 segundos:** o painel calculado fica na memória da API (`IMemoryCache`). A chave leva a empresa, o período e os módulos ligados: sem a empresa na chave, duas empresas pedindo o mesmo período receberiam o mesmo painel. A tela mostra "Atualizado às 14:32"; uma venda nova leva até 1 minuto para aparecer.

**CSV:** `lancamentos.csv` e `pedidos.csv`, com separador `;`, vírgula nos centavos, datas de Brasília e BOM UTF-8, para o Excel em português abrir os acentos. Um texto com `;` ou aspas vai entre aspas, e um texto que começa com `=`, `+`, `-` ou `@` ganha um apóstrofo, para o Excel não executar como fórmula o que alguém digitou num cadastro.

**Resumo semanal:** todo domingo às 18h, a tarefa `ResumoSemanalTarefa` usa o mesmo `RelatorioService` do painel com os últimos 7 dias e manda os números ao Dono e aos Gerentes de cada empresa, mais o total a receber vencido.

| Teste | O que prova |
| --- | --- |
| `FaturamentoSomaCentavosNoDiaDeBrasilia` | Um pagamento às 23h30 de Brasília conta no dia certo, e as somas batem centavo por centavo |
| `PedidosPorStatusEMaisVendidosSoComOsEntregues` | Orçamento não conta, cancelado não fatura, e os mais vendidos saem só dos entregues |
| `OcupacaoDividePelasHorasAbertasDeSegundaASabado` | 4,5 horas marcadas em 72 abertas dão 6,25%, e o horário cancelado não entra |
| `AtendenteNaoVeEModuloDesligadoTiraOBloco` | O Atendente recebe 403; sem Agenda, some a ocupação; sem Relatórios, o painel inteiro dá 403 |
| `SegundaChamadaVemDoCacheMasSoDaPropriaEmpresa` | A segunda chamada vem do cache, e outra empresa nunca recebe o painel guardado |
| `TextoComPontoEVirgulaOuAspasNaoQuebraAColuna` | Teste de unidade do CSV: aspas, `;` e fórmulas não quebram o arquivo |
| `DonoEGerenteRecebemOsNumerosDoPainelSoDaPropriaEmpresa` | O resumo vai para Dono e Gerente, não para o Atendente, com os mesmos números do painel |


## Planos e assinatura: o Stripe avisa, a API confere

**Grátis e Pro.** Toda conta nasce no Grátis, com os módulos desligados, e o primeiro passo do Dono é escolher na tela **Módulos**. O Grátis deixa ligar 2 dos 5 módulos; o terceiro recebe 400 com "O plano Grátis permite 2 módulos. Assine o Pro para ligar mais." O Pro (R$ 49,00 por mês) libera todos.

**Quando o Pro acaba, nada é apagado.** A regra é calculada a cada chamada (`Assinatura.ModulosQueValem`): no Grátis valem os 2 primeiros módulos ligados, na ordem do menu, e os outros aparecem como "Bloqueado pelo plano". Os dados continuam no banco; se o Dono pagar de novo, tudo volta como estava. O mesmo cálculo é usado pelo filtro `[ModuloAtivo]`, então a API recusa (403) o módulo bloqueado.

**O pagamento, passo a passo:**

1. O Dono clica em **Assinar o Pro**. A API cria uma sessão de checkout no Stripe com a empresa no `client_reference_id` e devolve a URL. O preço vai na própria sessão (`price_data`), sem nada a cadastrar no painel do Stripe.
2. O Dono paga na página do Stripe e volta para `/plano?pagamento=ok`. A tela confere o plano a cada 2 segundos, por até 30.
3. O Stripe avisa a API pelo webhook (`POST /api/v1/stripe/webhook`). A API:
   - confere a assinatura do aviso (HMAC-SHA256 do corpo com o segredo do webhook) e recusa aviso com mais de 5 minutos, para ninguém liberar o Pro de graça nem reenviar um aviso antigo;
   - ignora o aviso repetido: o id do aviso é a chave da tabela `EVENTOS_STRIPE`, gravada junto com a assinatura, no mesmo `SaveChanges`;
   - não confia no conteúdo do aviso, que pode chegar fora de ordem: busca no Stripe o estado atual da assinatura e grava esse.
4. **Gerenciar assinatura** abre o portal do cliente do Stripe, onde o Dono troca o cartão ou cancela. O cancelamento chega pelo mesmo webhook.

O Pro vale com a assinatura ativa ou atrasada e dentro do período pago (`VALIDA_ATE`). Sem a chave do Stripe, o botão responde 503 e o resto do sistema funciona igual. Os testes usam um Stripe falso, mas a conferência da assinatura dos avisos é a de verdade, com um segredo de teste.

**Administrador da plataforma.** Quem cuida do Balcão entra sem empresa e vê só a lista de empresas, com plano e tamanho (`/admin`), nunca os dados de negócio. O token dele não tem empresa, e todo `[Authorize]` sem policy exige uma, então ele não abre nenhuma tela de empresa.

| Teste | O que prova |
| --- | --- |
| `TerceiroModuloNoGratisDa400ETrocarUmPorOutroPode` | O terceiro módulo é recusado, e trocar um por outro funciona |
| `ProVencidoDeixaValerSoOsDoisPrimeirosSemDesligarNada` | Pro vencido: 2 módulos valem, os outros dão 403, e pagar de novo devolve tudo |
| `OProDaEmpresaANaoLiberaNadaNaB` | O plano de uma empresa não muda nada na outra |
| `AvisoComAssinaturaErradaOuAntigaDa400ENaoMudaNada` | Aviso com segredo errado, sem assinatura ou com 10 minutos é recusado |
| `CheckoutPagoLigaOProEOMesmoAvisoDuasVezesGravaUmaVez` | O pagamento liga o Pro, e o aviso repetido não grava de novo |
| `AvisoAtrasadoNaoDesfazOQueOStripeDizAgora` | Um aviso antigo de "incompleta" não derruba uma assinatura ativa |
| `CancelamentoVoltaAoGratisEBloqueiaOTerceiroModulo` | Cancelar no portal volta ao Grátis e bloqueia o que passa do limite |
| `DonoNaoVeAPlataformaEAdministradorNaoAbreTelaDeEmpresa` | O Dono recebe 403 em `/admin`, e o administrador recebe 403 nas telas de empresa |


Todos os testes passam:

```
Aprovado!  – Com falha: 0, Aprovado: 137, Total: 137 - Api.Balcao.UnitTests.dll
Aprovado!  – Com falha: 0, Aprovado: 107, Total: 107 - Api.Balcao.IntegrationTests.dll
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

Na primeira subida, com o banco vazio, a API cria as tabelas e as quatro empresas de exemplo. Os exemplos só são criados com o banco vazio: quem já tinha subido uma versão anterior precisa de `docker compose down -v` para ver as equipes, as agendas, os caixas, o histórico do painel e os planos. Esse comando apaga o banco local (todos os dados dele), e o próximo `up` cria tudo de novo.

### Logins de exemplo (dados de teste)

Todos com a senha `Balcao@2026` (variável `SENHA_DOS_EXEMPLOS` do `.env`):

| Empresa | Email | Papel | O que ver |
| --- | --- | --- | --- |
| Tijolo (hamburgueria) | `dono@tijolo.test` | Dono | O painel com 60 dias de vendas; pedidos, estoque com água e blend baixos, caixa com a venda entregue e as despesas do mês, equipe com um convite pendente, módulos |
| Tijolo | `gerente@tijolo.test` | Gerente | Estoque e equipe, sem a tela de módulos |
| Tijolo | `atendente@tijolo.test` | Atendente | Pedidos e clientes; produtos só para consulta |
| Prumo Materiais de Construção | `dono@prumo.test` | Dono | Um orçamento que virou venda (e receita no caixa), outro esperando o "Virar pedido" |
| Prumo Materiais de Construção | `atendente@prumo.test` | Atendente | A mesma Prumo, sem os botões de estoque |
| Tijolo e Prumo | `contador@exemplo.test` | Gerente nas duas | A escolha de empresa no login e a troca pelo topo |
| Anilha (academia) | `dona@anilha.test` | Dono | A ocupação de cada professor no painel; a semana das aulas; as mensalidades dos alunos, com uma vencida; Pedidos e Estoque desligados; Pro de cortesia (como Tijolo e Prumo) |
| Chave Certa Imóveis (imobiliária) | `dona@chavecerta.test` | Dono | No plano Grátis, com Agenda e Financeiro (2 de 2): as visitas da semana e as comissões a receber no caixa. Ligar um terceiro módulo pede o Pro |
| Plataforma | `admin@balcao.test` | Administrador | A lista das quatro empresas, com plano e tamanho |

Para ver um convite do começo ao fim: entre como `dono@tijolo.test`, convide um email qualquer em **Equipe**, abra o e-mail no Mailpit, clique no link e crie a senha.

Para ver um lembrete: entre como `dona@anilha.test`, marque em **Agenda** um horário daqui a alguns dias para um cliente com e-mail, abra o painel do Hangfire em **Scheduled**, clique em "Enqueue now" e veja o e-mail no Mailpit.

Para ver o aviso de mensalidade vencida: abra o painel do Hangfire em **Recurring Jobs**, marque `rotina-do-financeiro`, clique em "Trigger now" e veja no Mailpit o e-mail da aluna da Anilha que atrasou o mês passado.

Para ver o resumo semanal: no mesmo **Recurring Jobs**, dispare `resumo-semanal`; o Mailpit recebe um e-mail por Dono e Gerente de cada empresa (o Atendente não recebe).

### Pagamento de teste com o Stripe (opcional)

Sem chave do Stripe, tudo funciona, menos o botão **Assinar o Pro** (responde 503). Para ver o pagamento de ponta a ponta, com uma conta do Stripe em **modo de teste** (nenhuma cobrança de verdade):

1. No painel do Stripe, em modo de teste, copie a chave secreta (`sk_test_...`) para `STRIPE_CHAVE_SECRETA` no `.env`.
2. Suba o Stripe CLI, que recebe os avisos do Stripe e repassa para a API local:

   ```powershell
   docker compose --profile stripe up -d
   docker compose logs stripe-cli
   ```

3. Copie o segredo que aparece no log (`whsec_...`) para `STRIPE_SEGREDO_WEBHOOK` no `.env` e reinicie a API: `docker compose up -d api`.
4. Entre como `dona@chavecerta.test`, abra **Plano** e clique em **Assinar o Pro**. Pague com o cartão de teste `4242 4242 4242 4242`, qualquer data futura e qualquer CVC.
5. De volta ao Balcão, a tela mostra "Pagamento confirmado" e todos os módulos ficam liberados. Em **Gerenciar assinatura**, cancele para ver o plano voltar ao Grátis no fim do período.

## No ar

```mermaid
flowchart LR
    navegador[Navegador] --> vercel[Vercel<br/>Next.js]
    vercel -->|"Bearer JWT"| render[Render<br/>API .NET + tarefas do Hangfire]
    render --> neon[(Neon<br/>PostgreSQL)]
    acoes[GitHub Actions] -->|1. migrations| neon
    acoes -->|2. deploy hook| render
    acoes -->|3. vercel deploy| vercel
```

Tudo nos planos grátis, sem cartão. Por isso a demonstração tem limites:

- **A primeira visita do dia demora cerca de 1 minuto.** A API no plano grátis do Render dorme depois de 15 minutos sem uso e acorda na próxima chamada. O banco do Neon também dorme e acorda sozinho.
- **Sem worker separado no ar:** o plano grátis do Render não tem serviço de fundo. Com `Tarefas:RodarNaApi=true`, as tarefas do Hangfire rodam dentro da própria API. No computador e no Docker, o worker continua separado.
- **As tarefas agendadas podem atrasar:** com a API dormindo, nada roda. O lembrete das 6h ou o resumo de domingo saem quando a API acordar.
- **Os dados de exemplo voltam ao início todo dia.** Com `Demo:Ativa=true`, os exemplos com mais de 20 horas são recriados na subida da API e de madrugada (entre 3h e 6h de Brasília). Contas criadas por visitantes também somem.
- **E-mail opcional:** sem `SMTP:Host`, a API só registra no log que mandaria o e-mail. Com uma conta grátis da Brevo (300 por dia), os e-mails saem de verdade, menos para os endereços de teste (`.test`, `.example`, `.invalid`) dos exemplos.
- **Sem painel do Hangfire no ar:** ele mora no worker, que só roda no computador. A documentação Scalar e o `/api/health` ficam abertos.

### Como publicar

O deploy roda sozinho depois de cada push na `main` com o CI verde. Até os secrets existirem, ele é pulado com um aviso (sem ficar vermelho). Para ligar:

1. **Neon** (banco): crie um projeto e, em **Connect**, escolha o formato **.NET**, desligue o **Connection pooling** e copie a linha que começa em `Host=`, sem as aspas.
2. **Render** (API): crie um **Web Service** grátis ligado a este repositório, com linguagem **Docker**, Docker Build Context Directory `api` e Dockerfile Path `api/Api.Balcao/Dockerfile`. Desligue o **Auto-Deploy**: quem publica é o GitHub Actions, depois das migrations. Em Environment, cadastre:

   | Variável | Valor |
   | --- | --- |
   | `ConnectionStrings__DefaultConnection` | a connection string do Neon |
   | `Jwt__Chave` | um texto aleatório de pelo menos 32 caracteres |
   | `Banco__AplicarMigrationsAoIniciar` | `true` na primeira subida, para criar as tabelas; depois `false`, porque as migrations vêm do deploy |
   | `Banco__SenhaDosExemplos` | `Balcao@2026` |
   | `Banco__SenhaDoAdmin` | uma senha só sua para o `admin@balcao.test` |
   | `Demo__Ativa` | `true` |
   | `Tarefas__RodarNaApi` | `true` |
   | `Logs__Json` | `true` |
   | `App__UrlDoFront` | o endereço da Vercel (passo 3) |

   Copie o **Deploy Hook** (em Settings).
3. **Vercel** (front): importe o repositório com Root Directory `web`. Em Environment Variables, cadastre `API_URL` (o endereço do Render), `SENHA_DOS_EXEMPLOS` (`Balcao@2026`) e `DEMO_ATIVA` (`true`). O `web/vercel.json` desliga o deploy pelo Git da Vercel. Crie um token em Account Settings → Tokens e anote o Team ID e o Project ID (em Settings).
4. **GitHub** (Settings → Secrets and variables → Actions): `NEON_CONNECTION_STRING`, `RENDER_DEPLOY_HOOK`, `API_URL_NO_AR` (o endereço do Render, sem `/` no fim), `VERCEL_TOKEN`, `VERCEL_ORG_ID` e `VERCEL_PROJECT_ID`.
5. **Opcional:** e-mail pela Brevo (`SMTP__Host` = `smtp-relay.brevo.com`, `SMTP__Port` = `587`, `SMTP__Usuario`, `SMTP__Senha`, `SMTP__Remetente` e `SMTP__IgnorarEnderecosDeTeste` = `true` no Render) e o Stripe em modo de teste (`Stripe__ChaveSecreta` e `Stripe__SegredoDoWebhook`, com o webhook do painel do Stripe apontando para `/api/v1/stripe/webhook` da API).

O deploy faz, em ordem: as migrations no Neon com um *bundle* do EF Core, a API pelo deploy hook, a espera até `/api/versao` responder com o commit novo e, por fim, o front pela Vercel CLI. Se um passo falha, os seguintes não rodam: o front nunca vai para o ar falando com uma API velha.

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
cd web; npm test                  # Vitest: total do pedido, permissões por papel, datas da agenda e do financeiro, atalhos de período do painel, conferência do pagamento e a lista do "Entrar como demo"
```

Os testes de ponta a ponta rodam contra o sistema no Docker (`docker compose up -d --build` antes):

```powershell
cd web
npx playwright install chromium   # só na primeira vez
npm run e2e                       # criar a empresa, fazer um pedido e assinar o plano
```

Com `GRAVAR=1`, o Playwright grava o vídeo de cada fluxo em `web/test-results` (o GIF acima saiu daí).

Nos testes, os e-mails caem numa caixa em memória e as tarefas da fila rodam na hora, para o teste ler o link do e-mail logo depois da resposta. As tarefas agendadas (o lembrete) ficam guardadas com o horário, e o teste decide quando rodar, sem esperar 24 horas.

## Decisões técnicas

- **Policies por papel** no lugar de checar o papel dentro de cada método: a tabela de permissões mora num arquivo só, e o endpoint só diz o que exige.
- **Vínculo conferido a cada chamada:** uma consulta rápida a cada requisição, para que remover da equipe valha na hora e não só quando o token vencer.
- **Token de link com SHA-256, senha com PBKDF2:** o token tem 32 bytes aleatórios e ninguém adivinha por tentativa, então um hash rápido basta. A senha é escolhida por gente e pode ser fraca, por isso usa PBKDF2 com salt e 100 mil iterações.
- **Mesma resposta para tudo que poderia vazar informação:** email inexistente e senha errada no login; link errado, vencido ou usado; "esqueci minha senha" com ou sem conta.
- **Fila no próprio PostgreSQL (Hangfire):** sem um serviço a mais para manter, e com painel, novas tentativas e agendamento prontos.
- **Painel do Hangfire sem login, só no computador:** a porta abre apenas para `127.0.0.1`. No ar não há painel: as tarefas rodam dentro da API, que não o publica.
- **`Newtonsoft.Json` 13 fixado:** o Hangfire aceita a versão 11, que tem uma falha de segurança conhecida; o projeto força a versão corrigida.
- **Token em cookie `httpOnly`**, gravado pelo servidor do Next: um script malicioso na página não consegue roubar o token.
- **Filtro global do EF Core** no lugar de `where TenantId` em cada consulta: um endpoint novo não tem como esquecer a separação.
- **Módulo desligado bloqueado na API:** o filtro `[ModuloAtivo]` responde 403 antes de o controller rodar.
- **Horário repetido barrado no banco:** a consulta da API dá a mensagem clara, e a exclusion constraint do PostgreSQL garante a regra mesmo com duas marcações ao mesmo tempo.
- **Datas em UTC na API, Brasília só na tela:** a API recebe e devolve instantes com fuso (`2026-12-22T17:00:00Z`), e uma só função do front converte para o horário de Brasília.
- **Calendário sem biblioteca:** a grade da semana é CSS Grid do Tailwind; as contas de data são funções pequenas e testadas.
- **Evento dentro do processo, sem fila:** o Pedido e o Financeiro moram na mesma API, então o evento chama quem reage na hora, dentro da mesma transação. Uma fila (ou outro serviço) só faria sentido com os módulos em processos separados.
- **Mensalidade como regra, mês como lançamento:** mudar o valor ou desativar vale para os próximos meses, sem reescrever o que já foi lançado.
- **Somas no banco, desenho na tela:** o painel faz `GROUP BY` com `SUM` e `COUNT` no PostgreSQL pelo EF Core (sem Dapper: nenhuma consulta ficou complicada), e o navegador recebe só uns 30 números por gráfico.
- **Cache na memória da API (`IMemoryCache`), não Redis:** com uma API só, basta; com várias, cada uma teria o seu, e o pior caso é calcular de novo.
- **Ocupação com horário fixo (8h às 20h, segunda a sábado):** o sistema ainda não tem horário de funcionamento por empresa; quando tiver, a conta troca num lugar só.
- **Histórico de exemplo sorteado com semente fixa:** o mesmo `Random(semente)` gera sempre as mesmas vendas e aulas, então o teste dos exemplos confere números estáveis.
- **Limite do plano calculado na hora, sem desligar nada:** o fim do Pro não apaga nem desliga módulos no banco; a regra decide o que vale a cada chamada, e pagar de novo devolve tudo.
- **Webhook que busca o estado atual:** o Stripe não garante a ordem dos avisos, então o aviso só diz "algo mudou nesta assinatura" e a API pergunta ao Stripe como ela está agora.
- **Preço na sessão de checkout (`price_data`):** nada a cadastrar no painel do Stripe para rodar o projeto. A API se recusa a subir com uma chave `sk_live_`.
- **Regras de negócio na entidade:** `Pedido`, `Convite`, `Agendamento`, `Lancamento`, `Mensalidade` e `Perfil.PodeRemover` guardam as regras, com testes de unidade sem banco.
- **Estoque como soma de movimentos** e **preço do dia no item** do pedido.
- **Dinheiro em `decimal`**, arredondado em centavos no item. No front, o total é calculado em números inteiros.
- **Produtos travados antes de gravar o pedido:** gravar o item já põe uma trava leve na linha do produto (a chave estrangeira). Travando para a baixa só depois, duas vendas do mesmo produto ao mesmo tempo esperavam uma pela outra (deadlock). Agora a ordem é: travar os produtos, gravar o pedido, baixar o estoque.
- **Renovação da demo numa transação só:** o `TRUNCATE` das tabelas e a criação dos exemplos acontecem juntos. Se algo falhar, o banco fica como estava, nunca vazio pela metade. As tabelas vêm do catálogo do PostgreSQL, então uma tabela nova entra sem mudar o código, e o esquema do Hangfire fica de fora.
- **Senha da demo só no servidor do Next:** o botão manda só o email, de uma lista fixa de quatro Donos. A rota nunca vira um jeito de entrar como o administrador.
- **Logs sem o caminho da requisição:** o log grava o modelo da rota (`/api/v1/convites/{token}`), nunca o endereço com o token do convite ou da senha nova.
- **Erro inesperado** registrado no log e devolvido como 500 sem detalhes da exceção.
- **Segredos fora do código:** `.env` e `appsettings.Development.json` ficam fora do Git. O repositório só tem modelos com valores falsos ou de teste.

## Stack

| Parte | Tecnologias |
| --- | --- |
| API | ASP.NET Core (.NET 10), EF Core, FluentValidation, JWT, Scalar (OpenAPI), Serilog |
| Tarefas e e-mail | Hangfire (fila no PostgreSQL), MailKit, Mailpit |
| Pagamento | Stripe em modo de teste (Stripe.net, Stripe CLI no Docker) |
| Banco | PostgreSQL 17 |
| Front | Next.js 16, React 19, TypeScript, Tailwind CSS, shadcn/ui, TanStack Query, Recharts |
| Testes | xUnit, FluentAssertions, Bogus, WebApplicationFactory, Testcontainers, Vitest, Playwright |
| Infra | Docker, docker compose, GitHub Actions; no ar: Vercel, Render e Neon |
