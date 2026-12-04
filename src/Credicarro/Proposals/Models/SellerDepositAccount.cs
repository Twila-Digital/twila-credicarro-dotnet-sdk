using Credicarro.Internal;

namespace Credicarro.Proposals.Models;

/// <summary>
/// Conta de recebimento do vendedor da intermediação (<c>POST v2/proposal/{id}/seller/deposit-account</c>).
/// O titular é o CPF do vendedor pessoa física ou um CNPJ, no caso do lojista. Enviar de novo substitui a conta anterior.
/// </summary>
/// <param name="HolderDocument">CPF ou CNPJ do titular, até 18 caracteres (<c>documentoTitular</c>).</param>
/// <param name="BankCode">Código do banco (COMPE) com 3 dígitos (<c>codigoBanco</c>).</param>
/// <param name="Branch">Agência, até 4 dígitos, sem o dígito (<c>agencia</c>).</param>
/// <param name="BranchDigit">Dígito da agência, número ou X (<c>digitoAgencia</c>).</param>
/// <param name="AccountNumber">Conta, de 4 a 13 dígitos, sem o dígito (<c>conta</c>).</param>
/// <param name="AccountDigit">Dígito da conta, número ou X (<c>digitoConta</c>).</param>
/// <param name="AccountType">Tipo da conta (<c>tipoConta</c>).</param>
public sealed record SellerDepositAccount(
    string HolderDocument,
    string BankCode,
    string Branch,
    string BranchDigit,
    string AccountNumber,
    string AccountDigit,
    DepositAccountType AccountType)
{
    public override string ToString() =>
        $"SellerDepositAccount {{ HolderDocument = {Masking.Document(HolderDocument)}, BankCode = {Masking.Hidden}, Branch = {Masking.Hidden}, BranchDigit = {Masking.Hidden}, AccountNumber = {Masking.Hidden}, AccountDigit = {Masking.Hidden}, AccountType = {AccountType} }}";
}
