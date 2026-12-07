using MistakeVault.Models.Entities;
using static Supabase.Postgrest.Constants;

namespace MistakeVault.Services;

/// <summary>
/// Supabase-backed implementation of <see cref="IVaultRepository"/> using PostgREST (<c>Db.From&lt;T&gt;()</c>)
/// and soft-deletes (<c>DeletedAt == null</c>).
/// </summary>
public class SupabaseVaultRepository(Supabase.Client db) : IVaultRepository
{
    // ---- Accounts ------------------------------------------------------------
    // filter in postgres first so we don't pull the whole users table,
    // then double-check exact match in C# since ILike treats '_' as a wildcard
    public async Task<User?> GetUserByUsernameAsync(string username)
    {
        var res = await db.From<User>()
            .Filter("username", Operator.ILike, username)
            .Where(u => u.DeletedAt == null)
            .Get();

        return res.Models.FirstOrDefault(u =>
            string.Equals(u.Username, username, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<User?> GetUserByEmailAsync(string email)
    {
        var res = await db.From<User>()
            .Filter("email", Operator.ILike, email)
            .Where(u => u.DeletedAt == null)
            .Get();

        return res.Models.FirstOrDefault(u =>
            string.Equals(u.Email, email, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<User?> GetUserByIdAsync(int id) =>
        await db.From<User>()
            .Where(u => u.Id == id && u.DeletedAt == null)
            .Single();

    public async Task<User> AddUserAsync(User user)
    {
        var res = await db.From<User>().Insert(user);
        return res.Models.FirstOrDefault() ?? user;
    }

    public async Task UpdateUserAsync(User user)
    {
        await db.From<User>().Update(user);
    }

    // ---- Courses & topics ----------------------------------------------------
    public async Task<IReadOnlyList<Course>> GetCoursesAsync(int userId)
    {
        var res = await db.From<Course>()
            .Where(c => c.UserId == userId && c.DeletedAt == null)
            .Order(c => c.Id, Ordering.Ascending)
            .Get();
        return res.Models;
    }

    public async Task<Course> AddCourseAsync(Course course)
    {
        var res = await db.From<Course>().Insert(course);
        return res.Models.FirstOrDefault() ?? course;
    }

    public async Task DeleteCourseAsync(int userId, int courseId)
    {
        var now = DateTime.UtcNow;

        var mistakesRes = await db.From<Mistake>()
            .Where(m => m.UserId == userId && m.CourseId == courseId && m.DeletedAt == null)
            .Get();
        foreach (var m in mistakesRes.Models)
        {
            await SoftDeleteLogsForMistakeAsync(userId, m.Id, now);
            m.DeletedAt = now;
            await db.From<Mistake>().Update(m);
        }

        // load the user's topics first, then stitch their prereq links onto them
        var topicsRes = await db.From<Topic>()
            .Where(t => t.UserId == userId && t.CourseId == courseId && t.DeletedAt == null)
            .Get();
        foreach (var t in topicsRes.Models)
        {
            await SoftDeletePrerequisiteLinksForTopicAsync(t.Id, now);
            t.DeletedAt = now;
            await db.From<Topic>().Update(t);
        }

        var course = await db.From<Course>()
            .Where(c => c.UserId == userId && c.Id == courseId && c.DeletedAt == null)
            .Single();
        if (course is not null)
        {
            course.DeletedAt = now;
            await db.From<Course>().Update(course);
        }
    }

    public async Task<IReadOnlyList<Topic>> GetTopicsAsync(int userId)
    {
        // load the user's topics first, then stitch their prereq links onto them
        var topicsRes = await db.From<Topic>()
            .Where(t => t.UserId == userId && t.DeletedAt == null)
            .Order(t => t.Id, Ordering.Ascending)
            .Get();

        var topics = topicsRes.Models;
        if (topics.Count == 0) return topics;

        var topicIds = topics.Select(t => t.Id).ToHashSet();
        var linksRes = await db.From<TopicPrerequisite>()
            .Where(p => p.DeletedAt == null)
            .Get();

        var byTopic = linksRes.Models
            .Where(p => topicIds.Contains(p.TopicId) && topicIds.Contains(p.PrerequisiteTopicId))
            .GroupBy(p => p.TopicId)
            .ToDictionary(g => g.Key, g => g.ToList());

        foreach (var t in topics)
            t.Prerequisites = byTopic.TryGetValue(t.Id, out var list) ? list : [];

        return topics;
    }

    public async Task<Topic> AddTopicAsync(Topic topic)
    {
        var prereqs = topic.Prerequisites.ToList();
        var res = await db.From<Topic>().Insert(topic);
        var created = res.Models.FirstOrDefault() ?? topic;

        foreach (var p in prereqs)
        {
            p.TopicId = created.Id;
            await UpsertPrerequisiteLinkAsync(p.TopicId, p.PrerequisiteTopicId);
        }

        created.Prerequisites = prereqs;
        return created;
    }

    public async Task UpdateTopicAsync(Topic topic)
    {
        await db.From<Topic>().Update(topic);

        var existingRes = await db.From<TopicPrerequisite>()
            .Where(p => p.TopicId == topic.Id && p.DeletedAt == null)
            .Get();

        var desiredIds = topic.Prerequisites.Select(p => p.PrerequisiteTopicId).ToHashSet();
        var existingIds = existingRes.Models.Select(p => p.PrerequisiteTopicId).ToHashSet();

        foreach (var toAdd in desiredIds.Where(id => !existingIds.Contains(id)))
            await UpsertPrerequisiteLinkAsync(topic.Id, toAdd);

        var now = DateTime.UtcNow;
        foreach (var edge in existingRes.Models.Where(p => !desiredIds.Contains(p.PrerequisiteTopicId)))
        {
            edge.DeletedAt = now;
            await db.From<TopicPrerequisite>().Update(edge);
        }
    }

    public async Task DeleteTopicAsync(int userId, int topicId)
    {
        var now = DateTime.UtcNow;

        var mistakesRes = await db.From<Mistake>()
            .Where(m => m.UserId == userId && m.TopicId == topicId && m.DeletedAt == null)
            .Get();
        foreach (var m in mistakesRes.Models)
        {
            await SoftDeleteLogsForMistakeAsync(userId, m.Id, now);
            m.DeletedAt = now;
            await db.From<Mistake>().Update(m);
        }

        await SoftDeletePrerequisiteLinksForTopicAsync(topicId, now);

        var topic = await db.From<Topic>()
            .Where(t => t.UserId == userId && t.Id == topicId && t.DeletedAt == null)
            .Single();
        if (topic is not null)
        {
            topic.DeletedAt = now;
            await db.From<Topic>().Update(topic);
        }
    }

    // ---- Mistakes & review logs ----------------------------------------------
    public async Task<IReadOnlyList<Mistake>> GetMistakesAsync(int userId)
    {
        var res = await db.From<Mistake>()
            .Where(m => m.UserId == userId && m.DeletedAt == null)
            .Order(m => m.Id, Ordering.Ascending)
            .Get();
        return res.Models;
    }

    public async Task<Mistake> AddMistakeAsync(Mistake mistake)
    {
        var res = await db.From<Mistake>().Insert(mistake);
        return res.Models.FirstOrDefault() ?? mistake;
    }

    public async Task UpdateMistakeAsync(Mistake mistake)
    {
        await db.From<Mistake>().Update(mistake);
    }

    public async Task DeleteMistakeAsync(int userId, int mistakeId)
    {
        var now = DateTime.UtcNow;
        await SoftDeleteLogsForMistakeAsync(userId, mistakeId, now);

        var mistake = await db.From<Mistake>()
            .Where(m => m.UserId == userId && m.Id == mistakeId && m.DeletedAt == null)
            .Single();
        if (mistake is not null)
        {
            mistake.DeletedAt = now;
            await db.From<Mistake>().Update(mistake);
        }
    }

    public async Task<IReadOnlyList<ReviewLog>> GetReviewLogsAsync(int userId)
    {
        var res = await db.From<ReviewLog>()
            .Where(l => l.UserId == userId && l.DeletedAt == null)
            .Order(l => l.Id, Ordering.Ascending)
            .Get();
        return res.Models;
    }

    public async Task AddReviewLogAsync(ReviewLog log)
    {
        await db.From<ReviewLog>().Insert(log);
    }

    // ---- Helpers -------------------------------------------------------------
    // if a link was soft-deleted before, just clear deleted_at instead of inserting a duplicate PK
    private async Task UpsertPrerequisiteLinkAsync(int topicId, int prereqId)
    {
        var existing = await db.From<TopicPrerequisite>()
            .Where(p => p.TopicId == topicId && p.PrerequisiteTopicId == prereqId)
            .Single();

        if (existing is not null)
        {
            existing.DeletedAt = null;
            await db.From<TopicPrerequisite>().Update(existing);
        }
        else
        {
            await db.From<TopicPrerequisite>().Insert(new TopicPrerequisite
            {
                TopicId = topicId,
                PrerequisiteTopicId = prereqId
            });
        }
    }

    private async Task SoftDeletePrerequisiteLinksForTopicAsync(int topicId, DateTime now)
    {
        var asTopic = await db.From<TopicPrerequisite>()
            .Where(p => p.TopicId == topicId && p.DeletedAt == null)
            .Get();
        foreach (var edge in asTopic.Models)
        {
            edge.DeletedAt = now;
            await db.From<TopicPrerequisite>().Update(edge);
        }

        var asPrereq = await db.From<TopicPrerequisite>()
            .Where(p => p.PrerequisiteTopicId == topicId && p.DeletedAt == null)
            .Get();
        foreach (var edge in asPrereq.Models)
        {
            edge.DeletedAt = now;
            await db.From<TopicPrerequisite>().Update(edge);
        }
    }

    private async Task SoftDeleteLogsForMistakeAsync(int userId, int mistakeId, DateTime now)
    {
        var logsRes = await db.From<ReviewLog>()
            .Where(l => l.UserId == userId && l.MistakeId == mistakeId && l.DeletedAt == null)
            .Get();
        foreach (var log in logsRes.Models)
        {
            log.DeletedAt = now;
            await db.From<ReviewLog>().Update(log);
        }
    }
}
