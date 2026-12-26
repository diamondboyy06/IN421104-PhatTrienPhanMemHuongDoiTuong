namespace EduHub.Domain.Entities;

public class Event
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public Guid ClubId { get; private set; }
    public string Location { get; private set; } = string.Empty;
    public DateTime StartTime { get; private set; }
    public int Capacity { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

    private Event() { }

    public static Event Create(string name, Guid clubId, DateTime startTime, int capacity,
        string? description = null, string? location = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (capacity <= 0) throw new ArgumentException("Capacity must be positive");
        return new Event
        {
            Name = name, ClubId = clubId, StartTime = startTime, Capacity = capacity,
            Description = description ?? string.Empty, Location = location ?? string.Empty
        };
    }

    public void Update(string name, string? description, string? location, DateTime startTime, int capacity)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (capacity <= 0) throw new ArgumentException("Capacity must be positive");
        Name = name;
        Description = description ?? string.Empty;
        Location = location ?? string.Empty;
        StartTime = startTime;
        Capacity = capacity;
    }

    public bool IsFull(int registrationCount) => registrationCount >= Capacity;
}
