namespace SipatOnline.Learning.Application.CompanyVideos;

/// <summary>The videos of the library that are not for every company.</summary>
public interface IPrivateVideos
{
    /// <summary>The videos kept from this company: made private to others and not to it, or sent by another one.</summary>
    /// <param name="withItsOwn">Also the ones it sent itself.</param>
    Task<IReadOnlySet<Guid>> HiddenFromAsync(Guid companyId, bool withItsOwn, CancellationToken cancellationToken);

    /// <summary>Whether this video is one of <see cref="HiddenFromAsync"/>.</summary>
    Task<bool> IsHiddenFromAsync(Guid companyId, bool withItsOwn, Guid videoId, CancellationToken cancellationToken);
}
