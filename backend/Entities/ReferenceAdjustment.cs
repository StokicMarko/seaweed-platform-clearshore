namespace Entities;

/// One approved adjustment of the reference total. Positive = added, negative = subtracted.
public class ReferenceAdjustment
{
    public int Id { get; set; }
    public decimal KilometersChanged { get; set; }
    public DateTimeOffset PublishedAt { get; set; }
}