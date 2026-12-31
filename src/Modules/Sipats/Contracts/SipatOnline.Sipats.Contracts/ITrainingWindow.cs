using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Sipats.Contracts;

/// <summary>
/// The window of the company's trainings: one that ended stays as it was, so the proof of an old SIPAT never changes, and
/// none ends after the company's last open day. A company with no term and the operation are never refused. Every door
/// that changes a training asks here, and so does the participants' side: what ended is out of their reach.
/// </summary>
public interface ITrainingWindow
{
    /// <summary>What the lists of who asks leave out now: what the participants' do, and nothing for the operation.</summary>
    Task<TrainingFreeze> FreezeAsync(CancellationToken cancellationToken);

    /// <summary>
    /// What the participants' lists leave out now, whoever asks: the trainings that ended, when the company has a term. For
    /// the operation to see what they see.
    /// </summary>
    Task<TrainingFreeze> ParticipantsFreezeAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Why a training that ends at <paramref name="endsAt"/> is closed now, or null: nobody changes it any more, and no
    /// participant opens, plays or saves anything of it.
    /// </summary>
    Task<DomainError?> RefuseFrozenAsync(DateTimeOffset endsAt, CancellationToken cancellationToken);

    /// <summary>Why a training may not end at <paramref name="endsAt"/>, or null.</summary>
    Task<DomainError?> RefuseEndAsync(DateTimeOffset endsAt, CancellationToken cancellationToken);
}
