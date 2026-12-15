#!/usr/bin/env bash
# Install the transcribe venv and put the command on PATH. Idempotent.
set -euo pipefail
here=$(cd "$(dirname "$0")" && pwd)
venv=~/.local/share/transcribe
command -v uv >/dev/null || { echo "uv not found: install it first (https://docs.astral.sh/uv/)" >&2; exit 1; }
command -v gst-launch-1.0 >/dev/null || { echo "gst-launch-1.0 not found (gstreamer1.0-tools)" >&2; exit 1; }
[ -x $venv/bin/python ] || uv venv -q $venv
pkgs=(faster-whisper)
command -v nvidia-smi >/dev/null && nvidia-smi >/dev/null 2>&1 && pkgs+=(nvidia-cublas-cu12 'nvidia-cudnn-cu12==9.*')
VIRTUAL_ENV=$venv uv pip install -q "${pkgs[@]}"
mkdir -p ~/.local/bin ~/.config/transcribe
ln -sf "$here/transcribe" ~/.local/bin/transcribe
[ -f ~/.config/transcribe/vocab.txt ] || echo "Gateway, scheduler, endpoint." > ~/.config/transcribe/vocab.txt
echo "ok: $(command -v transcribe)"
