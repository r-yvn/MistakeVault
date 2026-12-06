using MistakeVault.Models.Entities;
using MistakeVault.Models.Enums;
using MistakeVault.Models.Extensions;

namespace MistakeVault.Services;

/// <summary>
/// TODO [SUPABASE]: DELETE THIS FILE once SupabaseVaultRepository is implemented and registered in Program.cs.
/// Temporary in-memory storage (acting as temporary data) so the app runs before Supabase is connected.
/// Data is lost on restart. A demo student (username "demo", password "Demo1234!") is seeded with Calculus data.
/// </summary>
public class InMemoryVaultRepository : IVaultRepository
{
    private readonly object _gate = new();
    private readonly List<User> _users = [];
    private readonly List<Course> _courses = [];
    private readonly List<Topic> _topics = [];
    private readonly List<Mistake> _mistakes = [];
    private readonly List<ReviewLog> _logs = [];
    private int _nextUser = 1, _nextCourse = 1, _nextTopic = 1, _nextMistake = 1, _nextLog = 1;

    public InMemoryVaultRepository() => SeedDemoStudent();

    // ---- Accounts ------------------------------------------------------------
    public Task<User?> GetUserByUsernameAsync(string username)
    {
        lock (_gate)
            return Task.FromResult(_users.FirstOrDefault(u => string.Equals(u.Username, username, StringComparison.OrdinalIgnoreCase)));
    }

    public Task<User?> GetUserByIdAsync(int id)
    {
        lock (_gate) return Task.FromResult(_users.FirstOrDefault(u => u.Id == id));
    }

    public Task<User> AddUserAsync(User user)
    {
        lock (_gate)
        {
            user.Id = _nextUser++;
            _users.Add(user);
            return Task.FromResult(user);
        }
    }

    public Task UpdateUserAsync(User user) => Task.CompletedTask;

    // ---- Courses & topics ----------------------------------------------------
    public Task<IReadOnlyList<Course>> GetCoursesAsync(int userId)
    {
        lock (_gate) return Task.FromResult<IReadOnlyList<Course>>(_courses.Where(c => c.UserId == userId).ToList());
    }

    public Task<Course> AddCourseAsync(Course course)
    {
        lock (_gate)
        {
            course.Id = _nextCourse++;
            _courses.Add(course);
            return Task.FromResult(course);
        }
    }

    public Task DeleteCourseAsync(int userId, int courseId)
    {
        lock (_gate)
        {
            var mistakeIds = _mistakes.Where(m => m.UserId == userId && m.CourseId == courseId).Select(m => m.Id).ToHashSet();
            _logs.RemoveAll(l => mistakeIds.Contains(l.MistakeId));
            _mistakes.RemoveAll(m => mistakeIds.Contains(m.Id));
            _topics.RemoveAll(t => t.UserId == userId && t.CourseId == courseId);
            _courses.RemoveAll(c => c.UserId == userId && c.Id == courseId);
        }
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Topic>> GetTopicsAsync(int userId)
    {
        lock (_gate) return Task.FromResult<IReadOnlyList<Topic>>(_topics.Where(t => t.UserId == userId).ToList());
    }

    public Task<Topic> AddTopicAsync(Topic topic)
    {
        lock (_gate)
        {
            topic.Id = _nextTopic++;
            foreach (var p in topic.Prerequisites)
                p.TopicId = topic.Id;
            _topics.Add(topic);
            return Task.FromResult(topic);
        }
    }

    public Task UpdateTopicAsync(Topic topic)
    {
        lock (_gate)
        {
            foreach (var p in topic.Prerequisites)
                p.TopicId = topic.Id;
        }
        return Task.CompletedTask;
    }

    public Task DeleteTopicAsync(int userId, int topicId)
    {
        lock (_gate)
        {
            var mistakeIds = _mistakes.Where(m => m.UserId == userId && m.TopicId == topicId).Select(m => m.Id).ToHashSet();
            _logs.RemoveAll(l => mistakeIds.Contains(l.MistakeId));
            _mistakes.RemoveAll(m => mistakeIds.Contains(m.Id));

            foreach (var t in _topics.Where(t => t.UserId == userId))
            {
                var toRemove = t.Prerequisites.Where(p => p.PrerequisiteTopicId == topicId).ToList();
                foreach (var edge in toRemove)
                    t.Prerequisites.Remove(edge);
            }

            _topics.RemoveAll(t => t.UserId == userId && t.Id == topicId);
        }
        return Task.CompletedTask;
    }

    // ---- Mistakes & review logs ----------------------------------------------
    public Task<IReadOnlyList<Mistake>> GetMistakesAsync(int userId)
    {
        lock (_gate) return Task.FromResult<IReadOnlyList<Mistake>>(_mistakes.Where(m => m.UserId == userId).ToList());
    }

    public Task<Mistake> AddMistakeAsync(Mistake mistake)
    {
        lock (_gate)
        {
            mistake.Id = _nextMistake++;
            _mistakes.Add(mistake);
            return Task.FromResult(mistake);
        }
    }

    public Task UpdateMistakeAsync(Mistake mistake) => Task.CompletedTask;

    public Task DeleteMistakeAsync(int userId, int mistakeId)
    {
        lock (_gate)
        {
            _mistakes.RemoveAll(m => m.UserId == userId && m.Id == mistakeId);
            _logs.RemoveAll(l => l.UserId == userId && l.MistakeId == mistakeId);
        }
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<ReviewLog>> GetReviewLogsAsync(int userId)
    {
        lock (_gate) return Task.FromResult<IReadOnlyList<ReviewLog>>(_logs.Where(l => l.UserId == userId).ToList());
    }

    public Task AddReviewLogAsync(ReviewLog log)
    {
        lock (_gate)
        {
            log.Id = _nextLog++;
            _logs.Add(log);
        }
        return Task.CompletedTask;
    }

    // ---- Demo data -----------------------------------------------------------
    private void SeedDemoStudent()
    {
        var user = new User
        {
            Id = _nextUser++,
            Username = "demo",
            Nickname = "Demo Student",
            Phone = "09170000000",
            Email = "demo@example.com",
            PasswordHash = Passwords.Hash("Demo1234!"),
            AcademicLevel = "1st year, BS Mathematics",
            CreatedAt = DateTime.UtcNow.AddDays(-35)
        };
        _users.Add(user);
        var uid = user.Id;

        var calculus = new Course { Id = _nextCourse++, UserId = uid, Name = "Calculus" };
        _courses.Add(calculus);

        Topic T(string name, params Topic[] prereqs)
        {
            var id = _nextTopic++;
            var t = new Topic
            {
                Id = id,
                UserId = uid,
                CourseId = calculus.Id,
                Name = name,
                Prerequisites = prereqs.Select(p => new TopicPrerequisite
                {
                    TopicId = id,
                    PrerequisiteTopicId = p.Id
                }).ToList()
            };
            _topics.Add(t);
            return t;
        }

        var derivatives = T("Derivatives");
        var chain = T("Chain Rule", derivatives);
        var implicitD = T("Implicit Differentiation", chain);
        var related = T("Related Rates", derivatives);
        var product = T("Product Rule", derivatives);
        var optimization = T("Optimization", derivatives);
        var integration = T("Integration Basics", derivatives);
        var usub = T("Substitution (u-sub)", integration, chain);

        var today = Clock.Today;
        var rng = new Random(7);

        (int Topic, ErrorType Err, MistakeSource Src, int Ago, string Q, string A, string Note)[] rows =
        [
            (chain.Id,       ErrorType.DidntUnderstand, MistakeSource.Quiz,         30, "d/dx sin(3x^2)", "6x cos(3x^2)", "Forgot the inner derivative."),
            (derivatives.Id, ErrorType.Careless,        MistakeSource.Homework,     28, "Evaluate d/dx x^5 at x = 2", "80", "Arithmetic slip: 5 * 16."),
            (implicitD.Id,   ErrorType.DidntUnderstand, MistakeSource.Quiz,         25, "Find dy/dx if x^2 + y^2 = 25", "-x/y", "Did not know y' appears when differentiating y."),
            (related.Id,     ErrorType.MisreadQuestion, MistakeSource.Homework,     21, "A 10 ft ladder slides down a wall. Find the rate the TOP moves.", "-0.75 ft/s", "Solved for the bottom instead."),
            (chain.Id,       ErrorType.Careless,        MistakeSource.Exam,         18, "d/dx (2x+1)^4", "8(2x+1)^3", "Dropped the factor of 2."),
            (product.Id,     ErrorType.Careless,        MistakeSource.Quiz,         14, "d/dx x^2 e^x", "e^x (x^2 + 2x)", "Sign error."),
            (related.Id,     ErrorType.RanOutOfTime,    MistakeSource.Exam,         12, "Cone filling with water, find dh/dt", "See solution", "Left blank."),
            (implicitD.Id,   ErrorType.RanOutOfTime,    MistakeSource.Exam,         12, "Tangent line to x^3 + y^3 = 6xy at (3,3)", "y = -x + 6", "Left blank."),
            (optimization.Id,ErrorType.DidntUnderstand, MistakeSource.Homework,      9, "Maximize the area of a fenced rectangle with 100 ft of fence", "625 sq ft", "Did not set up the constraint."),
            (usub.Id,        ErrorType.DidntUnderstand, MistakeSource.Quiz,          7, "Integrate 2x cos(x^2)", "sin(x^2) + C", "Could not pick u."),
            (chain.Id,       ErrorType.MisreadQuestion, MistakeSource.Homework,      6, "Find f'(x) for f(x) = sqrt(x^2 + 1)", "x / sqrt(x^2+1)", "Used the wrong function."),
            (derivatives.Id, ErrorType.DidntUnderstand, MistakeSource.Quiz,          5, "Differentiate using the limit definition", "See solution", "Mixed up h and x."),
            (integration.Id, ErrorType.Careless,        MistakeSource.Homework,      4, "Integrate 3x^2 dx", "x^3 + C", "Forgot + C."),
            (product.Id,     ErrorType.Careless,        MistakeSource.Quiz,          3, "d/dx x sin x", "sin x + x cos x", "Wrote only one term."),
            (related.Id,     ErrorType.DidntUnderstand, MistakeSource.PracticeTest,  2, "Balloon radius grows at 2 cm/s, find dV/dt at r = 5", "200*pi cm^3/s", "Unsure which variables change."),
            (implicitD.Id,   ErrorType.Careless,        MistakeSource.Quiz,          1, "Find dy/dx: xy = 1", "-y/x", "Forgot product rule."),
        ];

        foreach (var r in rows)
        {
            var created = today.AddDays(-r.Ago);
            var m = new Mistake
            {
                Id = _nextMistake++, UserId = uid, CourseId = calculus.Id, TopicId = r.Topic,
                ErrorType = r.Err, Source = r.Src, QuestionText = r.Q, CorrectAnswer = r.A, Note = r.Note,
                CreatedAt = created.ToDateTime(new TimeOnly(18, 0))
            };
            SpacedRepetition.Initialize(m, created);

            var pRight = r.Err switch
            {
                ErrorType.Careless => 0.85,
                ErrorType.MisreadQuestion => 0.75,
                ErrorType.RanOutOfTime => 0.6,
                _ => 0.45
            };
            while (m.NextReviewDate is { } due && due < today)
            {
                var ok = rng.NextDouble() < pRight;
                var at = due.ToDateTime(new TimeOnly(19, 0));
                SpacedRepetition.Apply(m, ok, at);
                _logs.Add(new ReviewLog { Id = _nextLog++, UserId = uid, MistakeId = m.Id, ReviewedAt = at, Correct = ok, StageAfter = m.Stage });
            }
            _mistakes.Add(m);
        }
    }
}