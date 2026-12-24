using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Paces;
using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Application.Help;

/// <summary>A message as it will be kept, or why it cannot be: the text first, then how fast the person is writing.</summary>
public sealed class HelpWriting(IWritingPace pace)
{
    public Result<string> Check(Guid user, string? text)
    {
        var body = HelpWords.Message(text);
        if (!body.IsSuccess) return body;
        return pace.MayWrite(user) ? body : HelpErrors.TooFast;
    }
}
