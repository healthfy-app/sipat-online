using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;

namespace SipatOnline.Application.UnitTests.Endpoints;

public sealed class ErrorResultsTests
{
    [Theory]
    [InlineData(ErrorKind.Validation, 400)]
    [InlineData(ErrorKind.Forbidden, 403)]
    [InlineData(ErrorKind.NotFound, 404)]
    [InlineData(ErrorKind.Conflict, 409)]
    [InlineData(ErrorKind.Gone, 410)]
    [InlineData(ErrorKind.TooLarge, 413)]
    [InlineData(ErrorKind.Unprocessable, 422)]
    [InlineData(ErrorKind.TooManyRequests, 429)]
    [InlineData(ErrorKind.Unavailable, 503)]
    [InlineData(ErrorKind.Unauthorized, 401)]
    public void Each_kind_answers_with_its_status(ErrorKind kind, int status) =>
        Assert.Equal(status, ErrorResults.StatusOf(kind));

    [Fact]
    public void No_kind_is_left_without_a_status_of_its_own()
    {
        var statuses = Enum.GetValues<ErrorKind>().Select(ErrorResults.StatusOf).ToList();
        Assert.Equal(statuses.Count, statuses.Distinct().Count());
    }

    [Fact]
    public void The_problem_carries_code_title_and_detail()
    {
        var problem = Assert.IsType<ProblemHttpResult>(
            ErrorResults.Problem(new DomainError("tenant.plan.not_found", "A empresa não foi encontrada.", ErrorKind.NotFound)));
        Assert.Equal(404, problem.StatusCode);
        Assert.Equal("tenant.plan.not_found", problem.ProblemDetails.Title);
        Assert.Equal("A empresa não foi encontrada.", problem.ProblemDetails.Detail);
        Assert.Equal("tenant.plan.not_found", problem.ProblemDetails.Extensions["code"]);
    }

    [Fact]
    public void What_the_plan_holds_back_says_which_plan_has_it()
    {
        var problem = Assert.IsType<ProblemHttpResult>(ErrorResults.Problem(new PlanRefusal(PlanFeature.Videos, "Enviar vídeos está no plano Diamante.")));
        Assert.Equal((403, PlanRefusal.PlanRequired, "Enviar vídeos está no plano Diamante."),
            (problem.StatusCode, problem.ProblemDetails.Title, problem.ProblemDetails.Detail));
        Assert.Equal(PlanFeatures.From(PlanFeature.Videos).ToString(), problem.ProblemDetails.Extensions["plan"]);
        Assert.Equal("videos", problem.ProblemDetails.Extensions["feature"]);
    }

    [Fact]
    public void A_success_takes_the_given_answer_and_a_failure_the_translator()
    {
        Assert.IsType<Ok<int>>(Result<int>.Success(7).ToHttp(value => TypedResults.Ok(value)));
        var problem = Assert.IsType<ProblemHttpResult>(
            Result<int>.Failure(new DomainError("tenant.key.duplicate", "Já existe.", ErrorKind.Conflict)).ToHttp(value => TypedResults.Ok(value)));
        Assert.Equal(409, problem.StatusCode);
    }
}
