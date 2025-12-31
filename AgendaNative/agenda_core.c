#include "agenda_core.h"

#include <ctype.h>
#include <stdio.h>
#include <string.h>

#define DAY_MINUTES 1440

static int clamp_non_negative(int value) {
    return value < 0 ? 0 : value;
}

int agenda_calculate_stats(const agenda_block* blocks, size_t count, agenda_stats* out_stats) {
    if (!out_stats) {
        return 1;
    }
    out_stats->total_minutes = 0;
    out_stats->free_minutes = DAY_MINUTES;
    out_stats->dominant_tag = AGENDA_TAG_WORK;
    out_stats->focus_drift_minutes = 0;

    if (!blocks || count == 0) {
        return 0;
    }

    int totals[4] = {0};
    int last_end = blocks[0].start_minutes;
    for (size_t i = 0; i < count; ++i) {
        const agenda_block current = blocks[i];
        const int span = current.end_minutes - current.start_minutes;
        if (span <= 0) {
            return 2;
        }
        out_stats->total_minutes += span;
        if (current.tag >= AGENDA_TAG_WORK && current.tag <= AGENDA_TAG_GROWTH) {
            totals[current.tag] += span;
        }
        if ((int)i > 0) {
            if (current.start_minutes > last_end) {
                out_stats->focus_drift_minutes += current.start_minutes - last_end;
            } else if (current.start_minutes < last_end) {
                out_stats->focus_drift_minutes += last_end - current.start_minutes;
            }
        }
        last_end = current.end_minutes;
    }

    out_stats->free_minutes = clamp_non_negative(DAY_MINUTES - out_stats->total_minutes);

    int max_tag_index = 0;
    int max_value = totals[0];
    for (int i = 1; i < 4; ++i) {
        if (totals[i] > max_value) {
            max_value = totals[i];
            max_tag_index = i;
        }
    }
    out_stats->dominant_tag = (agenda_tag)max_tag_index;
    return 0;
}

void agenda_validate_blocks(const agenda_block* blocks, size_t count, agenda_validation* report) {
    if (!report) {
        return;
    }
    report->is_valid = 1;
    report->overlap_detected = 0;
    report->invalid_span_index = -1;
    report->span_count = (int)count;

    if (!blocks || count == 0) {
        return;
    }

    int last_end = -1;
    for (size_t i = 0; i < count; ++i) {
        const agenda_block current = blocks[i];
        if (current.start_minutes < 0 || current.end_minutes > DAY_MINUTES || current.end_minutes <= current.start_minutes) {
            report->is_valid = 0;
            report->invalid_span_index = (int)i;
            return;
        }
        if ((int)i > 0 && current.start_minutes < last_end) {
            report->is_valid = 0;
            report->overlap_detected = 1;
            report->invalid_span_index = (int)i;
            return;
        }
        last_end = current.end_minutes;
    }
}

static int digit_to_int(char c) {
    return c - '0';
}

int agenda_minutes_from_label(const char* label) {
    if (!label) {
        return -1;
    }
    if (strlen(label) < 4) {
        return -1;
    }
    int hours = 0;
    int minutes = 0;
    if (isdigit((unsigned char)label[0]) && isdigit((unsigned char)label[1])) {
        hours = digit_to_int(label[0]) * 10 + digit_to_int(label[1]);
    } else {
        return -1;
    }
    const char* minute_ptr = label + 2;
    if (*minute_ptr == ':' || *minute_ptr == '.') {
        minute_ptr++;
    }
    if (!isdigit((unsigned char)minute_ptr[0])) {
        return -1;
    }
    minutes = digit_to_int(minute_ptr[0]) * 10;
    if (isdigit((unsigned char)minute_ptr[1])) {
        minutes += digit_to_int(minute_ptr[1]);
    } else {
        return -1;
    }
    const int total = hours * 60 + minutes;
    if (total < 0 || total > DAY_MINUTES) {
        return -1;
    }
    return total;
}

void agenda_format_minutes(int minutes, char* buffer, size_t buffer_length) {
    if (!buffer || buffer_length == 0) {
        return;
    }
    if (minutes <= 0) {
        snprintf(buffer, buffer_length, "0m");
        return;
    }
    const int hours = minutes / 60;
    const int mins = minutes % 60;
    if (hours > 0 && mins > 0) {
        snprintf(buffer, buffer_length, "%dh %dm", hours, mins);
    } else if (hours > 0) {
        snprintf(buffer, buffer_length, "%dh", hours);
    } else {
        snprintf(buffer, buffer_length, "%dm", mins);
    }
}
