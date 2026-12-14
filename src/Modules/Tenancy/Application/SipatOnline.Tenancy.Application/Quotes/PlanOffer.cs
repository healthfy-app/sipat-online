namespace SipatOnline.Tenancy.Application.Quotes;

/// <summary>How a plan is sold: the line under its name and what it adds to the plan before it.</summary>
public sealed record PlanOffer(CompanyPlan Plan, string Pitch, IReadOnlyList<string> Features);
