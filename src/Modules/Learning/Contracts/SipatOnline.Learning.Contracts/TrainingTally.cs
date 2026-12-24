namespace SipatOnline.Learning.Contracts;

/// <summary>What there is of a person in the trainings, counted.</summary>
/// <param name="Videos">The videos they started.</param>
/// <param name="Games">The games and activities they did.</param>
/// <param name="Answers">The questions of the games they answered.</param>
/// <param name="Certificates">The certificates they have.</param>
/// <param name="Draws">The draws whose urn had them in it.</param>
/// <param name="Playbacks">The times the playing of a video was measured: its stops, the connection and the kind of device.</param>
public sealed record TrainingTally(int Videos, int Games, int Answers, int Certificates, int Draws, int Playbacks);
