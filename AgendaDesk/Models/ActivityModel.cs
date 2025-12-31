using System;

namespace AgendaDesk.Models;

public class ActivityModel
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public TimeSpan Start { get; set; }
    public TimeSpan End { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Note { get; set; } = string.Empty;
    public AgendaTag Tag { get; set; } = AgendaTag.Spor;

    public int DurationMinutes => (int)(End - Start).TotalMinutes;
}
