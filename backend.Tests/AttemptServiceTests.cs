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
            question.AnswerOptions.Single(option => option.Position == 1).Text = "Changed option";
            await db.SaveChangesAsync(cancellationToken);
        }

        await using (var db = database.CreateContext())
        {
            var snapshot = await new AttemptService(db).GetAsync(attempt.Id, seed.UserId, cancellationToken);
            Assert.NotNull(snapshot);
            Assert.Equal("Question 1", snapshot.Questions[0].QuestionText);
            Assert.Equal("Correct 1", snapshot.Questions[0].Options[0].Text);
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
    }

    [Fact]
    public async Task Statistics_UseOnlyFinishedAnswers_AndDistinctPreparedTickets()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var database = await PostgresTestDatabase.CreateAsync(cancellationToken);
        var seed = await SeedAsync(database, includeTicket: true, cancellationToken);

        AttemptResponse training;
        await using (var db = database.CreateContext())
        {
            training = await new AttemptService(db).StartTrainingTicketAsync(seed.TicketId!.Value, seed.UserId, cancellationToken);
        }
        await using (var db = database.CreateContext())
        {
            await new AttemptService(db).SubmitAnswerAsync(
                training.Id, training.Questions[0].Id, seed.UserId, new SubmitAttemptAnswerRequest(1), cancellationToken);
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

        await using (var db = database.CreateContext())
        {
            var statistics = await new StatisticsService(db, new AttemptService(db))
                .GetMyStatisticsAsync(seed.UserId, cancellationToken);
            Assert.Equal(2, statistics.TotalAttempts);
            Assert.Equal(1, statistics.CompletedTrainingCount);
            Assert.Equal(1, statistics.FinishedExamCount);
            Assert.Equal(1, statistics.CorrectAnswers);
            Assert.Equal(3, statistics.WrongAnswers);
            Assert.Equal(25m, statistics.CorrectAnswerPercentage);
            Assert.Equal(1, statistics.CompletedPreparedTickets);
            Assert.Equal(100m, statistics.PreparedTicketsPercentage);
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
        return new SeedResult(user.Id, exam.Id, ticket?.Id, questions.Select(item => item.Id).ToArray());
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

    private sealed record SeedResult(int UserId, int ExamId, int? TicketId, int[] QuestionIds);
}
