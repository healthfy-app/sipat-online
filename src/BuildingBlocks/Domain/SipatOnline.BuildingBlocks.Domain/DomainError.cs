namespace SipatOnline.BuildingBlocks.Domain;

/// <summary>A refusal by a rule: a code for the program, a message for the person, and the kind, which decides the answer.</summary>
public sealed record DomainError(string Code, string Message, ErrorKind Kind = ErrorKind.Validation);
