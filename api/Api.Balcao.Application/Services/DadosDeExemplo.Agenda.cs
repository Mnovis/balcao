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
        private static void CriarAcademia(Horarios h, Dictionary<string, Guid> clientes)
        {
            var marcos = h.Recurso("Prof. Marcos (musculação)", TipoRecurso.Profissional);
            var livia = h.Recurso("Profa. Lívia (pilates)", TipoRecurso.Profissional);
            var sala = h.Recurso("Sala de avaliação", TipoRecurso.Sala);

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

        private static void CriarImobiliaria(Horarios h, Dictionary<string, Guid> clientes)
        {
            var tijuca = h.Recurso("Apto 2 quartos, Tijuca", TipoRecurso.Imovel);
            var recreio = h.Recurso("Casa 3 quartos, Recreio", TipoRecurso.Imovel);
            var centro = h.Recurso("Sala comercial, Centro", TipoRecurso.Imovel);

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
