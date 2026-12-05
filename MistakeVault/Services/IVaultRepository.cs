using MistakeVault.Models.Entities;

namespace MistakeVault.Services;

/// <summary>
/// The only seam between the app and its storage. Implement this with EF Core / Dapper / an API
/// to connect a real relational database, then change the registration in Program.cs.
/// Every read is scoped to one student (userId); students never see each other's data.
/// </summary>
public interface IVaultRepository
{
    // Accounts
    Task<User?> GetUserByUsernameAsync(string username);
    Task<User?> GetUserByIdAsync(int id);
    Task<User> AddUserAsync(User user);
    Task UpdateUserAsync(User user);

    // Courses and topics (student-managed)
    Task<IReadOnlyList<Course>> GetCoursesAsync(int userId);
    Task<Course> AddCourseAsync(Course course);
    /// <summary>Also deletes the course's topics, mistakes and their review logs.</summary>
    Task DeleteCourseAsync(int userId, int courseId);

    Task<IReadOnlyList<Topic>> GetTopicsAsync(int userId);
    Task<Topic> AddTopicAsync(Topic topic);
    /// <summary>Persists changes to the topic, including its prerequisite links.</summary>
    Task UpdateTopicAsync(Topic topic);
    /// <summary>Also deletes the topic's mistakes and removes it from other topics' prerequisites.</summary>
    Task DeleteTopicAsync(int userId, int topicId);

    // Mistakes and review history
    Task<IReadOnlyList<Mistake>> GetMistakesAsync(int userId);
    Task<Mistake> AddMistakeAsync(Mistake mistake);
    Task UpdateMistakeAsync(Mistake mistake);
    Task DeleteMistakeAsync(int userId, int mistakeId);

    Task<IReadOnlyList<ReviewLog>> GetReviewLogsAsync(int userId);
    Task AddReviewLogAsync(ReviewLog log);
}