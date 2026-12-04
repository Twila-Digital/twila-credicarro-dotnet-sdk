using Credicarro.Internal;

namespace Credicarro.Proposals.Models;

/// <summary>
/// Pedido de notificação do vendedor pela Credicarro (<c>POST v2/proposal/{id}/seller/notification</c>).
/// </summary>
/// <param name="PersonType">Tipo de pessoa do vendedor (<c>tipo_pessoa</c>).</param>
/// <param name="Email">E-mail do vendedor, que recebe o convite (<c>email</c>).</param>
/// <param name="PhoneNumber">Celular do vendedor no formato <c>+55 (DD) 99999-9999</c> (<c>celular</c>).</param>
public sealed record SellerNotificationRequest(SellerPersonType PersonType, string Email, string PhoneNumber)
{
    public override string ToString() =>
        $"SellerNotificationRequest {{ PersonType = {PersonType}, Email = {Masking.Hidden}, PhoneNumber = {Masking.Hidden} }}";
}
