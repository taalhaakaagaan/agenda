using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using AgendaDesk.Models;

namespace AgendaDesk.Services;

public class AgendaStorageService
{
    private readonly string _storagePath;
    private readonly JsonSerializerOptions _options = new()
    {
        WriteIndented = true
    };

    public AgendaStorageService()
    {
        var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AgendaDesk");
        Directory.CreateDirectory(root);
        _storagePath = Path.Combine(root, "agenda-data.json");
    }

    public Dictionary<string, AgendaDayModel> Load()
    {
        if (!File.Exists(_storagePath))
        {
            return new Dictionary<string, AgendaDayModel>();
        }

        using var stream = File.OpenRead(_storagePath);
        var payload = JsonSerializer.Deserialize<List<AgendaDayDto>>(stream, _options) ?? new List<AgendaDayDto>();
        return payload
            .Select(ToModel)
            .ToDictionary(day => day.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
    }

    public void Save(IEnumerable<AgendaDayModel> days)
    {
        var dtoList = days
            .OrderBy(d => d.Date)
            .Select(ToDto)
            .ToList();
        using var stream = File.Create(_storagePath);
        JsonSerializer.Serialize(stream, dtoList, _options);
    }

    private static AgendaDayDto ToDto(AgendaDayModel model)
    {
        return new AgendaDayDto
        {
            Date = model.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            Summary = model.Summary,
            Activities = model.Activities.Select(a => new ActivityDto
            {
                Id = a.Id,
                Title = a.Title,
                Note = a.Note,
                Tag = a.Tag,
                Start = a.Start.ToString("hh\\:mm"),
                End = a.End.ToString("hh\\:mm")
            }).ToList(),
            Reflections = model.Reflections.Select(r => new ReflectionDto
            {
                Id = r.Id,
                Text = r.Text,
                CreatedAt = r.CreatedAt
            }).ToList()
        };
    }

    private static AgendaDayModel ToModel(AgendaDayDto dto)
    {
        var model = new AgendaDayModel
        {
            Date = DateTime.ParseExact(dto.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture),
            Summary = dto.Summary ?? string.Empty
        };

        foreach (var activity in dto.Activities ?? new List<ActivityDto>())
        {
            model.Activities.Add(new ActivityModel
            {
                Id = activity.Id,
                Title = activity.Title ?? string.Empty,
                Note = activity.Note ?? string.Empty,
                Tag = activity.Tag,
                Start = TimeSpan.Parse(activity.Start ?? "00:00", CultureInfo.InvariantCulture),
                End = TimeSpan.Parse(activity.End ?? "00:00", CultureInfo.InvariantCulture)
            });
        }

        foreach (var reflection in dto.Reflections ?? new List<ReflectionDto>())
        {
            model.Reflections.Add(new ReflectionEntry
            {
                Id = reflection.Id,
                Text = reflection.Text ?? string.Empty,
                CreatedAt = reflection.CreatedAt
            });
        }

        return model;
    }

    private class AgendaDayDto
    {
        public string Date { get; set; } = string.Empty;
        public string Summary { get; set; } = string.Empty;
        public List<ActivityDto> Activities { get; set; } = new();
        public List<ReflectionDto> Reflections { get; set; } = new();
    }

    private class ActivityDto
    {
        public Guid Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Note { get; set; } = string.Empty;
        public AgendaTag Tag { get; set; }
        public string Start { get; set; } = "00:00";
        public string End { get; set; } = "00:00";
    }

    private class ReflectionDto
    {
        public Guid Id { get; set; }
        public string Text { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}
