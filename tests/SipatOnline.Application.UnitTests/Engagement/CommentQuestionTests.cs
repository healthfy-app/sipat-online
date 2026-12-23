using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Application.UnitTests.Engagement;

/// <summary>What waits for the company to answer: a participant's question, and only that.</summary>
public sealed class CommentQuestionTests
{
    [Theory]
    [InlineData("Posso usar a luva molhada?", null, false, false, true)]
    [InlineData("Muito bom o conteúdo", null, false, false, false)]
    [InlineData("Será que pode?", 7L, false, false, false)]
    [InlineData("Alguém ficou com dúvida?", null, false, true, false)]
    [InlineData("Alguém ficou com dúvida?", null, true, false, false)]
    public void A_question_is_what_a_participant_asks_and_not_an_answer(string body, long? parent, bool operation, bool company, bool question) =>
        Assert.Equal(question, CommentEntry.Write(Guid.NewGuid(), Guid.NewGuid(), "catalog:1", "Vídeo", parent, Guid.NewGuid(), operation, company, body, DateTimeOffset.UnixEpoch).IsQuestion);
}
