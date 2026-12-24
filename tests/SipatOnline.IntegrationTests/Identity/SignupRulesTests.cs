using SipatOnline.Identity.Application.Signup;

namespace SipatOnline.IntegrationTests.Identity;

public sealed class SignupRulesTests
{
    [Fact]
    public void Key_IsLongEnoughAndNeverRepeats()
    {
        var keys = Enumerable.Range(0, 2000).Select(_ => SignupKey.Generate()).ToArray();
        Assert.Equal(keys.Length, keys.Distinct().Count());
        Assert.All(keys, key => Assert.Equal(key, SignupKey.Normalize(SignupKey.Shown(key))));
        Assert.All(keys, key => Assert.DoesNotContain(key, character => "ILOU".Contains(character)));
    }

    [Theory]
    [InlineData("7k2m9-qxd4t-rb8wh", "7K2M9QXD4TRB8WH")]
    [InlineData(" 7K2M9 QXD4T RB8WH ", "7K2M9QXD4TRB8WH")]
    [InlineData("OIL00-11111-22222", "011001111122222")]
    [InlineData("7K2M9–QXD4T—RB8WH", "7K2M9QXD4TRB8WH")]
    [InlineData("Seguranca-2026", "SEGURANCA2026")]
    [InlineData("OURO26", "0UR026")]
    [InlineData("7K2M9", null)]
    [InlineData("7K2M9-QXD4T-RB8WH-ABCDEF", null)]
    [InlineData("7K2M9-QXD4T-RB8W!", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void Key_IsReadAsAPersonTypesIt(string? typed, string? key) => Assert.Equal(key, SignupKey.Normalize(typed));

    [Theory]
    [InlineData(" segurança 2026 ", null)]
    [InlineData(" seguranca 2026 ", "SEGURANCA-2026")]
    [InlineData("G4S--Terceiros", "G4S-TERCEIROS")]
    [InlineData("abc12", null)]
    [InlineData("G4S!2026", null)]
    public void Key_TheCompanyWritesIsPrintedAsWritten(string typed, string? shown)
    {
        Assert.Equal(shown, SignupKey.Chosen(typed));
        if (shown is not null) Assert.Equal(shown, SignupKey.Shown(shown));
    }

    [Theory]
    [InlineData("MARIA DAS GRAÇAS DE SOUZA", "Maria das Graças de Souza")]
    [InlineData("  joão   d'ávila ", "João D'Ávila")]
    [InlineData("Ana-Maria O’Neill", "Ana-Maria O’Neill")]
    [InlineData("José da Silva Jr.", "José da Silva Jr.")]
    [InlineData("Ana​ Souza‮", "Ana Souza")]
    [InlineData("Maria", null)]
    [InlineData("M Souza", null)]
    [InlineData("Maria 123", null)]
    [InlineData("Maria <b>Souza</b>", null)]
    [InlineData("Мария Souza", null)]
    [InlineData("Maria 👷", null)]
    [InlineData("- -", null)]
    [InlineData("​ ​", null)]
    [InlineData(null, null)]
    public void Name_IsAPersonsFullName(string? typed, string? name) => Assert.Equal(name, SignupName.Clean(typed));

    [Theory]
    [InlineData("maria souza", "Maria das Graças de Souza", true)]
    [InlineData("Maria Graças Souza", "MARIA DAS GRACAS DE SOUZA", true)]
    [InlineData("Maria das Graças de Souza Lima", "Maria Souza", true)]
    [InlineData("Mariana Souza", "Maria Souza", false)]
    [InlineData("Maria Pereira", "Maria Souza", false)]
    [InlineData("Souza Maria", "Maria Souza", false)]
    [InlineData("Maria da", "Maria Souza", false)]
    public void Name_IsTheOneOnTheList(string typed, string official, bool same) => Assert.Equal(same, SignupName.IsSame(typed, official));

    [Theory]
    [InlineData("123456")]
    [InlineData("111111")]
    [InlineData("senha123")]
    [InlineData("maria123")]
    [InlineData("galo7verde")]
    [InlineData("pão de queijo")]
    public void Password_IsTheOneThePersonWants(string password) => Assert.Null(SignupPassword.Refusal(password, "884123"));

    [Theory]
    [InlineData("884123", "884123")]
    [InlineData(" 884123 ", "884123")]
    [InlineData("MARIA.SOUZA", "maria.souza")]
    public void Password_IsNotTheLogin(string password, string login) => Assert.Equal(SignupErrors.PasswordIsTheLogin, SignupPassword.Refusal(password, login));

    [Fact]
    public void Password_HasASize()
    {
        Assert.Contains("6 caracteres", SignupPassword.Refusal("ab1c2", "x")?.Message);
        Assert.Contains("6 caracteres", SignupPassword.Refusal(null, "x")?.Message);
        Assert.Contains("128", SignupPassword.Refusal(new string('x', 120) + "galo7verde", "x")?.Message);
    }

    [Theory]
    [InlineData("AbCdEfGhIjKlMnOpQrStUvWxYz0123456789-_AbCdE", true)]
    [InlineData("curto", false)]
    [InlineData("AbCdEfGhIjKlMnOpQrStUvWxYz0123456789-_AbC'E", false)]
    [InlineData(null, false)]
    public void Receipt_IsWhatADeviceDraws(string? receipt, bool valid) => Assert.Equal(valid, SignupKey.ReceiptHash(receipt) is not null);
}
