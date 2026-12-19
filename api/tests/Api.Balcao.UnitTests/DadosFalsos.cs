using Api.Balcao.Domain.Entities;
using Bogus;

namespace Api.Balcao.UnitTests
{
    /// <summary>
    /// Gera entidades válidas com dados falsos em português (Bogus). Cada teste muda só o campo que quer testar.
    /// </summary>
    public static class DadosFalsos
    {
        public static Empresa Empresa() => new Faker<Empresa>("pt_BR")
            .RuleFor(e => e.Nome, f => f.Company.CompanyName())
            .RuleFor(e => e.Slug, f => f.Lorem.Slug(2))
            .RuleFor(e => e.Segmento, f => f.PickRandom("Hamburgueria", "Academia", "Material de construção", "Imobiliária"))
            .Generate();

        public static Usuario Usuario() => new Faker<Usuario>("pt_BR")
            .RuleFor(u => u.Nome, f => f.Name.FullName())
            .RuleFor(u => u.Email, f => f.Internet.Email())
            //o prefixo garante minúscula, maiúscula, número e caractere especial
            .RuleFor(u => u.Senha, f => f.Internet.Password(12, prefix: "aA1!"))
            .Generate();

        public static Cliente Cliente() => new Faker<Cliente>("pt_BR")
            .RuleFor(c => c.Nome, f => f.Name.FullName())
            .RuleFor(c => c.Telefone, f => f.Phone.PhoneNumber("(##) #####-####"))
            .RuleFor(c => c.Email, f => f.Internet.Email())
            .RuleFor(c => c.Observacoes, f => f.Lorem.Sentence())
            .Generate();

        public static Produto Produto() => new Faker<Produto>("pt_BR")
            .RuleFor(p => p.Nome, f => f.Commerce.ProductName())
            .RuleFor(p => p.Sku, f => f.Random.Replace("???-####"))
            .RuleFor(p => p.Preco, f => Math.Round(f.Random.Decimal(1, 500), 2))
            .RuleFor(p => p.Custo, f => Math.Round(f.Random.Decimal(0, 200), 2))
            .RuleFor(p => p.Unidade, f => f.PickRandom("un", "kg", "saco"))
            .RuleFor(p => p.EstoqueMinimo, f => f.Random.Int(0, 20))
            .RuleFor(p => p.ControlaEstoque, true)
            .Generate();
    }
}
