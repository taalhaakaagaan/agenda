namespace AgendaDesk.Models;

public class AgendaPulseModel
{
    public int FocusStreak { get; set; }
    public int ActiveDaysThisWeek { get; set; }
    public int BlocksThisWeek { get; set; }
    public double WeeklyPlannedHours { get; set; }
}
