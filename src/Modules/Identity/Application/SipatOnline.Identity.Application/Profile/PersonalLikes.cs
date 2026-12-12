namespace SipatOnline.Identity.Application.Profile;

/// <summary>How many videos the person liked, and what they wrote on their likes.</summary>
public sealed record PersonalLikes(int Quantidade, IReadOnlyList<PersonalLikeComment> Comentarios);
