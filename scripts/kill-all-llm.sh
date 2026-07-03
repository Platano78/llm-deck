#!/bin/bash
# kill-all-llm.sh - Stop the llama.cpp router and free its VRAM.
#
# This is what the WigiDash "KILL" button runs. It stops the router gracefully
# via start-router.sh, force-kills any stragglers, and verifies the port is free.

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ROUTER_PORT="${ROUTER_PORT:-8081}"

echo "Stopping all LLM services..."

# Stop router using its proper stop function
if [[ -x "$SCRIPT_DIR/start-router.sh" ]]; then
    echo "  Stopping router..."
    "$SCRIPT_DIR/start-router.sh" stop 2>/dev/null || true
fi

# Fallback: force-kill any remaining llama-server processes.
# NOTE: pkill -f substring-matches the FULL command line of every process, so
# anything with "llama-server" in its args (e.g. an editor open on a file by
# that name) gets killed too. Acceptable for a dedicated kill switch; rename
# here if your environment has lookalike processes.
sleep 0.5
if pgrep -f "llama-server" > /dev/null 2>&1; then
    echo "  Force killing remaining llama-server processes..."
    pkill -9 -f "llama-server" 2>/dev/null || true
fi

# Clean up PID file
rm -f /tmp/llama-router.pid 2>/dev/null

# Verify the router port is released
sleep 0.3
if ss -tln 2>/dev/null | grep -q ":$ROUTER_PORT "; then
    echo "  Warning: Port $ROUTER_PORT still in use, forcing release..."
    fuser -k "$ROUTER_PORT"/tcp 2>/dev/null || true
fi

echo "All LLM services stopped."
