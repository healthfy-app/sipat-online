using SipatOnline.Engagement.Infrastructure.Comments;
using SipatOnline.Engagement.Infrastructure.Chat;
using SipatOnline.Infrastructure.Help;
using SipatOnline.Infrastructure.Comments;
using SipatOnline.Infrastructure;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Chat;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Infrastructure.Profile;

namespace SipatOnline.Engagement.Infrastructure.Help;

/// <summary>Who is at the help of a company, and what they are there.</summary>
/// <param name="Enabled">The people of the company may ask its administration. What the administration asks the operation does not depend on it.</param>
public sealed record HelpViewer(Guid Tenant, Guid User, bool Operation, CompanyReach Reach, bool Enabled)
{
    /// <summary>Administers the whole company: answers everyone, and asks the operation instead of asking itself.</summary>
    public bool Administers => Reach.WholeCompany;

    /// <summary>Answers someone: everyone, or (a coordinator) the collaborators of their units.</summary>
    public bool Answers => Reach.Manages;

    /// <summary>The side they are on when they answer a person of the company.</summary>
    public HelpSide AnswersAs => Operation ? HelpSide.Operation : HelpSide.Company;
}
