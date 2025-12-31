#pragma once

#ifdef AGENDA_NATIVE_EXPORTS
#define AGENDA_API __declspec(dllexport)
#else
#define AGENDA_API __declspec(dllimport)
#endif

#ifdef __cplusplus
extern "C" {
#endif

typedef struct AgendaBlockNative {
    int startMinutes;
    int endMinutes;
    int tag;
} AgendaBlockNative;

typedef struct AgendaStatsNative {
    int totalMinutes;
    int freeMinutes;
    int dominantTag;
    int focusDriftMinutes;
} AgendaStatsNative;

typedef struct AgendaValidationNative {
    int isValid;
    int overlapDetected;
    int invalidSpanIndex;
    int spanCount;
} AgendaValidationNative;

AGENDA_API void __stdcall Agenda_CalculateStats(const AgendaBlockNative* blocks, int count, AgendaStatsNative* stats);
AGENDA_API void __stdcall Agenda_ValidateAgenda(const AgendaBlockNative* blocks, int count, AgendaValidationNative* report);
AGENDA_API int __stdcall Agenda_ParseTime(const wchar_t* timeLabel);
AGENDA_API void __stdcall Agenda_FormatMinutes(int minutes, wchar_t* buffer, int bufferLength);

#ifdef __cplusplus
}
#endif
