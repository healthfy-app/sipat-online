using Npgsql;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Tenancy.Application.Partners;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

/// <summary>
/// The index that keeps one demonstration per partner (migration AddPartnerDemoIndex). An update it refuses is answered as
/// <see cref="PartnerErrors.DemoExists"/>, never as an error of the server.
/// </summary>
internal static class PartnerDemoIndex
{
    public const string Name = "IX_Tenants_PartnerDemo";

    /// <summary>Sends the update, and turns the refusal of this index into the partner's error; any other failure goes up as it was.</summary>
    public static async Task<Result<Done>> SaveAsync(Func<Task> update)
    {
        try
        {
            await update();
            return Done.Success;
        }
        catch (PostgresException exception) when (exception.IsUniqueViolation(Name))
        {
            // the transaction around it is undone by who opened it
            return PartnerErrors.DemoExists;
        }
    }
}
