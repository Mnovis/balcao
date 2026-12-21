using Api.Balcao.Domain.Entities;
using Api.Balcao.Domain.Interfaces;
using Api.Balcao.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace Api.Balcao.Infrastructure.Repositories
{
    public class UsuarioRepository(DataContext dataContext) : IUsuarioRepository
    {
        public async Task InserirAsync(Usuario usuario)
        {
            //Grava o usuário, os vínculos e as empresas novas ligadas a eles numa só transação
            await dataContext.AddAsync(usuario);
            await dataContext.SaveChangesAsync();
        }

        public async Task<Usuario?> ObterPorEmailAsync(string email)
        {
            return await ComVinculos().FirstOrDefaultAsync(u => u.Email == email);
        }

        public async Task<Usuario?> ObterPorIdAsync(Guid id)
        {
            return await ComVinculos().FirstOrDefaultAsync(u => u.Id == id);
        }

        //Usuário com as empresas e os papéis dele (login e troca de empresa)
        private IQueryable<Usuario> ComVinculos()
        {
            return dataContext.Set<Usuario>()
                .Include(u => u.Vinculos!).ThenInclude(v => v.Empresa)
                .Include(u => u.Vinculos!).ThenInclude(v => v.Perfil);
        }
    }
}
