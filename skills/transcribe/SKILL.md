---
name: transcribe
description: Transcribe a voice note or audio file (ogg, opus, m4a, mp3, wav, …) to text locally with faster-whisper, and act on what it says. Use when the user gives an audio file path, says "transcribe", or sends a voice message as a prompt.
---

# transcribe

`transcribe FILE` prints the transcript to stdout and copies it to the clipboard. It decodes any
format GStreamer reads (no WAV step), detects the language, and uses the GPU when CUDA works,
else the CPU.

## Use

```bash
transcribe ~/Downloads/note.ogg 2>/dev/null
```

- When the user gives an audio file as their prompt, transcribe it and treat the transcript as
  their message: answer or act on it. Show the transcript first only if asked.
- Never pipe it into a command that waits for EOF with the clipboard tool running unless
  stdout is redirected; the script already detaches the clipboard tool's stdout.
- Options: `--model small|medium|large-v3-turbo` (default `small`, or `$TRANSCRIBE_MODEL`),
  `--lang pt` to skip detection, `--hint "terms, names"` to bias spelling.
  `TRANSCRIBE_DEVICE=cpu|cuda` forces the device.
- Vocabulary: `~/.config/transcribe/vocab.txt` is the default hint (names, jargon). Add terms
  Whisper misspells there instead of fixing them by hand each time.

## Setup (once per machine)

If `transcribe` is not on PATH, run `scripts/setup.sh` from this skill. It needs `uv` and
`gst-launch-1.0`; it creates `~/.local/share/transcribe`, installs faster-whisper (plus CUDA
libraries when `nvidia-smi` works) and links `~/.local/bin/transcribe` to `scripts/transcribe`.
The first run downloads the model from Hugging Face (a 429 there is rate limiting: retry later).

## Known traps

- PyAV ≥ 15 breaks faster-whisper's own decoder (`metadata_errors`), which is why the script
  decodes with GStreamer.
- NVIDIA under Secure Boot: if `nvidia-smi` cannot reach the driver while the DKMS module is
  built, the MOK key is not enrolled: `sudo mokutil --import /var/lib/shim-signed/mok/MOK.der`,
  reboot, Enroll MOK in the blue screen.
