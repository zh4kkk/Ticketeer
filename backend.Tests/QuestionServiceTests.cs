using Microsoft.EntityFrameworkCore;
using Ticketeer.Data;
using Ticketeer.DTOs;
using Ticketeer.Services;
using Xunit;

namespace Ticketeer.Tests;

public sealed class QuestionServiceTests
{
    [Fact]
    public async Task Create_RejectsDuplicateNormalizedAnswerOptions()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=unused;Username=unused;Password=unused")
            .Options;
        await using var db = new AppDbContext(options);
        var request = new QuestionRequest
        {
            TopicId = 1,
            Text = "Question",
            AnswerOptions =
            [
                new AnswerOptionRequest { Text = " Same answer ", IsCorrect = true },
                new AnswerOptionRequest { Text = "same ANSWER", IsCorrect = false }
            ]
        };

        var exception = await Assert.ThrowsAsync<ValidationException>(
            () => new QuestionService(db).CreateAsync(request, cancellationToken));

        Assert.Equal("Answer options must be unique.", exception.Message);
    }
}
