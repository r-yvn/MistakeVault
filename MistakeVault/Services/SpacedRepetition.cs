// SpacedRepetition.cs
using MistakeVault.Models.Entities;

namespace MistakeVault.Services;

/// <summary>
/// Fixed review ladder: 1 day -> 3 days -> 7 days -> 14 days -> Mastered.
///  - A new mistake is first reviewed tomorrow (stage 0, 1 day).
///  - "Got it right" moves one step up the ladder. Passing the 14-day step means Mastered.
///  - "Got it wrong" counts a failed review and sends the card back to tomorrow (stage 0).
/// </summary>
public static class SpacedRepetition
{
    public static readonly int[] Ladder = [1, 3, 7, 14];
    public const int MasteredStage = 4;

    public static void Initialize(Mistake m, DateOnly createdOn)
    {
        m.Stage = 0;
        m.IntervalDays = Ladder[0];
        m.NextReviewDate = createdOn.AddDays(Ladder[0]);
        m.MasteredAt = null;
    }

    public static void Apply(Mistake m, bool correct, DateTime reviewedAt)
    {
        var day = DateOnly.FromDateTime(reviewedAt);
        m.ReviewCount++;
        m.LastReviewedAt = reviewedAt;
        m.LastReviewCorrect = correct;

        if (correct)
        {
            m.Stage = Math.Min(MasteredStage, m.Stage + 1);
            if (m.Stage >= MasteredStage)
            {
                m.IntervalDays = 0;
                m.NextReviewDate = null;
                m.MasteredAt = reviewedAt;
            }
            else
            {
                m.IntervalDays = Ladder[m.Stage];
                m.NextReviewDate = day.AddDays(m.IntervalDays);
            }
        }
        else
        {
            m.FailedReviewCount++;
            m.Stage = 0;
            m.IntervalDays = Ladder[0];
            m.NextReviewDate = day.AddDays(Ladder[0]);
            m.MasteredAt = null;
        }
    }

    public static string PreviewRight(Mistake m) =>
        m.Stage + 1 >= MasteredStage ? "becomes Mastered" : $"back in {Ladder[m.Stage + 1]} days";
}