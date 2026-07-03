#!/bin/bash
# start-router.sh - llama.cpp router-mode server lifecycle management
# Uses --models-preset for multi-model configuration.
#
# router-control.sh auto-starts the router via this script, and the WigiDash
# "Router ON" button calls `start-router.sh start`.
#
# Point it at your own llama.cpp build and preset config with env vars:
#   LLAMA_SERVER_BIN  path to the llama-server binary  (default: ./build/bin/llama-server)
#   ROUTER_CONFIG     path to the models preset .ini    (default: ./router-config.ini)

set -e

# Configuration
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
SERVER_BIN="${LLAMA_SERVER_BIN:-${SCRIPT_DIR}/build/bin/llama-server}"
CONFIG_FILE="${ROUTER_CONFIG:-${SCRIPT_DIR}/router-config.ini}"
PID_FILE="/tmp/llama-router.pid"
LOG_FILE="/tmp/llama-router.log"
PORT="${ROUTER_PORT:-8081}"
# Loopback by default: the WigiDash panel reaches the router via WSL exec, not
# the network, and the router API (model load/unload + inference) has no auth.
# Set ROUTER_HOST=0.0.0.0 explicitly to expose it to the LAN.
HOST="${ROUTER_HOST:-127.0.0.1}"
MODELS_MAX="${ROUTER_MODELS_MAX:-3}"  # Max models resident simultaneously

# Colors
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
NC='\033[0m' # No Color

# Functions
log_info() { echo -e "${GREEN}[ROUTER]${NC} $1"; }
log_warn() { echo -e "${YELLOW}[ROUTER]${NC} $1"; }
log_error() { echo -e "${RED}[ROUTER]${NC} $1"; }

check_running() {
    if [ -f "$PID_FILE" ]; then
        pid=$(cat "$PID_FILE")
        if kill -0 "$pid" 2>/dev/null; then
            return 0  # Running
        fi
        rm -f "$PID_FILE"
    fi
    return 1  # Not running
}

get_status() {
    if check_running; then
        pid=$(cat "$PID_FILE")
        log_info "Router running (PID: $pid, Port: $PORT)"

        # Check health endpoint
        if curl -s "http://localhost:$PORT/health" >/dev/null 2>&1; then
            log_info "Health: OK"

            # Get loaded models
            models=$(curl -s "http://localhost:$PORT/models" 2>/dev/null | jq -r '.data[].id' 2>/dev/null || echo "Unable to query models")
            log_info "Loaded models: $models"
        else
            log_warn "Health endpoint not responding"
        fi
    else
        log_warn "Router not running"
    fi
}

start_server() {
    if check_running; then
        log_warn "Router already running (PID: $(cat $PID_FILE))"
        return 1
    fi

    # Verify prerequisites
    if [ ! -f "$SERVER_BIN" ]; then
        log_error "Server binary not found: $SERVER_BIN"
        log_error "Set LLAMA_SERVER_BIN to your llama-server path, or build llama.cpp."
        exit 1
    fi

    if [ ! -f "$CONFIG_FILE" ]; then
        log_error "Config file not found: $CONFIG_FILE"
        log_error "Set ROUTER_CONFIG to your models-preset .ini path."
        exit 1
    fi

    log_info "Starting llama.cpp router server..."
    log_info "Port: $PORT | Models Max: $MODELS_MAX"
    log_info "Config: $CONFIG_FILE"

    # Drop page cache to free stale cached pages before model loading.
    # Reduces RAM pressure during model load (helpful on memory-constrained WSL2).
    log_info "Dropping page cache..."
    sync && sudo sh -c 'echo 3 > /proc/sys/vm/drop_caches' 2>/dev/null || log_warn "Could not drop page cache (needs sudo)"

    # Start server in background
    # --fit on: auto-optimize GPU layers, tensor split, context size
    # --fit-target 512: leave 512 MiB VRAM margin for safety
    # GGML_CUDA_GRAPH_OPT=1: enables CUDA graph optimization for MoE models (~8% speed boost)
    export GGML_CUDA_GRAPH_OPT=1
    nohup "$SERVER_BIN" \
        --host "$HOST" \
        --port "$PORT" \
        --models-preset "$CONFIG_FILE" \
        --models-max "$MODELS_MAX" \
        --no-models-autoload \
        --fit on \
        --fit-target 512 \
        --flash-attn on \
        --metrics \
        > "$LOG_FILE" 2>&1 &

    echo $! > "$PID_FILE"
    log_info "Started with PID: $(cat $PID_FILE)"
    log_info "Log: $LOG_FILE"

    # Wait for server to be ready
    log_info "Waiting for server to be ready..."
    for i in {1..30}; do
        if curl -s "http://localhost:$PORT/health" >/dev/null 2>&1; then
            log_info "Server ready! (took ${i}s)"
            return 0
        fi
        sleep 1
    done

    log_warn "Server started but health check timed out (30s)"
    log_warn "Check logs: tail -f $LOG_FILE"
}

stop_server() {
    if ! check_running; then
        log_warn "Router not running"
        return 0
    fi

    pid=$(cat "$PID_FILE")
    log_info "Stopping router (PID: $pid)..."

    # Graceful shutdown
    kill "$pid" 2>/dev/null || true

    # Wait for process to exit
    for i in {1..10}; do
        if ! kill -0 "$pid" 2>/dev/null; then
            rm -f "$PID_FILE"
            log_info "Router stopped"
            return 0
        fi
        sleep 1
    done

    # Force kill if still running
    log_warn "Force killing..."
    kill -9 "$pid" 2>/dev/null || true
    rm -f "$PID_FILE"
    log_info "Router force stopped"
}

restart_server() {
    stop_server
    sleep 2
    start_server
}

show_logs() {
    if [ -f "$LOG_FILE" ]; then
        tail -f "$LOG_FILE"
    else
        log_error "Log file not found: $LOG_FILE"
    fi
}

show_help() {
    echo "llama.cpp Router Server Management"
    echo ""
    echo "Usage: $0 {start|stop|restart|status|logs|help}"
    echo ""
    echo "Commands:"
    echo "  start   - Start the router server"
    echo "  stop    - Stop the router server"
    echo "  restart - Restart the router server"
    echo "  status  - Show server status and loaded models"
    echo "  logs    - Follow server logs (tail -f)"
    echo "  help    - Show this help message"
    echo ""
    echo "Configuration:"
    echo "  Port:        $PORT"
    echo "  Models Max:  $MODELS_MAX"
    echo "  Binary:      $SERVER_BIN  (override: LLAMA_SERVER_BIN)"
    echo "  Config:      $CONFIG_FILE  (override: ROUTER_CONFIG)"
    echo "  PID File:    $PID_FILE"
    echo "  Log File:    $LOG_FILE"
    echo ""
    echo "Model Management (use router-control.sh):"
    echo "  ./router-control.sh list"
    echo "  ./router-control.sh load <preset>"
    echo "  ./router-control.sh unload <preset>"
    echo "  ./router-control.sh switch <preset>"
}

# Main
case "${1:-help}" in
    start)
        start_server
        ;;
    stop)
        stop_server
        ;;
    restart)
        restart_server
        ;;
    status)
        get_status
        ;;
    logs)
        show_logs
        ;;
    help|--help|-h)
        show_help
        ;;
    *)
        log_error "Unknown command: $1"
        show_help
        exit 1
        ;;
esac
