using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Chat;
using SipatOnline.Engagement.Domain.Comments;
using SipatOnline.Engagement.Domain.Text;

namespace SipatOnline.Application.UnitTests.Engagement;

/// <summary>The guard says why, and each place says it to the person in its own words, with the code its page reads.</summary>
public sealed class TextRefusalTests
{
    [Fact]
    public void A_link_is_refused_in_the_words_of_each_place()
    {
        const string link = "veja em www.exemplo.com";

        Refused(ChatWords.Refusal(link), "chat.message.unsafe", ErrorKind.Validation, "Por segurança, o chat não aceita links nem e-mails. Escreva sem o endereço.");
        Refused(CommentWords.Refusal(link, CommentErrors.Unsafe), "comments.unsafe", ErrorKind.Unprocessable, "Por segurança, os comentários não aceitam links nem e-mails. Escreva sem o endereço.");
        Refused(CommentWords.Refusal(link, CommentErrors.UnsafeFeedback), "comments.unsafe", ErrorKind.Unprocessable, "Por segurança, o comentário não aceita links nem e-mails. Escreva sem o endereço.");
    }

    [Fact]
    public void Too_many_lines_and_emojis_are_refused_saying_how_many_fit()
    {
        var lines = string.Join('\n', Enumerable.Repeat("a", TextGuard.MaximumLines + 1));
        var emojis = string.Concat(Enumerable.Repeat("🙂", TextGuard.MaximumSymbols + 1));

        foreach (var refused in new[] { ChatWords.Refusal(lines), CommentWords.Refusal(lines, CommentErrors.Unsafe), CommentWords.Refusal(lines, CommentErrors.UnsafeFeedback) })
            Assert.Equal("O texto tem linhas demais (até 30).", refused?.Message);
        foreach (var refused in new[] { ChatWords.Refusal(emojis), CommentWords.Refusal(emojis, CommentErrors.Unsafe), CommentWords.Refusal(emojis, CommentErrors.UnsafeFeedback) })
            Assert.Equal("O texto tem emojis demais (até 60).", refused?.Message);
        Assert.Null(ChatWords.Refusal("Bom dia, pessoal!"));
    }

    private static void Refused(DomainError? error, string code, ErrorKind kind, string message) => Assert.Equal((code, kind, message), (error?.Code, error?.Kind, error?.Message));
}
