using CarStop.Domain.Common;

namespace CarStop.Domain.ValueObjects;

public sealed record BankAccountInfo
{
    public string Agencia { get; init; } = string.Empty;
    public string Conta { get; init; } = string.Empty;

    public BankAccountInfo()
    {
    }

    public BankAccountInfo(string agencia, string conta)
    {
        if (string.IsNullOrWhiteSpace(agencia) || string.IsNullOrWhiteSpace(conta))
        {
            throw new DomainValidationException("Agência e conta bancária são obrigatórias.");
        }

        Agencia = agencia.Trim();
        Conta = conta.Trim();
    }
}
