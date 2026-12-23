using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Certificates;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Application.UnitTests.Learning.Certificates;

public sealed class CertificateDecorationTests
{
    private static readonly CertificateLogo Old = new([1], "image/png");
    private static readonly CertificateLogo New = new([2], "image/png");
    private readonly CertificateScene scene = new();

    [Fact]
    public async Task What_it_was_issued_with_stays_and_its_empty_places_take_the_pictures_of_now()
    {
        var issued = Keep(new(Old, null, null));
        scene.Templates.Current = new(Guid.NewGuid(), new(New, New, null));

        var drawn = await scene.Decoration.OfAsync(Guid.NewGuid(), issued.Id, CancellationToken.None);

        Assert.Equal(new CertificateTemplate(Old, New, null), drawn.Template);
        Assert.True(drawn.CompletedLater);
    }

    [Fact]
    public async Task Nothing_changes_when_there_is_nothing_to_add()
    {
        var full = Keep(new(Old, Old, Old));
        var partial = Keep(new(Old, null, null));
        scene.Templates.Current = new(Guid.NewGuid(), new(New, null, null));

        Assert.Equal(new DrawnPictures(full.Pictures, false), await scene.Decoration.OfAsync(Guid.NewGuid(), full.Id, CancellationToken.None));
        Assert.Equal(new DrawnPictures(partial.Pictures, false), await scene.Decoration.OfAsync(Guid.NewGuid(), partial.Id, CancellationToken.None));
    }

    [Fact]
    public async Task Without_the_personalized_certificate_in_the_plan_nothing_is_added()
    {
        var onSilver = new CertificateScene { Plan = CompanyPlan.Prata };
        onSilver.Templates.Current = new(Guid.NewGuid(), new(New, New, New));

        Assert.Equal(new DrawnPictures(null, false), await onSilver.Decoration.OfAsync(Guid.NewGuid(), null, CancellationToken.None));
    }

    private StoredCertificateTemplate Keep(CertificateTemplate pictures)
    {
        var template = new StoredCertificateTemplate(Guid.NewGuid(), pictures);
        scene.Templates.Before.Add(template);
        return template;
    }
}
