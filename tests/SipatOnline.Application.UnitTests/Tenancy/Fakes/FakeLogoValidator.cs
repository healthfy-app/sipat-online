using SipatOnline.Tenancy.Application.Appearance;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

/// <summary>Takes every logo, or none.</summary>
internal sealed class FakeLogoValidator(bool takesIt) : ILogoValidator
{
    public bool IsValid(byte[] png) => takesIt;
}
