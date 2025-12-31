using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using AgendaDesk.Models;

namespace AgendaDesk.Services;

public class AgendaComputationService
{
    public bool TryParseTime(string value, out TimeSpan result)
    {
        result = TimeSpan.Zero;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        int minutes = NativeMethods.Agenda_ParseTime(value);
        if (minutes < 0)
        {
            return false;
        }

        result = TimeSpan.FromMinutes(minutes);
        return true;
    }

    public AgendaStatsModel ComputeStats(IEnumerable<ActivityModel> activities)
    {
        var snapshot = activities?.OrderBy(a => a.Start).ToArray() ?? Array.Empty<ActivityModel>();
        var blocks = snapshot.Select(a => new AgendaBlockNative
        {
            startMinutes = (int)a.Start.TotalMinutes,
            endMinutes = (int)a.End.TotalMinutes,
            tag = (int)a.Tag
        }).ToArray();

        NativeMethods.Agenda_CalculateStats(blocks, blocks.Length, out var stats);

        var dominantTag = (AgendaTag)stats.dominantTag;

        return new AgendaStatsModel
        {
            PlannedDuration = Format(stats.totalMinutes),
            FreeDuration = Format(stats.freeMinutes),
            FocusDrift = Format(stats.focusDriftMinutes),
            DominantTag = dominantTag.ToString(),
            PlannedMinutes = stats.totalMinutes,
            FreeMinutes = stats.freeMinutes,
            FocusDriftMinutes = stats.focusDriftMinutes,
            DominantTagValue = dominantTag
        };
    }

    public bool ValidateAgenda(IEnumerable<ActivityModel> activities, out string? validationMessage)
    {
        var snapshot = activities?.OrderBy(a => a.Start).ToArray() ?? Array.Empty<ActivityModel>();
        var blocks = snapshot.Select(a => new AgendaBlockNative
        {
            startMinutes = (int)a.Start.TotalMinutes,
            endMinutes = (int)a.End.TotalMinutes,
            tag = (int)a.Tag
        }).ToArray();

        NativeMethods.Agenda_ValidateAgenda(blocks, blocks.Length, out var nativeReport);
        if (nativeReport.isValid == 1)
        {
            validationMessage = null;
            return true;
        }

        if (nativeReport.overlapDetected == 1)
        {
            validationMessage = "Bloklar çakışıyor. Saatleri kontrol edin.";
        }
        else
        {
            validationMessage = "Geçersiz zaman aralığı bulundu.";
        }
        return false;
    }

    private static string Format(int minutes)
    {
        var buffer = new StringBuilder(32);
        NativeMethods.Agenda_FormatMinutes(minutes, buffer, buffer.Capacity);
        return buffer.Length == 0 ? "0m" : buffer.ToString();
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct AgendaBlockNative
    {
        public int startMinutes;
        public int endMinutes;
        public int tag;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct AgendaStatsNative
    {
        public int totalMinutes;
        public int freeMinutes;
        public int dominantTag;
        public int focusDriftMinutes;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct AgendaValidationNative
    {
        public int isValid;
        public int overlapDetected;
        public int invalidSpanIndex;
        public int spanCount;
    }

    private static class NativeMethods
    {
        private const string DllName = "AgendaNative.dll";

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Unicode)]
        public static extern void Agenda_CalculateStats(AgendaBlockNative[] blocks, int count, out AgendaStatsNative stats);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Unicode)]
        public static extern void Agenda_ValidateAgenda(AgendaBlockNative[] blocks, int count, out AgendaValidationNative report);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Unicode)]
        public static extern int Agenda_ParseTime(string timeLabel);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Unicode)]
        public static extern void Agenda_FormatMinutes(int minutes, StringBuilder buffer, int bufferLength);
    }
}
