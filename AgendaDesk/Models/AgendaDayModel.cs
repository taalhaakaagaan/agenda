using System;
using System.Collections.ObjectModel;

namespace AgendaDesk.Models;

public class AgendaDayModel
{
    public DateTime Date { get; set; }
    public ObservableCollection<ActivityModel> Activities { get; } = new();
    public ObservableCollection<ReflectionEntry> Reflections { get; } = new();
    public string Summary { get; set; } = string.Empty;
}
