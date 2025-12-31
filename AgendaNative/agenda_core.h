#pragma once

#include <stddef.h>

#ifdef __cplusplus
extern "C" {
#endif

typedef enum agenda_tag {
    AGENDA_TAG_WORK = 0,
    AGENDA_TAG_FOCUS = 1,
    AGENDA_TAG_SELF = 2,
    AGENDA_TAG_GROWTH = 3
} agenda_tag;

typedef struct agenda_block {
    int start_minutes;
    int end_minutes;
    agenda_tag tag;
} agenda_block;

typedef struct agenda_stats {
    int total_minutes;
    int free_minutes;
    agenda_tag dominant_tag;
    int focus_drift_minutes;
} agenda_stats;

typedef struct agenda_validation {
    int is_valid;
    int overlap_detected;
    int invalid_span_index;
    int span_count;
} agenda_validation;

int agenda_calculate_stats(const agenda_block* blocks, size_t count, agenda_stats* out_stats);
void agenda_validate_blocks(const agenda_block* blocks, size_t count, agenda_validation* report);
int agenda_minutes_from_label(const char* label);
void agenda_format_minutes(int minutes, char* buffer, size_t buffer_length);

#ifdef __cplusplus
}
#endif
