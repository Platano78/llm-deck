#!/bin/bash
# vram-utils.sh - Shared VRAM monitoring utilities
# Sourced by: router-control.sh
#
# Pure helpers around nvidia-smi. No dependencies beyond nvidia-smi on PATH.

# Get current VRAM usage in MB (integer)
get_vram_used_mb() {
    local result
    result=$(nvidia-smi --query-gpu=memory.used --format=csv,noheader,nounits 2>/dev/null | tr -d ' ')
    if [[ -z "$result" ]]; then
        echo "0"
        return 1
    fi
    echo "$result"
}

# Get total VRAM in MB (integer)
get_vram_total_mb() {
    local result
    result=$(nvidia-smi --query-gpu=memory.total --format=csv,noheader,nounits 2>/dev/null | tr -d ' ')
    if [[ -z "$result" ]]; then
        echo "16384"  # Fallback (16 GB) only if nvidia-smi is unavailable
        return 1
    fi
    echo "$result"
}

# Get free VRAM in MB (integer)
get_vram_free_mb() {
    local result
    result=$(nvidia-smi --query-gpu=memory.free --format=csv,noheader,nounits 2>/dev/null | tr -d ' ')
    if [[ -z "$result" ]]; then
        echo "0"
        return 1
    fi
    echo "$result"
}

# Estimate VRAM needed for a model preset (in MB).
# Pattern-matches on the preset name; the final case is a conservative
# default for any unrecognized preset. Tune these to your own models.
estimate_model_vram_mb() {
    local preset="$1"
    case "$preset" in
        *reap25b*|*REAP-25B*)           echo 16400 ;;
        *qwen3-14b*|*Qwen3-14B*)        echo 9500 ;;
        *nemotron*|*Nemotron*)          echo 8000 ;;
        *qwen14b*|*Qwen*14B*)           echo 8000 ;;
        *coder*|*OmniCoder*)            echo 6400 ;;
        *deepseek-lite*|*DeepSeek*)     echo 6400 ;;
        *qwen-7b*|*Qwen*7B*)            echo 4000 ;;
        *)                              echo 8000 ;;  # Conservative default
    esac
}

# Print VRAM summary (for debugging)
print_vram_summary() {
    local used free total
    used=$(get_vram_used_mb)
    free=$(get_vram_free_mb)
    total=$(get_vram_total_mb)

    echo "VRAM: ${used}MB used / ${total}MB total (${free}MB free)"
}

# If sourced, just load functions. If executed directly, show summary.
if [[ "${BASH_SOURCE[0]}" == "${0}" ]]; then
    print_vram_summary
fi
