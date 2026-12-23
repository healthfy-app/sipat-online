namespace SipatOnline.BuildingBlocks.Domain;

/// <summary>
/// A refusal by a rule: a code for the program, a message for the person, and the kind, which decides the answer. A refusal
/// that has more to say than its kind (what the plan holds back) is a record of its own on top of this one.
/// </summary>
public record DomainError(string Code, string Message, ErrorKind Kind = ErrorKind.Validation);
