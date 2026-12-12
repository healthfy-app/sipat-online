using SipatOnline.Identity.Application.Signup.Roster;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Application.UnitTests.Signup;

public sealed class SignupRosterTests
{
    private static readonly Guid Unit = Guid.NewGuid();
    private static readonly Guid Sector = Guid.NewGuid();

    private static SignupRosterBook Book(IEnumerable<SignupRosterEntry>? lines = null, Dictionary<string, Guid>? byRegistration = null, Dictionary<string, Guid>? byLogin = null) =>
        new((lines ?? []).ToDictionary(line => line.Registration, StringComparer.Ordinal),
            new Dictionary<string, Guid> { [ProfileText.CatalogKey("Obra Norte")] = Unit },
            new Dictionary<string, Guid> { [ProfileText.CatalogKey("Solda")] = Sector },
            byRegistration ?? [], byLogin ?? []);

    [Fact]
    public void A_line_without_what_it_needs_is_refused_with_its_row()
    {
        var result = SignupRosterMerge.Merge(Book(), [
            new SignupRosterRow(2, "Ana Lima", null, null, null),
            new SignupRosterRow(3, "Ana Lima", "1,5E+10", null, null),
            new SignupRosterRow(4, "4n4", "10", null, null),
            new SignupRosterRow(5, "Ana Lima", "11", null, null),
            new SignupRosterRow(6, "Bia Reis", "11", null, null),
            new SignupRosterRow(7, "Caio Dias", "12", " Obra Sul ", null),
            new SignupRosterRow(8, "Davi Melo", "13", null, "Pintura"),
        ]).Value;

        Assert.Equal([
            (2, "Falta a matrícula, ou ela não é válida."),
            (3, ProfileText.ScientificNotationMessage),
            (4, "Falta o nome completo, ou ele tem caracteres que não são letras."),
            (6, "Matrícula repetida na planilha: 11."),
            (7, "A unidade “Obra Sul” não está cadastrada na empresa."),
            (8, "O setor “Pintura” não está cadastrado na empresa."),
        ], result.Result.Refused.Select(refusal => (refusal.Row, refusal.Message)));
        Assert.Equal(1, result.Result.Added);
    }

    [Fact]
    public void A_registration_there_is_updated_and_a_blank_cell_erases_nothing()
    {
        var kept = new SignupRosterEntry(Guid.NewGuid(), "10", "Ana Lima", Unit, Sector, null, null);
        var same = new SignupRosterEntry(Guid.NewGuid(), "11", "Bia Reis", null, null, null, null);
        var result = SignupRosterMerge.Merge(Book([kept, same]), [
            new SignupRosterRow(2, "Ana Lima Souza", "10", "", " "),
            new SignupRosterRow(3, "Bia Reis", "11", null, null),
        ]).Value;

        Assert.Equal((0, 1, 1, 0), (result.Result.Added, result.Result.Updated, result.Result.Unchanged, result.Result.AlreadyIn));
        Assert.Equal(kept with { Name = "Ana Lima Souza" }, Assert.Single(result.Changed));
        Assert.Empty(result.Added);
    }

    [Fact]
    public void Who_already_has_access_is_added_as_used()
    {
        var (byNumber, byLogin) = (Guid.NewGuid(), Guid.NewGuid());
        var result = SignupRosterMerge.Merge(Book(byRegistration: new() { ["10"] = byNumber }, byLogin: new() { ["11"] = byLogin }), [
            new SignupRosterRow(2, "Ana Lima", "10", "Obra Norte", "Solda"),
            new SignupRosterRow(3, "Bia Reis", "11", null, null),
            new SignupRosterRow(4, "Caio Dias", "12", null, null),
        ]).Value;

        Assert.Equal((1, 2), (result.Result.Added, result.Result.AlreadyIn));
        Assert.Equal([(byNumber, Unit, Sector), (byLogin, (Guid?)null, (Guid?)null), ((Guid?)null, null, null)],
            result.Added.Select(line => (line.UserId, line.UnitId, line.SectorId)));
    }

    [Fact]
    public void The_list_holds_up_to_twenty_thousand_people()
    {
        var full = Enumerable.Range(0, SignupRosterErrors.MaximumLines - 1).Select(index => new SignupRosterEntry(Guid.NewGuid(), $"9{index}", "Ana", null, null, null, null));
        var book = Book(full);

        Assert.True(SignupRosterMerge.Merge(book, [new SignupRosterRow(2, "Ana Lima", "1", null, null)]).IsSuccess);
        Assert.Equal(SignupRosterErrors.Full, SignupRosterMerge.Merge(book, [new SignupRosterRow(2, "Ana Lima", "1", null, null), new SignupRosterRow(3, "Bia Reis", "2", null, null)]).Error);
    }
}
