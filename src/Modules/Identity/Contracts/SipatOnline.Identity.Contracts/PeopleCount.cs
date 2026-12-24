namespace SipatOnline.Identity.Contracts;

/// <summary>How many accounts can sign in: the people who take the trainings of a company, and the managers of a partner.</summary>
public sealed record PeopleCount(int Participants, int Managers);
