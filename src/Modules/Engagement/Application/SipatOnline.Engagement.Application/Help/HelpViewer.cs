using SipatOnline.Engagement.Domain.Help;
using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Engagement.Application.Help;

/// <summary>Who is at the help of a company, and what they are there.</summary>
/// <param name="Enabled">The people of the company may ask its administration. What the administration asks the operation does not depend on it.</param>
/// <param name="Partner">
/// The manager of the company's partner, inside it: they read what its people asked and close it (a forgotten password is
/// asked there, and they are who gives the new one). They do not answer, and the support of SIPAT Online is not theirs.
/// </param>
public sealed record HelpViewer(Guid Tenant, Guid User, bool Operation, CompanyReach Reach, bool Enabled, bool Partner = false)
{
    /// <summary>Administers the whole company: answers everyone, and asks the operation instead of asking itself.</summary>
    public bool Administers => Reach.WholeCompany;

    /// <summary>Answers someone: everyone, or (a coordinator) the collaborators of their units.</summary>
    public bool Answers => Reach.Manages;

    /// <summary>The side they are on when they answer a person of the company.</summary>
    public HelpSide AnswersAs => Operation ? HelpSide.Operation : HelpSide.Company;
}
