using MongoDB.Bson.Serialization.Attributes;

namespace PSPad.Api.Points;

public sealed class PointsProgress
{
    [BsonId]
    public Guid Id { get; set; }

    [BsonElement("userId")]
    public Guid UserId { get; set; }

    [BsonElement("seq")]
    public long Seq { get; set; }
}
