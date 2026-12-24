using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore.Query;
using SipatOnline.Infrastructure.Persistence.Tenancy;
using SipatOnline.Tenancy.Application.Companies;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

/// <summary>What a save changes of a company's settings: only what differs from what was read goes to its column, and all of it when nothing was read.</summary>
internal sealed class CompanySettingsUpdate(CompanySettings? before, CompanySettings after)
{
    public bool Of<T>(Func<CompanySettings, T> setting) => before is null || !EqualityComparer<T>.Default.Equals(setting(before), setting(after));

    public void Write(UpdateSettersBuilder<TenantEntity> row)
    {
        Put(row, item => item.Key, item => item.Key);
        Put(row, item => item.Plan, item => (int)item.Plan);
        Put(row, item => item.MaxPeople, item => item.MaxPeople);
        Put(row, item => item.Avatar3dDisabled, item => item.Avatar3dDisabled);
        Put(row, item => item.DrawEnabled, item => item.DrawEnabled);
        Put(row, item => item.IsActive, item => item.IsActive);
        Put(row, item => item.IsDemo, item => item.IsDemo);
        Put(row, item => item.CityCode, item => item.CityCode);
        Put(row, item => item.Contact, item => item.Contact);
        Put(row, item => item.Address, item => item.Address);
        Put(row, item => item.AccessUntil, item => item.AccessUntil);
        Put(row, item => item.AwaitingApproval, item => item.AwaitingApproval);
    }

    private void Put<T>(UpdateSettersBuilder<TenantEntity> row, Expression<Func<TenantEntity, T>> column, Func<CompanySettings, T> setting)
    {
        if (Of(setting)) row.SetProperty(column, setting(after));
    }
}
