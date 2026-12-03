# Tarefas 13 e 14, parte 1: a taxa

Plano aprovado em `plano.md`. Decisões que valem pra esta parte:

- A regra da taxa fica no Domain e os 4 números no `appsettings` (o jeito mais comum em .NET: configuração lida pelo padrão de opções, como o JWT e o mapa do Gabriel; a conta numa classe testável).
- O valor do serviço tem que ser maior que a taxa mínima do profissional.
- Cada lado vê só a própria taxa.

## 1. A regra (`Domain/Orders/ServiceFeeRule.cs`)

```csharp
/// Each side pays max(minimum, percent x service price).
/// The client pays theirs on top of the price; the professional's is taken from what they receive.
public sealed record ServiceFeeRule(
    decimal ClientPercent, decimal ClientMinimum, decimal ProfessionalPercent, decimal ProfessionalMinimum)
{
    // Devolve o ProposalFees da tarefa 12: as duas taxas e a regra usada, pra ficar salvo na proposta.
    public ProposalFees Calculate(decimal servicePrice) => new(
        Fee(servicePrice, ClientPercent, ClientMinimum),
        Fee(servicePrice, ProfessionalPercent, ProfessionalMinimum),
        ClientPercent, ClientMinimum, ProfessionalPercent, ProfessionalMinimum);

    // Lista o que está errado na configuração (percentual fora de 0 a 1, mínimo negativo).
    public IReadOnlyList<string> Problems() { ... }

    // Centavos arredondados "pra cima no meio" (0,005 vira 0,01), como se faz na mão.
    private static decimal Fee(decimal price, decimal percent, decimal minimum) =>
        Math.Max(minimum, Math.Round(price * percent, 2, MidpointRounding.AwayFromZero));
}
```

Por que no Domain? É regra de negócio pura (a decisão do README), sem banco nem configuração. Assim ela é testada sozinha, e a Application recebe a regra pronta, sem precisar de pacote novo pra ler configuração.

## 2. Os números (`Infrastructure/Orders/ServiceFeeOptions.cs` e `appsettings.json`)

```json
"ServiceFee": {
  "ClientPercent": 0.05,
  "ClientMinimum": 10.00,
  "ProfessionalPercent": 0.05,
  "ProfessionalMinimum": 5.00
}
```

```csharp
public sealed class ServiceFeeOptions
{
    public const string SectionName = "ServiceFee";
    // Os padrões são o exemplo do README: se a seção sumir do appsettings, a taxa continua a mesma.
    public decimal ClientPercent { get; init; } = 0.05m;
    ...

    // Número inválido na configuração: a API não sobe, com uma mensagem clara (igual à chave do JWT).
    public ServiceFeeRule ToRule() { ... throw new InvalidOperationException($"'ServiceFee' is invalid: ...") }
}
```

Registro no `DependencyInjection.cs` da Infrastructure: a regra é montada uma vez e registrada pronta.

```csharp
services.AddSingleton(services.AddSettings<ServiceFeeOptions>(configuration, ServiceFeeOptions.SectionName).ToRule());
```

Percentual guardado como fração (0,05 = 5%), como ficou decidido na tarefa 12. Pra mudar a taxa, basta mudar o `appsettings` (ou a variável de ambiente `ServiceFee__ClientPercent`, por exemplo). As propostas já enviadas não mudam, porque guardam as taxas e a regra do momento do envio.

## 3. Conferindo com o README

| Pedido | Cliente paga (taxa) | Profissional (taxa) |
|---|---|---|
| Marmitas, R$ 120 | R$ 10 (5% seria R$ 6: vale o mínimo) | R$ 6 |
| Jantar, R$ 400 | R$ 20 | R$ 20 |
| Casamento, R$ 8.000 | R$ 400 | R$ 400 |

## Testes

- `ServiceFeeRuleTests`: os três exemplos do README, os dois mínimos ao mesmo tempo (R$ 60), o arredondamento (R$ 150,30 dá R$ 7,52 pro chef), a regra copiada junto com as taxas e os números inválidos.
- `ServiceFeeOptionsTests`: os padrões são o exemplo do README; "5" no lugar de "0,05" impede a API de subir, com a mensagem citando `ServiceFee` e `ClientPercent`.
