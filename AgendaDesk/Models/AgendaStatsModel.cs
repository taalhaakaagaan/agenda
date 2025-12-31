namespace AgendaDesk.Models;

public class AgendaStatsModel
{
    public string PlannedDuration { get; set; } = "0m";
    public string FreeDuration { get; set; } = "24h";
    public string DominantTag { get; set; } = "—";
    public string FocusDrift { get; set; } = "0m";
    public int PlannedMinutes { get; set; }
    public int FreeMinutes { get; set; } = 24 * 60;
    public int FocusDriftMinutes { get; set; }
    public AgendaTag DominantTagValue { get; set; } = AgendaTag.Spor;
}
