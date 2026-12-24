using Microsoft.Extensions.Options;

namespace SipatOnline.Tenancy.Infrastructure;

/// <summary>
/// A company's time of use and its name: every request of a closed or open company asks for the first, and every refusal of
/// a closed one says the second. Saving the date forgets the entry, once it is committed.
/// </summary>
public sealed class CompanyAccessCache(TimeProvider clock, IOptions<TenancyOptions> options) : AnswerCache<Guid, CachedCompanyAccess>(clock, options);
