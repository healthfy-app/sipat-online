using SipatOnline.Learning.Application.Audiences;
using SipatOnline.Learning.Application.Distribution;

namespace SipatOnline.Application.UnitTests.Learning;

public sealed class AudienceLeavingTests
{
    private static readonly Guid SaoPaulo = Guid.NewGuid();
    private static readonly Guid Minas = Guid.NewGuid();
    private static readonly Guid Ana = Guid.NewGuid();
    private static readonly Guid Bruno = Guid.NewGuid();
    private static readonly Guid OfSaoPaulo = Guid.NewGuid();
    private static readonly Guid OfEveryone = Guid.NewGuid();

    private static readonly IReadOnlyDictionary<Guid, TrainingAudience> Audiences = new Dictionary<Guid, TrainingAudience>
    {
        [OfSaoPaulo] = new([new AudienceTarget(SaoPaulo, null)]),
        [OfEveryone] = TrainingAudience.Everyone
    };

    [Fact]
    public void Who_moves_out_of_a_unit_leaves_only_the_trainings_of_that_unit()
    {
        var current = new Dictionary<Guid, PlacedParticipant> { [Ana] = new(Ana, Minas, null) };

        var leaving = AudienceLeaving.AfterMoves([(Ana, SaoPaulo, null)], current, Audiences);

        Assert.Equal([(Ana, OfSaoPaulo)], leaving);
    }

    [Fact]
    public void Who_is_no_longer_in_the_company_or_stays_in_the_audience_leaves_nothing()
    {
        var current = new Dictionary<Guid, PlacedParticipant> { [Ana] = new(Ana, SaoPaulo, Guid.NewGuid()) };

        var leaving = AudienceLeaving.AfterMoves([(Ana, SaoPaulo, null), (Bruno, SaoPaulo, null)], current, Audiences);

        Assert.Empty(leaving);
    }

    [Fact]
    public void A_narrower_audience_leaves_out_who_it_no_longer_names()
    {
        PlacedParticipant[] people = [new(Ana, SaoPaulo, null), new(Bruno, Minas, null)];

        var leaving = AudienceLeaving.AfterAudienceChange(people, OfSaoPaulo, TrainingAudience.Everyone, Audiences[OfSaoPaulo]);

        Assert.Equal([(Bruno, OfSaoPaulo)], leaving);
    }

    [Fact]
    public void Nobody_leaves_an_audience_that_grew()
    {
        PlacedParticipant[] people = [new(Ana, SaoPaulo, null), new(Bruno, Minas, null)];

        Assert.Empty(AudienceLeaving.AfterAudienceChange(people, OfSaoPaulo, Audiences[OfSaoPaulo], TrainingAudience.Everyone));
    }
}
