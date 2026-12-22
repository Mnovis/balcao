using Api.Balcao.Application.DTOs;
using Api.Balcao.Application.Helpers;
using Api.Balcao.Application.Interfaces;
using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Enums;
using Api.Balcao.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace Api.Balcao.Application.Services
{
    /// <summary>
    /// Cria as quatro empresas de exemplo do portfólio, cada uma com o seu Dono e os seus clientes.
    /// Só roda com o banco vazio e quando a configuração Banco:CriarDadosDeExemplo estiver ligada.
    /// </summary>
    public partial class DadosDeExemplo(IContaService contaService, DataContext dataContext)
    {
        private record Exemplo(string Empresa, string Segmento, string Dono, string Email, string[] Clientes);

        private static readonly Exemplo[] Empresas =
        [
            new("Tijolo", "Hamburgueria", "Rafael Tijolo", "dono@tijolo.test",
            [
                "Ana Souza;(21) 98123-4501;ana.souza@email.test;Sem cebola no lanche",
                "Bruno Lima;(21) 98123-4502;;Pede sempre o combo duplo",
                "Carla Mendes;(21) 98123-4503;carla.mendes@email.test;",
                "Diego Rocha;(21) 98123-4504;;Retira no balcão",
                "Elisa Martins;(21) 98123-4505;elisa.martins@email.test;Alergia a amendoim",
                "Fábio Nunes;(21) 98123-4506;;",
            ]),
            new("Anilha", "Academia", "Juliana Anilha", "dona@anilha.test",
            [
                "Gabriel Alves;(21) 99234-5601;gabriel.alves@email.test;Treino de força, manhã",
                "Helena Duarte;(21) 99234-5602;helena.duarte@email.test;Pilates às terças e quintas",
                "Igor Pacheco;(21) 99234-5603;;Plano anual",
                "Joana Freitas;(21) 99234-5604;joana.freitas@email.test;",
                "Lucas Barros;(21) 99234-5605;;Recuperação de lesão no joelho",
                "Marina Teixeira;(21) 99234-5606;marina.teixeira@email.test;Turma das 19h",
                "Nicolas Prado;(21) 99234-5607;;",
            ]),
            new("Prumo Materiais de Construção", "Material de construção", "Sérgio Prumo", "dono@prumo.test",
            [
                "Construtora Viga Forte;(21) 3456-7801;compras@vigaforte.test;Faturamento em 30 dias",
                "Otávio Ribeiro;(21) 98345-6702;;Reforma da cozinha",
                "Patrícia Gomes;(21) 98345-6703;patricia.gomes@email.test;Entrega só pela manhã",
                "Roberto Pedreiro;(21) 98345-6704;;Indica clientes",
                "Simone Azevedo;(21) 98345-6705;simone.azevedo@email.test;",
            ]),
            new("Chave Certa Imóveis", "Imobiliária", "Laura Chave", "dona@chavecerta.test",
            [
                "Tiago Moreira;(21) 99456-7801;tiago.moreira@email.test;Procura 2 quartos na Tijuca",
                "Úrsula Campos;(21) 99456-7802;;Quer vender apartamento em Botafogo",
                "Vinícius Cardoso;(21) 99456-7803;vinicius.cardoso@email.test;Aluguel até R$ 3.000",
                "Wanda Lopes;(21) 99456-7804;wanda.lopes@email.test;Visita marcada aos sábados",
                "Yuri Castro;(21) 99456-7805;;",
                "Zélia Fonseca;(21) 99456-7806;zelia.fonseca@email.test;Casa com quintal",
            ]),
        ];

        public async Task CriarAsync(string senha, string? senhaDoAdmin)
        {
            //Banco com qualquer empresa já cadastrada: não mexe em nada
            if (await dataContext.Set<Empresa>().AnyAsync()) return;

            await CriarEmpresasAsync(senha, senhaDoAdmin);
        }

        /// <summary>
        /// Cria as quatro empresas sem olhar se o banco está vazio. Usado direto só pelo teste dos dados de exemplo.
        /// </summary>
        public async Task CriarEmpresasAsync(string senha, string? senhaDoAdmin)
        {
            var contas = new Dictionary<string, CriarContaResponse>();

            foreach (var exemplo in Empresas)
            {
                //Semente fixa por empresa: o histórico sorteado sai igual em toda subida
                var sorteio = new Random(Array.IndexOf(Empresas, exemplo) + 1);

                //Usa o mesmo caminho do cadastro real: validação, slug e senha com hash
                var conta = await contaService.CriarConta(
                    new CriarContaRequest(exemplo.Empresa, exemplo.Segmento, exemplo.Dono, exemplo.Email, senha));
                contas[exemplo.Email] = conta;

                var clientes = new Dictionary<string, Guid>();

                foreach (var linha in exemplo.Clientes)
                {
                    var campos = linha.Split(';');

                    //Sem login, o TenantId precisa ser informado pelo código do servidor
                    var cliente = new Cliente
                    {
                        TenantId = conta.empresaId,
                        Nome = campos[0],
                        Telefone = campos[1],
                        Email = campos[2] == "" ? null : campos[2],
                        Observacoes = campos[3] == "" ? null : campos[3],
                        //Cadastrados ao longo dos últimos 60 dias: o painel mostra clientes novos por dia
                        DataCadastro = DateTime.UtcNow.AddDays(-sorteio.Next(1, 61)).AddMinutes(-sorteio.Next(0, 600)),
                    };
                    dataContext.Add(cliente);
                    clientes[cliente.Nome] = cliente.Id;
                }

                //Cada segmento usa módulos diferentes (detalhes em DadosDeExemplo.Pedidos.cs, .Agenda.cs e .Financeiro.cs).
                //A conta nasce no Grátis com tudo desligado: Tijolo, Prumo e Anilha ganham o Pro de cortesia,
                //e a Chave Certa fica no Grátis, com os 2 módulos que ele permite.
                var lancamentos = new Lancamentos(dataContext, conta.empresaId);
                var caixa = new Caixa(dataContext, conta.empresaId);
                var horarios = new Horarios(dataContext, conta.empresaId);
                switch (exemplo.Email)
                {
                    case "dono@tijolo.test":
                        CriarHamburgueria(lancamentos, clientes, sorteio); CriarCaixaDaHamburgueria(caixa);
                        lancamentos.ProDeCortesia(); lancamentos.Ligar(Modulo.Pedidos, Modulo.Estoque, Modulo.Financeiro, Modulo.Relatorios); break;
                    case "dono@prumo.test":
                        CriarLojaDeMaterial(lancamentos, clientes, sorteio); CriarCaixaDaLojaDeMaterial(caixa);
                        lancamentos.ProDeCortesia(); lancamentos.Ligar(Modulo.Pedidos, Modulo.Estoque, Modulo.Financeiro, Modulo.Relatorios); break;
                    case "dona@anilha.test":
                        CriarAcademia(horarios, clientes, sorteio); CriarCaixaDaAcademia(caixa, clientes);
                        lancamentos.ProDeCortesia(); lancamentos.Ligar(Modulo.Agenda, Modulo.Financeiro, Modulo.Relatorios); break;
                    case "dona@chavecerta.test":
                        CriarImobiliaria(horarios, clientes, sorteio); CriarCaixaDaImobiliaria(caixa, clientes);
                        lancamentos.Ligar(Modulo.Agenda, Modulo.Financeiro); break;
                }
            }

            //Gerente, atendentes e quem está em duas empresas (DadosDeExemplo.Equipe.cs)
            await CriarEquipesAsync(senha, contas);

            //Quem cuida da plataforma: entra sem empresa e só vê a lista de empresas (tela /admin).
            //A senha é outra: a dos exemplos é pública no README. Sem ela, o administrador não é criado.
            if (!string.IsNullOrWhiteSpace(senhaDoAdmin))
            {
                dataContext.Add(new Usuario
                {
                    Nome = "Administrador do Balcão",
                    Email = "admin@balcao.test",
                    Senha = SenhaHelper.GerarHash(senhaDoAdmin),
                    AdministradorPlataforma = true
                });
            }

            await dataContext.SaveChangesAsync();
        }
    }
}
