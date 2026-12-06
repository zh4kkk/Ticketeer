using Microsoft.EntityFrameworkCore;
using Ticketeer.DTOs;
using Ticketeer.Models;
using Ticketeer.Services;
using Xunit;

namespace Ticketeer.Tests;

public sealed class AttemptServiceTests
{
    [Fact]
    public async Task Exam_UsesSnapshot_AndFailsOnThirdWrongAnswer()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var database = await PostgresTestDatabase.CreateAsync(cancellationToken);
        var seed = await SeedAsync(database, includeTicket: false, cancellationToken);

        AttemptResponse attempt;
        await using (var db = database.CreateContext())
        {
            attempt = await new AttemptService(db).StartExamAsync(seed.ExamId, seed.UserId, cancellationToken);
        }

        Assert.Equal(AttemptService.ExamQuestionCount, attempt.QuestionCount);
        Assert.All(attempt.Questions.SelectMany(question => question.Options), option => Assert.Null(option.IsCorrect));

        await using (var db = database.CreateContext())
        {
            var question = await db.Questions.Include(item => item.AnswerOptions)
                .SingleAsync(item => item.Id == seed.QuestionIds[0], cancellationToken);
            question.Text = "Changed after attempt start";
            var oldCorrect = question.AnswerOptions.Single(option => option.Position == 1);
            var oldWrong = question.AnswerOptions.Single(option => option.Position == 2);
            oldCorrect.Text = "Changed option";
            oldCorrect.IsCorrect = false;
            oldWrong.IsCorrect = true;
            var otherGroup = new Group { Name = "Other group" };
            var user = await db.Users.SingleAsync(item => item.Id == seed.UserId, cancellationToken);
            user.Group = otherGroup;
            await db.SaveChangesAsync(cancellationToken);
        }

        await using (var db = database.CreateContext())
        {
            var snapshot = await new AttemptService(db).GetAsync(attempt.Id, seed.UserId, cancellationToken);
            Assert.NotNull(snapshot);
            Assert.Equal("Question 1", snapshot.Questions[0].QuestionText);
            Assert.Equal("Correct 1", snapshot.Questions[0].Options[0].Text);
            var entity = await db.Attempts.SingleAsync(item => item.Id == attempt.Id, cancellationToken);
            Assert.Equal("Test group", entity.GroupNameSnapshot);
        }

        for (var index = 0; index < 3; index++)
        {
            await using var db = database.CreateContext();
            attempt = await new AttemptService(db).SubmitAnswerAsync(
                attempt.Id,
                attempt.Questions[index].Id,
                seed.UserId,
                new SubmitAttemptAnswerRequest(2),
                cancellationToken);
        }

        Assert.Equal(AttemptStatus.Failed, attempt.Status);
        Assert.False(attempt.IsPassed);
        Assert.Equal(3, attempt.WrongAnswers);

        await using (var db = database.CreateContext())
        {
            var entity = await db.Attempts.Include(item => item.AttemptQuestions)
                .SingleAsync(item => item.Id == attempt.Id, cancellationToken);
            Assert.Equal(AttemptStatus.Failed, entity.Status);
            Assert.Equal(3, entity.WrongAnswers);
            Assert.Equal(3, entity.AttemptQuestions.Count(item => item.AnsweredAt != null));
        }

        await using (var db = database.CreateContext())
        {
            await Assert.ThrowsAsync<ConflictException>(() => new AttemptService(db).SubmitAnswerAsync(
                attempt.Id,
                attempt.Questions[0].Id,
                seed.UserId,
                new SubmitAttemptAnswerRequest(1),
                cancellationToken));
        }
    }

    [Fact]
    public async Task ExpiredExam_IsTimedOutAtServerDeadline()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var database = await PostgresTestDatabase.CreateAsync(cancellationToken);
        var seed = await SeedAsync(database, includeTicket: false, cancellationToken);

        AttemptResponse attempt;
        await using (var db = database.CreateContext())
        {
            attempt = await new AttemptService(db).StartExamAsync(seed.ExamId, seed.UserId, cancellationToken);
        }

        var startedAt = DateTimeOffset.UtcNow.AddMinutes(-21);
        await using (var db = database.CreateContext())
        {
            var entity = await db.Attempts.SingleAsync(item => item.Id == attempt.Id, cancellationToken);
            entity.StartedAt = startedAt;
            await db.SaveChangesAsync(cancellationToken);
        }

        await using (var db = database.CreateContext())
        {
            var result = await new AttemptService(db).GetAsync(attempt.Id, seed.UserId, cancellationToken);
            Assert.NotNull(result);
            Assert.Equal(AttemptStatus.TimedOut, result.Status);
            Assert.False(result.IsPassed);
            Assert.NotNull(result.FinishedAt);
            Assert.True(
                (result.FinishedAt.Value - startedAt.AddSeconds(AttemptService.ExamTimeLimitSeconds)).Duration() <
                TimeSpan.FromMilliseconds(1));
        }

        await using (var db = database.CreateContext())
        {
            var entity = await db.Attempts.SingleAsync(item => item.Id == attempt.Id, cancellationToken);
            Assert.Equal(AttemptStatus.TimedOut, entity.Status);
            Assert.False(entity.IsPassed);
            Assert.NotNull(entity.FinishedAt);
            Assert.True(
                (entity.FinishedAt.Value - startedAt.AddSeconds(AttemptService.ExamTimeLimitSeconds)).Duration() <
                TimeSpan.FromMilliseconds(1));
        }
    }

    [Fact]
    public async Task AnswerAfterDeadline_IsRejected_AndTimedOutStateIsPersisted()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var database = await PostgresTestDatabase.CreateAsync(cancellationToken);
        var seed = await SeedAsync(database, includeTicket: false, cancellationToken);

        AttemptResponse attempt;
        await using (var db = database.CreateContext())
        {
            attempt = await new AttemptService(db).StartExamAsync(seed.ExamId, seed.UserId, cancellationToken);
        }
        await using (var db = database.CreateContext())
        {
            var entity = await db.Attempts.SingleAsync(item => item.Id == attempt.Id, cancellationToken);
            entity.StartedAt = DateTimeOffset.UtcNow.AddSeconds(-AttemptService.ExamTimeLimitSeconds - 1);
            await db.SaveChangesAsync(cancellationToken);
        }

        await using (var db = database.CreateContext())
        {
            await Assert.ThrowsAsync<ConflictException>(() => new AttemptService(db).SubmitAnswerAsync(
                attempt.Id,
                attempt.Questions[0].Id,
                seed.UserId,
                new SubmitAttemptAnswerRequest(1),
                cancellationToken));
        }
        await using (var db = database.CreateContext())
        {
            var entity = await db.Attempts.Include(item => item.AttemptQuestions)
                .SingleAsync(item => item.Id == attempt.Id, cancellationToken);
            Assert.Equal(AttemptStatus.TimedOut, entity.Status);
            Assert.False(entity.IsPassed);
            Assert.Equal(0, entity.CorrectAnswers);
            Assert.All(entity.AttemptQuestions, question => Assert.Null(question.AnsweredAt));
        }
    }

    [Fact]
    public async Task Statistics_UseOnlyFinishedAnswers_AndDistinctPreparedTickets()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var database = await PostgresTestDatabase.CreateAsync(cancellationToken);
        var seed = await SeedAsync(database, includeTicket: true, cancellationToken);

        for (var pass = 0; pass < 2; pass++)
        {
            AttemptResponse training;
            await using (var db = database.CreateContext())
            {
                training = await new AttemptService(db).StartTrainingTicketAsync(
                    seed.TicketId!.Value,
                    seed.UserId,
                    cancellationToken);
            }
            await using (var db = database.CreateContext())
            {
                await new AttemptService(db).SubmitAnswerAsync(
                    training.Id,
                    training.Questions[0].Id,
                    seed.UserId,
                    new SubmitAttemptAnswerRequest(1),
                    cancellationToken);
            }
        }

        AttemptResponse randomTraining;
        await using (var db = database.CreateContext())
        {
            randomTraining = await new AttemptService(db).StartRandomTrainingAsync(
                seed.TopicId,
                2,
                seed.UserId,
                cancellationToken);
        }
        foreach (var question in randomTraining.Questions)
        {
            await using var db = database.CreateContext();
            randomTraining = await new AttemptService(db).SubmitAnswerAsync(
                randomTraining.Id, question.Id, seed.UserId, new SubmitAttemptAnswerRequest(1), cancellationToken);
        }

        AttemptResponse unfinishedTraining;
        await using (var db = database.CreateContext())
        {
            unfinishedTraining = await new AttemptService(db).StartRandomTrainingAsync(
                seed.TopicId, 2, seed.UserId, cancellationToken);
        }
        await using (var db = database.CreateContext())
        {
            unfinishedTraining = await new AttemptService(db).SubmitAnswerAsync(
                unfinishedTraining.Id, unfinishedTraining.Questions[0].Id, seed.UserId,
                new SubmitAttemptAnswerRequest(2), cancellationToken);
        }

        AttemptResponse exam;
        await using (var db = database.CreateContext())
        {
            exam = await new AttemptService(db).StartExamAsync(seed.ExamId, seed.UserId, cancellationToken);
        }
        for (var index = 0; index < 3; index++)
        {
            await using var db = database.CreateContext();
            exam = await new AttemptService(db).SubmitAnswerAsync(
                exam.Id, exam.Questions[index].Id, seed.UserId, new SubmitAttemptAnswerRequest(2), cancellationToken);
        }

        AttemptResponse passedExam;
        await using (var db = database.CreateContext())
        {
            passedExam = await new AttemptService(db).StartExamAsync(seed.ExamId, seed.UserId, cancellationToken);
        }
        foreach (var question in passedExam.Questions)
        {
            await using var db = database.CreateContext();
            passedExam = await new AttemptService(db).SubmitAnswerAsync(
                passedExam.Id, question.Id, seed.UserId, new SubmitAttemptAnswerRequest(1), cancellationToken);
        }

        await using (var db = database.CreateContext())
        {
            var statistics = await new StatisticsService(db, new AttemptService(db))
                .GetMyStatisticsAsync(seed.UserId, cancellationToken);
            Assert.Equal(6, statistics.TotalAttempts);
            Assert.Equal(3, statistics.CompletedTrainingCount);
            Assert.Equal(2, statistics.FinishedExamCount);
            Assert.Equal(14, statistics.CorrectAnswers);
            Assert.Equal(3, statistics.WrongAnswers);
            Assert.Equal(82.35m, statistics.CorrectAnswerPercentage);
            Assert.Equal(50m, statistics.ExamPassPercentage);
            Assert.Equal(1, statistics.CompletedPreparedTickets);
            Assert.Equal(100m, statistics.PreparedTicketsPercentage);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public async Task Exam_PassesAfterAllQuestions_WithAllowedWrongAnswers(int wrongAnswerCount)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var database = await PostgresTestDatabase.CreateAsync(cancellationToken);
        var seed = await SeedAsync(database, includeTicket: false, cancellationToken);

        AttemptResponse attempt;
        await using (var db = database.CreateContext())
        {
            attempt = await new AttemptService(db).StartExamAsync(seed.ExamId, seed.UserId, cancellationToken);
        }

        for (var index = 0; index < attempt.QuestionCount; index++)
        {
            await using var db = database.CreateContext();
            attempt = await new AttemptService(db).SubmitAnswerAsync(
                attempt.Id,
                attempt.Questions[index].Id,
                seed.UserId,
                new SubmitAttemptAnswerRequest(index < wrongAnswerCount ? 2 : 1),
                cancellationToken);
            if (index < attempt.QuestionCount - 1)
            {
                Assert.Equal(AttemptStatus.InProgress, attempt.Status);
                Assert.Null(attempt.IsPassed);
            }
        }

        Assert.Equal(AttemptStatus.Completed, attempt.Status);
        Assert.True(attempt.IsPassed);
        Assert.Equal(AttemptService.ExamQuestionCount - wrongAnswerCount, attempt.CorrectAnswers);
        Assert.Equal(wrongAnswerCount, attempt.WrongAnswers);
        Assert.NotNull(attempt.FinishedAt);

        await using (var db = database.CreateContext())
        {
            var entity = await db.Attempts.Include(item => item.AttemptQuestions)
                .SingleAsync(item => item.Id == attempt.Id, cancellationToken);
            Assert.Equal(AttemptStatus.Completed, entity.Status);
            Assert.True(entity.IsPassed);
            Assert.Equal(AttemptService.ExamQuestionCount, entity.AttemptQuestions.Count(item => item.AnsweredAt != null));
        }
    }

    [Fact]
    public async Task RepeatedAnswer_DoesNotChangeSavedAnswerOrCounters()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var database = await PostgresTestDatabase.CreateAsync(cancellationToken);
        var seed = await SeedAsync(database, includeTicket: false, cancellationToken);

        AttemptResponse attempt;
        await using (var db = database.CreateContext())
        {
            attempt = await new AttemptService(db).StartRandomTrainingAsync(
                seed.TopicId,
                2,
                seed.UserId,
                cancellationToken);
        }
        await using (var db = database.CreateContext())
        {
            attempt = await new AttemptService(db).SubmitAnswerAsync(
                attempt.Id,
                attempt.Questions[0].Id,
                seed.UserId,
                new SubmitAttemptAnswerRequest(1),
                cancellationToken);
        }

        await using (var db = database.CreateContext())
        {
            await Assert.ThrowsAsync<ConflictException>(() => new AttemptService(db).SubmitAnswerAsync(
                attempt.Id,
                attempt.Questions[0].Id,
                seed.UserId,
                new SubmitAttemptAnswerRequest(2),
                cancellationToken));
        }

        await using (var db = database.CreateContext())
        {
            var actual = await new AttemptService(db).GetAsync(attempt.Id, seed.UserId, cancellationToken);
            Assert.NotNull(actual);
            Assert.Equal(1, actual.CorrectAnswers);
            Assert.Equal(0, actual.WrongAnswers);
            Assert.Equal(1, actual.Questions[0].SelectedOptionPosition);
            Assert.True(actual.Questions[0].IsCorrect);
        }
    }

    [Fact]
    public async Task ConcurrentAnswers_ToSameQuestion_AreCountedOnce()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var database = await PostgresTestDatabase.CreateAsync(cancellationToken);
        var seed = await SeedAsync(database, includeTicket: false, cancellationToken);

        AttemptResponse attempt;
        await using (var db = database.CreateContext())
        {
            attempt = await new AttemptService(db).StartRandomTrainingAsync(
                seed.TopicId,
                2,
                seed.UserId,
                cancellationToken);
        }

        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var first = SubmitConcurrentAnswerAsync(
            database, start.Task, attempt.Id, attempt.Questions[0].Id, seed.UserId, 1, cancellationToken);
        var second = SubmitConcurrentAnswerAsync(
            database, start.Task, attempt.Id, attempt.Questions[0].Id, seed.UserId, 2, cancellationToken);
        start.SetResult();
        var results = await Task.WhenAll(first, second);

        Assert.Single(results, result => result.Response is not null);
        Assert.Single(results, result => result.Exception is ConflictException);

        await using (var db = database.CreateContext())
        {
            var actual = await new AttemptService(db).GetAsync(attempt.Id, seed.UserId, cancellationToken);
            Assert.NotNull(actual);
            Assert.Equal(1, actual.CorrectAnswers + actual.WrongAnswers);
            Assert.Single(actual.Questions, question => question.AnsweredAt is not null);
            Assert.Contains(actual.Questions[0].SelectedOptionPosition, new int?[] { 1, 2 });
        }
    }

    private static async Task<ConcurrentAnswerResult> SubmitConcurrentAnswerAsync(
        PostgresTestDatabase database,
        Task start,
        int attemptId,
        int questionId,
        int userId,
        int selectedOptionPosition,
        CancellationToken cancellationToken)
    {
        await using var db = database.CreateContext();
        await start;
        try
        {
            var response = await new AttemptService(db).SubmitAnswerAsync(
                attemptId,
                questionId,
                userId,
                new SubmitAttemptAnswerRequest(selectedOptionPosition),
                cancellationToken);
            return new ConcurrentAnswerResult(response, null);
        }
        catch (Exception exception)
        {
            return new ConcurrentAnswerResult(null, exception);
        }
    }

    private static async Task<SeedResult> SeedAsync(
        PostgresTestDatabase database,
        bool includeTicket,
        CancellationToken cancellationToken)
    {
        await using var db = database.CreateContext();
        var group = new Group { Name = "Test group" };
        var user = new User
        {
            Login = "cashier",
            NormalizedLogin = "CASHIER",
            PasswordHash = "not-used",
            FullName = "Test Cashier",
            Role = UserRole.Cashier,
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow,
            Group = group
        };
        var topic = new Topic { Name = "Test topic" };
        var questions = Enumerable.Range(1, AttemptService.ExamQuestionCount)
            .Select(index => CreateQuestion(topic, index))
            .ToArray();
        var exam = new Exam { Title = "Test exam", CreatedAt = DateTimeOffset.UtcNow };
        for (var index = 0; index < questions.Length; index++)
        {
            exam.ExamQuestions.Add(new ExamQuestion
            {
                Exam = exam,
                Question = questions[index],
                Position = index + 1
            });
        }

        Ticket? ticket = null;
        if (includeTicket)
        {
            ticket = new Ticket { Title = "Test ticket", CreatedAt = DateTimeOffset.UtcNow };
            ticket.TicketQuestions.Add(new TicketQuestion
            {
                Ticket = ticket,
                Question = questions[0],
                Position = 1
            });
            db.Tickets.Add(ticket);
        }

        db.Users.Add(user);
        db.Exams.Add(exam);
        await db.SaveChangesAsync(cancellationToken);
        return new SeedResult(
            user.Id,
            topic.Id,
            exam.Id,
            ticket?.Id,
            questions.Select(item => item.Id).ToArray());
    }

    private static Question CreateQuestion(Topic topic, int index)
    {
        var question = new Question
        {
            Topic = topic,
            Text = $"Question {index}",
            CreatedAt = DateTimeOffset.UtcNow
        };
        question.AnswerOptions.Add(new AnswerOption
        {
            Question = question,
            Text = $"Correct {index}",
            Position = 1,
            IsCorrect = true
        });
        question.AnswerOptions.Add(new AnswerOption
        {
            Question = question,
            Text = $"Wrong {index}",
            Position = 2,
            IsCorrect = false
        });
        return question;
    }

    private sealed record SeedResult(int UserId, int TopicId, int ExamId, int? TicketId, int[] QuestionIds);

    private sealed record ConcurrentAnswerResult(AttemptResponse? Response, Exception? Exception);
}
