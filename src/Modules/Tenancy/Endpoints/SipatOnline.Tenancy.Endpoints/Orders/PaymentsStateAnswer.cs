using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Endpoints.Orders;

/// <summary>The ways to pay, as the site asks for them: nothing else of the account ever comes along.</summary>
internal sealed record PaymentsStateAnswer(bool On, bool Pix, bool Boleto, bool Test, bool Card)
{
    public static PaymentsStateAnswer Of(PaymentsState state) => new(state.On, state.Pix, state.Boleto, state.Test, state.Card);
}
