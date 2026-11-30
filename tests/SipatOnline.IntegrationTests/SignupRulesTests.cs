using SipatOnline.Infrastructure.Signup;

namespace SipatOnline.IntegrationTests;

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
    [InlineData("7K2M9-QXD4T-RB8W", null)]
    [InlineData("7K2M9-QXD4T-RB8WHX", null)]
    [InlineData("7K2M9-QXD4T-RB8W!", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void Key_IsReadAsAPersonTypesIt(string? typed, string? key) => Assert.Equal(key, SignupKey.Normalize(typed));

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
    [InlineData("12345678")]
    [InlineData("87654321")]
    [InlineData("11111111")]
    [InlineData("12121212")]
    [InlineData("123123123")]
    [InlineData("11223344")]
    [InlineData("abcdefgh")]
    [InlineData("qwertyui")]
    [InlineData("1q2w3e4r")]
    [InlineData("senha123")]
    [InlineData("Senha@2026")]
    [InlineData("flamengo10")]
    [InlineData("maria123")]
    [InlineData("SOUZA2026")]
    [InlineData("mariasouza")]
    [InlineData("88412345")]
    [InlineData("aa12345bb")]
    public void Password_ThatAnyoneWouldTry_IsRefused(string password) => Assert.Contains("fácil de adivinhar", SignupPassword.Refusal(password, "12345", "Maria das Graças de Souza"));

    [Theory]
    [InlineData("galo7verde")]
    [InlineData("Bota38!x")]
    [InlineData("cadeira azul")]
    [InlineData("pão de queijo")]
    [InlineData("9047kzu2")]
    public void Password_OfThePersonsOwn_IsTaken(string password) => Assert.Null(SignupPassword.Refusal(password, "12345", "Maria das Graças de Souza"));

    [Fact]
    public void Password_HasASize()
    {
        Assert.Contains("8 caracteres", SignupPassword.Refusal("ab1c2", "x", "Maria Souza"));
        Assert.Contains("8 caracteres", SignupPassword.Refusal(null, "x", "Maria Souza"));
        Assert.Contains("128", SignupPassword.Refusal(new string('x', 120) + "galo7verde", "x", "Maria Souza"));
    }

    [Theory]
    [InlineData("AbCdEfGhIjKlMnOpQrStUvWxYz0123456789-_AbCdE", true)]
    [InlineData("curto", false)]
    [InlineData("AbCdEfGhIjKlMnOpQrStUvWxYz0123456789-_AbC'E", false)]
    [InlineData(null, false)]
    public void Receipt_IsWhatADeviceDraws(string? receipt, bool valid) => Assert.Equal(valid, SignupKey.ReceiptHash(receipt) is not null);
}
