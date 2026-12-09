using System.Text.Json.Serialization;

namespace EventsService.Application.DTO;

/// <summary>
/// Выходные данные запросов GET.
/// </summary>
/// <param name="source"></param>
public class EventOutputData() : EventInputData()
{
    [JsonInclude]
    public Guid Id { get; internal init; }

    [JsonInclude]
    public int AvailableSeats { get; internal init; }

    [JsonInclude]
    public decimal FillRate { get; internal init; }

    public override bool Equals(object? obj)
    {
        if (ReferenceEquals(this, obj))
            return true;

        if (obj is EventOutputData outputData)
            return Id == outputData.Id
                && AvailableSeats == outputData.AvailableSeats
                && Math.Abs(FillRate - outputData.FillRate) <= 0.005m
                && base.Equals((EventInputData)obj);

        return base.Equals(obj);
    }

    public override int GetHashCode() => Id.GetHashCode();
}