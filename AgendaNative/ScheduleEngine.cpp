#include "AgendaExport.h"
#include "agenda_core.h"

#include <algorithm>
#include <string>
#include <vector>
#include <windows.h>

namespace {

constexpr int kDayMinutes = 1440;

agenda_block to_core_block(const AgendaBlockNative& nativeBlock) {
    agenda_block block;
    block.start_minutes = nativeBlock.startMinutes;
    block.end_minutes = nativeBlock.endMinutes;
    block.tag = static_cast<agenda_tag>(nativeBlock.tag);
    return block;
}

std::vector<agenda_block> clone_blocks(const AgendaBlockNative* blocks, int count) {
    std::vector<agenda_block> result;
    if (!blocks || count <= 0) {
        return result;
    }
    result.reserve(static_cast<size_t>(count));
    for (int i = 0; i < count; ++i) {
        result.push_back(to_core_block(blocks[i]));
    }
    std::sort(result.begin(), result.end(), [](const agenda_block& a, const agenda_block& b) {
        return a.start_minutes < b.start_minutes;
    });
    return result;
}

std::string wide_to_utf8(const wchar_t* source) {
    if (!source) {
        return {};
    }
    const int sizeNeeded = WideCharToMultiByte(CP_UTF8, 0, source, -1, nullptr, 0, nullptr, nullptr);
    if (sizeNeeded <= 0) {
        return {};
    }
    std::string buffer(static_cast<size_t>(sizeNeeded), '\0');
    WideCharToMultiByte(CP_UTF8, 0, source, -1, buffer.data(), sizeNeeded, nullptr, nullptr);
    return buffer;
}

void utf8_to_wide(const char* source, wchar_t* destination, int destinationLength) {
    if (!source || !destination || destinationLength <= 0) {
        return;
    }
    MultiByteToWideChar(CP_UTF8, 0, source, -1, destination, destinationLength);
}

}

extern "C" {

void __stdcall Agenda_CalculateStats(const AgendaBlockNative* blocks, int count, AgendaStatsNative* stats) {
    if (!stats) {
        return;
    }
    auto cloned = clone_blocks(blocks, count);
    agenda_stats nativeStats;
    if (agenda_calculate_stats(cloned.empty() ? nullptr : cloned.data(), cloned.size(), &nativeStats) != 0) {
        stats->totalMinutes = 0;
        stats->freeMinutes = kDayMinutes;
        stats->dominantTag = AGENDA_TAG_WORK;
        stats->focusDriftMinutes = 0;
        return;
    }
    stats->totalMinutes = nativeStats.total_minutes;
    stats->freeMinutes = nativeStats.free_minutes;
    stats->dominantTag = static_cast<int>(nativeStats.dominant_tag);
    stats->focusDriftMinutes = nativeStats.focus_drift_minutes;
}

void __stdcall Agenda_ValidateAgenda(const AgendaBlockNative* blocks, int count, AgendaValidationNative* report) {
    if (!report) {
        return;
    }
    auto cloned = clone_blocks(blocks, count);
    agenda_validation validation;
    agenda_validate_blocks(cloned.empty() ? nullptr : cloned.data(), cloned.size(), &validation);
    report->isValid = validation.is_valid;
    report->overlapDetected = validation.overlap_detected;
    report->invalidSpanIndex = validation.invalid_span_index;
    report->spanCount = validation.span_count;
}

int __stdcall Agenda_ParseTime(const wchar_t* timeLabel) {
    const std::string utf8 = wide_to_utf8(timeLabel);
    return agenda_minutes_from_label(utf8.empty() ? nullptr : utf8.c_str());
}

void __stdcall Agenda_FormatMinutes(int minutes, wchar_t* buffer, int bufferLength) {
    if (!buffer || bufferLength <= 0) {
        return;
    }
    char ascii[32];
    agenda_format_minutes(minutes, ascii, sizeof(ascii));
    utf8_to_wide(ascii, buffer, bufferLength);
}

}
