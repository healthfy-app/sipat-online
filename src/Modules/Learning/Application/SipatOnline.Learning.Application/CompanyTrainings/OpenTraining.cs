using SipatOnline.Learning.Domain.CompanyTrainings;

namespace SipatOnline.Learning.Application.CompanyTrainings;

/// <summary>A company's training whoever asks was let in to, and what they may do in it.</summary>
public sealed record OpenTraining(CompanyTraining Training, TrainingAccess Access);
