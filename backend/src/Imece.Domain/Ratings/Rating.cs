using Imece.Domain.Common;

namespace Imece.Domain.Ratings;

/// <summary>İş tamamlandıktan sonra tarafların birbirine verdiği puan. Her taraf bir atama için bir kez puanlar.</summary>
public sealed class Rating : AggregateRoot
{
    public Guid AssignmentId { get; private set; }
    public Guid FromUserId { get; private set; }
    public Guid ToUserId { get; private set; }
    public int Score { get; private set; }
    public string? Comment { get; private set; }

    private Rating() { }

    public static Rating Create(Guid assignmentId, Guid fromUserId, Guid toUserId, int score, string? comment)
    {
        Guard.Against(score is < 1 or > 5, "rating.invalid_score", "Puan 1 ile 5 arasında olmalı.");
        Guard.Against(fromUserId == toUserId, "rating.self", "Kişi kendini puanlayamaz.");
        return new Rating
        {
            AssignmentId = assignmentId,
            FromUserId = fromUserId,
            ToUserId = toUserId,
            Score = score,
            Comment = comment
        };
    }
}
