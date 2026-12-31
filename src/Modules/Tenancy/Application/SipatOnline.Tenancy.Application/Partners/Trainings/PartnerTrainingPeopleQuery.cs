using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Application.Partners.Trainings;

/// <summary>The people behind the two numbers of a training of the partner: everyone who received it, or only who finished it.</summary>
public sealed record PartnerTrainingPeopleQuery(Guid TrainingId, bool OnlyFinished, ListAsked List)
{
    /// <summary>Of who finished, the last to do it first; of everyone, first who has yet to.</summary>
    public ColumnOrder<PartnerTrainingPersonColumn> Order =>
        List.OrderOr(new ColumnOrder<PartnerTrainingPersonColumn>(PartnerTrainingPersonColumn.FinishedAt, OnlyFinished));
}
