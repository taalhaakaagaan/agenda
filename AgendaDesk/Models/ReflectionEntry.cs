using System;

namespace AgendaDesk.Models;

public class ReflectionEntry
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Text { get; set; } = string.Empty;
    public DateTime CreatedAt { get; init; } = DateTime.Now;
}
