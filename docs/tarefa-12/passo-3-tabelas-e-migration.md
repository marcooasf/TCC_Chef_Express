# Tarefa 12, passo 3: as tabelas e a migration (Infrastructure)

Base: branch `marco/pedidos`, com os passos 1 e 2 feitos (commit acad0f8). 184 testes passando.

## O que entra neste passo

- Três configurações novas do EF Core em `backend/src/ChefExpress.Infrastructure/Persistence/Configurations/`: `OrderConfiguration.cs`, `OrderMessageConfiguration.cs` e `OrderProposalConfiguration.cs`, no mesmo formato das do Gabriel (`AvailableDateConfiguration`, `UserConfiguration`).
- Um `DbSet<Order>` no `AppDbContext`.
- A migration `AddOrders`, criada com `dotnet ef`.
- No README, as três tabelas novas na seção "Banco de dados".

Sem rotas e sem services: isso é a tarefa 13.

## 1. As configurações

### `orders`

```csharp
internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("orders");
        builder.HasKey(o => o.Id);

        // Quem pediu e pra quem. Restrict: pedido é histórico (e a avaliação da tarefa 16 depende dele),
        // então o banco não deixa apagar um usuário ou perfil que tenha pedidos.
        builder.HasOne(o => o.Client).WithMany().HasForeignKey(o => o.ClientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(o => o.Professional).WithMany().HasForeignKey(o => o.ProfessionalProfileId).OnDelete(DeleteBehavior.Restrict);

        builder.Property(o => o.Date).HasColumnType("date").IsRequired();

        // Enums como texto, igual ao Role do usuário: fica legível no banco ("AwaitingProposal", "Evening").
        builder.Property(o => o.Period).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(o => o.ServiceType).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(o => o.ServiceMode).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(o => o.Status).HasConversion<string>().HasMaxLength(20).IsRequired();

        builder.Property(o => o.Description).HasMaxLength(Order.DescriptionMaxLength).IsRequired();
        builder.Property(o => o.CloseReason).HasMaxLength(Order.CloseReasonMaxLength);

        // Mensagens e propostas só existem dentro do pedido.
        builder.HasMany(o => o.Messages).WithOne().HasForeignKey(m => m.OrderId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(o => o.Proposals).WithOne().HasForeignKey(p => p.OrderId).OnDelete(DeleteBehavior.Cascade);

        // Calculado a partir das propostas: não é coluna.
        builder.Ignore(o => o.CurrentProposal);

        // "Meus pedidos" do cliente, mais recentes primeiro.
        builder.HasIndex(o => new { o.ClientId, o.CreatedAt });
        // Pedidos do chef e "outros pedidos do mesmo dia e período" (tarefa 15).
        builder.HasIndex(o => new { o.ProfessionalProfileId, o.Date });
        builder.HasIndex(o => o.Status);
    }
}
```

O `Period` usa o mesmo `DayPeriods` da agenda, que é um enum de "flags" (no `available_dates` ele é guardado como número, porque um dia pode ter vários períodos). No pedido é sempre um período só (o `Order.Create` garante), então dá pra guardar como texto, como os outros enums do pedido.

### `order_messages`

```csharp
builder.ToTable("order_messages");
builder.HasKey(m => m.Id);
builder.Property(m => m.Text).HasMaxLength(OrderMessage.TextMaxLength).IsRequired();
builder.Property(m => m.SentAt).IsRequired();

// O autor é um usuário. Restrict pelo mesmo motivo do pedido.
builder.HasOne<User>().WithMany().HasForeignKey(m => m.AuthorId).OnDelete(DeleteBehavior.Restrict);

// A conversa carrega em ordem.
builder.HasIndex(m => new { m.OrderId, m.SentAt });
```

### `order_proposals`

```csharp
builder.ToTable("order_proposals");
builder.HasKey(p => p.Id);

builder.Property(p => p.Hours).HasPrecision(4, 1);            // até 999,9; a regra limita a 24
builder.Property(p => p.Ingredients).HasMaxLength(OrderProposal.IngredientsMaxLength).IsRequired();

// Dinheiro: decimal(10,2), igual ao BasePrice do perfil.
builder.Property(p => p.ServicePrice).HasPrecision(10, 2);
builder.Property(p => p.ClientFee).HasPrecision(10, 2);
builder.Property(p => p.ProfessionalFee).HasPrecision(10, 2);
builder.Property(p => p.ClientFeeMinimum).HasPrecision(10, 2);
builder.Property(p => p.ProfessionalFeeMinimum).HasPrecision(10, 2);

// Percentual como fração (0,05 = 5%), com 4 casas pra aceitar algo como 2,75% (0,0275).
builder.Property(p => p.ClientFeePercent).HasPrecision(5, 4);
builder.Property(p => p.ProfessionalFeePercent).HasPrecision(5, 4);

builder.Property(p => p.Status).HasConversion<string>().HasMaxLength(20).IsRequired();

// Contas feitas na hora (valor + taxa), sem coluna.
builder.Ignore(p => p.ClientTotal);
builder.Ignore(p => p.ProfessionalNet);

builder.HasIndex(p => new { p.OrderId, p.SentAt });
```

### Convenções que já valem sozinhas

Duas coisas que o Gabriel deixou no `AppDbContext` e que os pedidos aproveitam sem configurar nada:

- **Ids gerados no código** (`ValueGeneratedNever` pra toda classe que herda de `Entity`). O comentário dele já cita justamente "uma mensagem do pedido": sem isso, uma mensagem nova num pedido já salvo virava `UPDATE` e o `SaveChanges` falhava.
- **`DateTime` em UTC** (`CreatedAt`, `UpdatedAt`, `SentAt`, `RespondedAt`).

## 2. A migration

Dentro da pasta `backend`, com `-c Release` (a pasta de Debug fica travada quando a API roda pelo Rider):

```
dotnet ef migrations add AddOrders -p src/ChefExpress.Infrastructure -s src/ChefExpress.Api -o Persistence/Migrations --configuration Release
```

Ela só cria as três tabelas novas, com as chaves e os índices. Não mexe nas tabelas que já existem.

Pra conferir que o modelo e a migration batem:

```
dotnet ef migrations has-pending-model-changes -p src/ChefExpress.Infrastructure -s src/ChefExpress.Api --configuration Release
```

E pra aplicar no MariaDB de desenvolvimento e olhar as tabelas criadas:

```
dotnet ef database update -p src/ChefExpress.Infrastructure -s src/ChefExpress.Api --configuration Release
```

Se precisar desfazer: `dotnet ef database update AddProfilePhoto` (volta pra migration anterior) e `dotnet ef migrations remove`.

## 3. Testes deste passo

No `PersistenceConventionsTests.cs` (do Gabriel, sem banco), dois testes novos:

| Teste | O que confere |
|---|---|
| `Message_and_proposal_added_to_a_saved_order_are_inserted` | Mensagem e proposta novas num pedido "já salvo" viram `INSERT` (o caso que o comentário do `AppDbContext` cita) |
| `Order_enums_are_stored_as_text_and_money_with_two_decimals` | Status, período, tipo e modalidade como texto; valores com `decimal(10,2)`, horas com `decimal(4,1)` e percentuais com `decimal(5,4)`; `CurrentProposal`, `ClientTotal` e `ProfessionalNet` não viram colunas |

E de verdade no MariaDB: aplicar a migration, conferir as três tabelas com `SHOW CREATE TABLE` (colunas, chaves estrangeiras com `RESTRICT` e `CASCADE`, índices) e gravar e ler um pedido completo (pedido, proposta, mensagem) por um teste rápido, apagando depois.

No fim, dentro da pasta `backend`: `dotnet test` e `dotnet format --verify-no-changes --exclude src/ChefExpress.Infrastructure/Persistence/Migrations`.

## Decisões deste passo

- **Excluir conta fica fora do MVP.** Por isso o `Restrict` nas chaves do pedido não atrapalha: hoje não existe rota de excluir conta, e ele só protege o histórico. Quando a exclusão entrar, a ideia combinada é cancelar os pedidos em aberto do usuário (e não apagar pedidos), mantendo o histórico.
- Percentual da taxa guardado como fração do valor do serviço (0,05 = 5%).

## Resultado

- Migration `AddOrders` criada com `dotnet ef`; ela só cria as três tabelas novas. O `has-pending-model-changes` confirma que o modelo e a migration batem.
- 186 testes passando (2 novos), `dotnet format` ok.
- Aplicada no MariaDB de desenvolvimento. `SHOW CREATE TABLE` confere colunas, índices e chaves.
- Gravado e lido de verdade, com a Carla e a Ana das contas de teste: pedido, duas mensagens, proposta recusada, segunda proposta aceita (percentual de 2,75% guardado com as 4 casas), datas voltando em UTC. Apagar o pedido apagou as mensagens e as propostas junto. O pedido de teste foi apagado no fim, e nenhum período da agenda da Ana ficou reservado (o teste parou antes do pagamento).
