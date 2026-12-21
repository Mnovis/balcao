using Api.Balcao.Application.Helpers;
using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Enums;
using Api.Balcao.Infrastructure.Contexts;

namespace Api.Balcao.Application.Services
{
    /// <summary>
    /// Agenda de exemplo: a Anilha (academia) com aulas por professor e a Chave Certa (imobiliária)
    /// com visitas por imóvel. Os dias contam a partir de hoje, para a semana atual sempre ter horários.
    /// Gravados direto no banco: nenhum lembrete vai para a fila.
    /// </summary>
    public partial class DadosDeExemplo
    {
        private static void CriarAcademia(Horarios h, Dictionary<string, Guid> clientes, Random sorteio)
        {
            var marcos = h.Recurso("Prof. Marcos (musculação)", TipoRecurso.Profissional);
            var livia = h.Recurso("Profa. Lívia (pilates)", TipoRecurso.Profissional);
            var sala = h.Recurso("Sala de avaliação", TipoRecurso.Sala);

            //Do dia -60 ao -4, de segunda a sábado: a ocupação do painel tem histórico, e a semana atual fica como abaixo
            h.Historico(sorteio, marcos, [.. clientes.Values], porDia: (3, 7), primeiraHora: 6, ultimaHora: 20);
            h.Historico(sorteio, livia, [.. clientes.Values], porDia: (2, 4), primeiraHora: 7, ultimaHora: 20);
            h.Historico(sorteio, sala, [.. clientes.Values], porDia: (0, 2), primeiraHora: 8, ultimaHora: 17, minutos: 45);

            h.Marcar(clientes["Gabriel Alves"], marcos, dia: -2, hora: 7);
            h.Marcar(clientes["Gabriel Alves"], marcos, dia: 0, hora: 7);
            h.Marcar(clientes["Lucas Barros"], marcos, dia: 1, hora: 10, observacoes: "Fortalecimento do joelho, sem impacto");
            h.Marcar(clientes["Gabriel Alves"], marcos, dia: 2, hora: 7);
            h.Marcar(clientes["Igor Pacheco"], marcos, dia: 3, hora: 18);
            h.Marcar(clientes["Nicolas Prado"], marcos, dia: 5, hora: 9);
            h.Marcar(clientes["Gabriel Alves"], marcos, dia: 7, hora: 7);

            h.Marcar(clientes["Helena Duarte"], livia, dia: -1, hora: 19);
            h.Marcar(clientes["Helena Duarte"], livia, dia: 1, hora: 19);
            h.Marcar(clientes["Marina Teixeira"], livia, dia: 2, hora: 19);
            h.Marcar(clientes["Joana Freitas"], livia, dia: 4, hora: 8);
            h.Marcar(clientes["Marina Teixeira"], livia, dia: 6, hora: 19, observacoes: "Avisou que vai viajar", cancelado: true);

            h.Marcar(clientes["Joana Freitas"], sala, dia: -3, hora: 9, minutos: 45, observacoes: "Avaliação física inicial");
            h.Marcar(clientes["Igor Pacheco"], sala, dia: 3, hora: 9, minutos: 45);
            h.Marcar(clientes["Marina Teixeira"], sala, dia: 8, hora: 9, minutos: 45, observacoes: "Reavaliação de 3 meses");
        }

        private static void CriarImobiliaria(Horarios h, Dictionary<string, Guid> clientes, Random sorteio)
        {
            var tijuca = h.Recurso("Apto 2 quartos, Tijuca", TipoRecurso.Imovel);
            var recreio = h.Recurso("Casa 3 quartos, Recreio", TipoRecurso.Imovel);
            var centro = h.Recurso("Sala comercial, Centro", TipoRecurso.Imovel);

            //Visitas do dia -60 ao -4, de segunda a sábado
            h.Historico(sorteio, tijuca, [.. clientes.Values], porDia: (0, 2), primeiraHora: 9, ultimaHora: 17);
            h.Historico(sorteio, recreio, [.. clientes.Values], porDia: (0, 2), primeiraHora: 9, ultimaHora: 17, minutos: 90);
            h.Historico(sorteio, centro, [.. clientes.Values], porDia: (0, 1), primeiraHora: 9, ultimaHora: 17);

            h.Marcar(clientes["Tiago Moreira"], tijuca, dia: -1, hora: 10, observacoes: "Gostou e pediu uma proposta");
            h.Marcar(clientes["Vinícius Cardoso"], tijuca, dia: 1, hora: 18);
            h.Marcar(clientes["Tiago Moreira"], tijuca, dia: 4, hora: 10, observacoes: "Segunda visita, com a esposa");

            h.Marcar(clientes["Zélia Fonseca"], recreio, dia: 2, hora: 15, minutos: 90);
            h.Marcar(clientes["Yuri Castro"], recreio, dia: 3, hora: 11, cancelado: true);
            h.Marcar(clientes["Wanda Lopes"], recreio, dia: 5, hora: 10);

            h.Marcar(clientes["Yuri Castro"], centro, dia: 6, hora: 14);
        }

        private sealed class Horarios(DataContext dataContext, Guid tenantId)
        {
            private readonly DateTime _agora = DateTime.UtcNow;

            //Meia-noite de hoje em Brasília. Somar 3 horas leva o horário de Brasília (UTC-3) para UTC.
            private readonly DateTime _hojeEmBrasilia = HorarioDeBrasilia.Converter(DateTime.UtcNow).Date;

            public Recurso Recurso(string nome, TipoRecurso tipo)
            {
                var recurso = new Recurso { TenantId = tenantId, Nome = nome, Tipo = tipo };
                dataContext.Add(recurso);
                return recurso;
            }

            /// <summary>
            /// Horários sorteados do dia -60 ao -4, de segunda a sábado, cada um começando numa hora cheia
            /// (nunca dois no mesmo recurso ao mesmo tempo). 1 em 12 é cancelado.
            /// </summary>
            public void Historico(Random sorteio, Recurso recurso, Guid[] clientes, (int Minimo, int Maximo) porDia, int primeiraHora, int ultimaHora, int minutos = 60)
            {
                for (var dia = -60; dia <= -4; dia++)
                {
                    if (_hojeEmBrasilia.AddDays(dia).DayOfWeek == DayOfWeek.Sunday) continue;

                    //Um horário de 90 minutos ocupa 2 horas cheias: as horas sorteadas andam de 2 em 2
                    var passo = (minutos + 59) / 60;
                    var horas = Enumerable.Range(0, (ultimaHora - primeiraHora) / passo + 1).Select(i => primeiraHora + i * passo).OrderBy(_ => sorteio.Next())
                        .Take(sorteio.Next(porDia.Minimo, porDia.Maximo + 1));
                    foreach (var hora in horas)
                    {
                        Marcar(clientes[sorteio.Next(clientes.Length)], recurso, dia, hora, minutos, cancelado: sorteio.Next(12) == 0);
                    }
                }
            }

            //O que já terminou fica concluído; o resto, marcado (ou cancelado, se pedido)
            public void Marcar(Guid clienteId, Recurso recurso, int dia, int hora, int minutos = 60, string? observacoes = null, bool cancelado = false)
            {
                var inicio = DateTime.SpecifyKind(_hojeEmBrasilia.AddDays(dia).AddHours(hora + 3), DateTimeKind.Utc);
                var fim = inicio.AddMinutes(minutos);

                dataContext.Add(new Agendamento
                {
                    TenantId = tenantId,
                    ClienteId = clienteId,
                    RecursoId = recurso.Id,
                    Inicio = inicio,
                    Fim = fim,
                    Observacoes = observacoes,
                    Status = cancelado ? StatusAgendamento.Cancelado : fim <= _agora ? StatusAgendamento.Concluido : StatusAgendamento.Marcado,
                    DataCadastro = inicio.AddDays(-3) < _agora ? inicio.AddDays(-3) : _agora
                });
            }
        }
    }
}
