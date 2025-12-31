using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using AgendaDesk.Infrastructure;
using AgendaDesk.Models;
using AgendaDesk.Services;

namespace AgendaDesk.ViewModels;

public class MainViewModel : INotifyPropertyChanged
{
    private const int DayMinutes = 24 * 60;
    private readonly AgendaStorageService _storageService = new();
    private readonly AgendaComputationService _computationService = new();
    private readonly Dictionary<string, AgendaDayModel> _days;
    private readonly ObservableCollection<TagSliceModel> _tagSlices = new();

    private AgendaDayModel _currentDay;
    private DateTime _selectedDate;
    private string _startTimeInput = "08:00";
    private string _endTimeInput = "09:00";
    private string _activityTitle = string.Empty;
    private string _activityNote = string.Empty;
    private string _daySummary = string.Empty;
    private string _reflectionInput = string.Empty;
    private AgendaTag _selectedTag = AgendaTag.Spor;
    private AgendaStatsModel _stats = new();
    private AgendaPulseModel _pulse = new();
    private string _statusMessage = string.Empty;
    private string _statusTone = "neutral";

    public MainViewModel()
    {
        _days = _storageService.Load();
        _selectedDate = DateTime.Today;
        _currentDay = GetOrCreateDay(_selectedDate);
        DaySummary = _currentDay.Summary;
        RefreshInsights();

        AddActivityCommand = new RelayCommand(_ => AddActivity(), _ => CanAddActivity());
        RemoveActivityCommand = new RelayCommand(activity => RemoveActivity(activity as ActivityModel));
        SaveSummaryCommand = new RelayCommand(_ => SaveSummary());
        AddReflectionCommand = new RelayCommand(_ => AddReflection(), _ => !string.IsNullOrWhiteSpace(ReflectionInput));
        JumpTodayCommand = new RelayCommand(_ => SelectedDate = DateTime.Today);
        SetStatus("Hazır.", "info");
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public DateTime SelectedDate
    {
        get => _selectedDate;
        set
        {
            if (value.Date == _selectedDate.Date)
            {
                return;
            }
            _selectedDate = value.Date;
            _currentDay = GetOrCreateDay(_selectedDate);
            DaySummary = _currentDay.Summary;
            RaisePropertyChanged(nameof(CurrentDay));
            RaisePropertyChanged(nameof(Activities));
            RaisePropertyChanged(nameof(Reflections));
            RaisePropertyChanged();
            RefreshInsights();
        }
    }

    public AgendaDayModel CurrentDay => _currentDay;
    public ObservableCollection<ActivityModel> Activities => _currentDay.Activities;
    public ObservableCollection<ReflectionEntry> Reflections => _currentDay.Reflections;

    public string StartTimeInput
    {
        get => _startTimeInput;
        set
        {
            _startTimeInput = value;
            RaisePropertyChanged();
            RaiseCanExecutes();
        }
    }

    public string EndTimeInput
    {
        get => _endTimeInput;
        set
        {
            _endTimeInput = value;
            RaisePropertyChanged();
            RaiseCanExecutes();
        }
    }

    public string ActivityTitle
    {
        get => _activityTitle;
        set
        {
            _activityTitle = value;
            RaisePropertyChanged();
            RaiseCanExecutes();
        }
    }

    public string ActivityNote
    {
        get => _activityNote;
        set
        {
            _activityNote = value;
            RaisePropertyChanged();
        }
    }

    public AgendaTag SelectedTag
    {
        get => _selectedTag;
        set
        {
            _selectedTag = value;
            RaisePropertyChanged();
        }
    }

    public string DaySummary
    {
        get => _daySummary;
        set
        {
            _daySummary = value;
            RaisePropertyChanged();
        }
    }

    public string ReflectionInput
    {
        get => _reflectionInput;
        set
        {
            _reflectionInput = value;
            RaisePropertyChanged();
            RaiseCanExecutes();
        }
    }

    public AgendaStatsModel Stats
    {
        get => _stats;
        private set
        {
            _stats = value;
            RaisePropertyChanged();
            RaisePropertyChanged(nameof(PlannedCoverage));
            RaisePropertyChanged(nameof(PlannedCoveragePercent));
            RaisePropertyChanged(nameof(PlannedCoveragePercentValue));
        }
    }

    public double PlannedCoverage => Math.Clamp((_stats?.PlannedMinutes ?? 0) / (double)DayMinutes, 0, 1);

    public string PlannedCoveragePercent => $"{Math.Round(PlannedCoverage * 100)}%";

    public double PlannedCoveragePercentValue => PlannedCoverage * 100d;

    public IEnumerable<TagSliceModel> TagSlices => _tagSlices;

    public AgendaPulseModel Pulse
    {
        get => _pulse;
        private set
        {
            _pulse = value;
            RaisePropertyChanged();
        }
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set
        {
            _statusMessage = value;
            RaisePropertyChanged();
        }
    }

    public string StatusTone
    {
        get => _statusTone;
        private set
        {
            _statusTone = value;
            RaisePropertyChanged();
        }
    }

    public ICommand AddActivityCommand { get; }
    public ICommand RemoveActivityCommand { get; }
    public ICommand SaveSummaryCommand { get; }
    public ICommand AddReflectionCommand { get; }
    public ICommand JumpTodayCommand { get; }

    public IEnumerable<KeyValuePair<DateTime, AgendaDayModel>> CalendarHeatmap =>
        _days.Values
            .OrderByDescending(d => d.Date)
            .Take(10)
            .Select(d => new KeyValuePair<DateTime, AgendaDayModel>(d.Date, d));

    private void AddActivity()
    {
        if (!_computationService.TryParseTime(StartTimeInput, out var start) ||
            !_computationService.TryParseTime(EndTimeInput, out var end))
        {
            SetStatus("Saat formatı HH:MM olmalı.", "warn");
            return;
        }

        if (end <= start)
        {
            SetStatus("Bitiş, başlangıçtan sonra olmalı.", "warn");
            return;
        }

        var activity = new ActivityModel
        {
            Start = start,
            End = end,
            Title = ActivityTitle.Trim(),
            Note = ActivityNote.Trim(),
            Tag = SelectedTag
        };

        InsertActivity(activity);

        if (!_computationService.ValidateAgenda(Activities, out var error))
        {
            Activities.Remove(activity);
            SetStatus(error ?? "Geçersiz plan.", "warn");
            return;
        }

        PersistChanges();
        RefreshInsights();
        SetStatus("Aktivite eklendi.", "success");
        ResetActivityForm();
    }

    private void InsertActivity(ActivityModel activity)
    {
        var index = Activities.TakeWhile(a => a.Start <= activity.Start).Count();
        Activities.Insert(index, activity);
    }

    private void RemoveActivity(ActivityModel? activity)
    {
        if (activity == null)
        {
            return;
        }
        Activities.Remove(activity);
        PersistChanges();
        RefreshInsights();
        SetStatus("Aktivite silindi.", "info");
    }

    private void SaveSummary()
    {
        _currentDay.Summary = DaySummary.Trim();
        PersistChanges();
        SetStatus("Gün sonu notu kaydedildi.", "success");
    }

    private void AddReflection()
    {
        if (string.IsNullOrWhiteSpace(ReflectionInput))
        {
            return;
        }
        Reflections.Insert(0, new ReflectionEntry
        {
            Text = ReflectionInput.Trim()
        });
        if (Reflections.Count > 8)
        {
            Reflections.RemoveAt(Reflections.Count - 1);
        }
        ReflectionInput = string.Empty;
        PersistChanges();
        RefreshInsights();
        SetStatus("Kısa not eklendi.", "info");
    }

    private void ResetActivityForm()
    {
        StartTimeInput = "08:00";
        EndTimeInput = "09:00";
        ActivityTitle = string.Empty;
        ActivityNote = string.Empty;
        SelectedTag = AgendaTag.Spor;
    }

    private AgendaDayModel GetOrCreateDay(DateTime date)
    {
        var key = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        if (_days.TryGetValue(key, out var day))
        {
            return day;
        }

        day = new AgendaDayModel { Date = date };
        _days[key] = day;
        return day;
    }

    private bool CanAddActivity()
    {
        return !string.IsNullOrWhiteSpace(StartTimeInput)
            && !string.IsNullOrWhiteSpace(EndTimeInput)
            && !string.IsNullOrWhiteSpace(ActivityTitle);
    }

    private void RaiseCanExecutes()
    {
        if (AddActivityCommand is RelayCommand add)
        {
            add.RaiseCanExecuteChanged();
        }
        if (AddReflectionCommand is RelayCommand reflect)
        {
            reflect.RaiseCanExecuteChanged();
        }
    }

    private void PersistChanges()
    {
        _storageService.Save(_days.Values);
        RaisePropertyChanged(nameof(CalendarHeatmap));
    }

    private void RefreshInsights()
    {
        Stats = _computationService.ComputeStats(Activities);
        UpdateTagSlices();
        UpdatePulse();
    }

    private void UpdateTagSlices()
    {
        _tagSlices.Clear();
        var total = Activities.Sum(a => a.DurationMinutes);
        if (total <= 0)
        {
            return;
        }

        foreach (var grouping in Activities
                     .GroupBy(a => a.Tag)
                     .OrderByDescending(g => g.Sum(a => a.DurationMinutes)))
        {
            var minutes = grouping.Sum(a => a.DurationMinutes);
            _tagSlices.Add(new TagSliceModel
            {
                Tag = grouping.Key,
                Minutes = minutes,
                Percent = minutes * 100d / total
            });
        }
    }

    private void UpdatePulse()
    {
        var pulse = new AgendaPulseModel
        {
            FocusStreak = CalculateFocusStreak()
        };

        var weekStart = GetWeekStart(DateTime.Today);
        var weeklyMinutes = 0;
        var activeDays = 0;
        var blocks = 0;

        for (var i = 0; i < 7; i++)
        {
            var date = weekStart.AddDays(i);
            var key = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (_days.TryGetValue(key, out var day))
            {
                if (day.Activities.Any())
                {
                    activeDays++;
                }
                blocks += day.Activities.Count;
                weeklyMinutes += day.Activities.Sum(a => a.DurationMinutes);
            }
        }

        pulse.ActiveDaysThisWeek = activeDays;
        pulse.BlocksThisWeek = blocks;
        pulse.WeeklyPlannedHours = Math.Round(weeklyMinutes / 60d, 1);
        Pulse = pulse;
    }

    private int CalculateFocusStreak()
    {
        var streak = 0;
        var cursor = DateTime.Today;
        while (true)
        {
            var key = cursor.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (_days.TryGetValue(key, out var day) && day.Activities.Any())
            {
                streak++;
                cursor = cursor.AddDays(-1);
            }
            else
            {
                break;
            }
        }

        return streak;
    }

    private static DateTime GetWeekStart(DateTime date)
    {
        var mondayIndex = ((int)date.DayOfWeek + 6) % 7;
        return date.Date.AddDays(-mondayIndex);
    }

    private void SetStatus(string message, string tone)
    {
        StatusMessage = message;
        StatusTone = tone;
    }

    private void RaisePropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
