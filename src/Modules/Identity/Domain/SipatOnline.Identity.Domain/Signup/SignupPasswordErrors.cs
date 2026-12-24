using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Domain.Signup;

/// <summary>Why a password typed at the sign-up is not taken.</summary>
public static class SignupPasswordErrors
{
    public static DomainError TooShort { get; } = new("signup.password.invalid", $"A senha precisa de pelo menos {PasswordLength.Minimum} caracteres.");

    public static DomainError TooLong { get; } = new("signup.password.invalid", $"A senha pode ter até {PasswordLength.Maximum} caracteres.");

    public static DomainError IsTheLogin { get; } = new("signup.password.invalid", "A senha não pode ser igual ao login.");
}
