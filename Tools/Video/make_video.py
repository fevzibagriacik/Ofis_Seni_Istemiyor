"""Builds the raw gameplay video from a DemoVideo recording.

Usage: py -3 make_video.py <recording folder> <Assets folder> <output folder>

The recording folder holds frames/f_00000.jpg ... (30 fps) and events.tsv written by
Assets/Tests/PlayMode/DemoRecorder.cs:
  G  frame  name  description          segment start
  S  frame  clip  volume               a sound effect started (SfxPlayer)
  M  frame  player-id  calm  tense  calm-weight  music-volume  scene   (every frame)
The sound track is rebuilt from the game's own WAV files (Assets/Audio), so it matches what the
game would play. Output: ham.mp4 (everything), segments/NN_name.mp4, segments.json.
"""
import glob
import json
import os
import subprocess
import sys
import wave

import numpy as np

FPS = 30
SR = 44100


def num(text):
    return float(text.replace(",", "."))  # older logs used the system's decimal comma


def read_wav(path):
    with wave.open(path, "rb") as w:
        rate, channels, width = w.getframerate(), w.getnchannels(), w.getsampwidth()
        data = np.frombuffer(w.readframes(w.getnframes()), dtype={1: np.uint8, 2: np.int16}[width])
    data = data.astype(np.float32)
    data = (data - 128) / 128 if width == 1 else data / 32768
    if channels > 1:
        data = data.reshape(-1, channels).mean(axis=1)
    if rate != SR:  # linear resample
        x = np.linspace(0, len(data) - 1, int(len(data) * SR / rate))
        data = np.interp(x, np.arange(len(data)), data).astype(np.float32)
    return data


def main(rec, assets, out):
    clips = {os.path.splitext(os.path.basename(p))[0]: read_wav(p)
             for p in glob.glob(os.path.join(assets, "Audio", "**", "*.wav"), recursive=True)}
    frames = sorted(glob.glob(os.path.join(rec, "frames", "f_*.jpg")))
    total = len(frames)
    spf = SR // FPS  # samples per frame
    track = np.zeros(total * spf + SR * 4, dtype=np.float32)

    segments, music_start = [], {}
    for line in open(os.path.join(rec, "events.tsv"), encoding="utf-8"):
        part = line.rstrip("\n").split("\t")
        kind, frame = part[0], int(part[1])
        if kind == "G":
            segments.append({"name": part[2], "description": part[3], "start_frame": frame})
        elif kind == "S" and part[2] in clips:
            clip = clips[part[2]] * num(part[3])
            start = frame * spf
            track[start:start + len(clip)] += clip
        elif kind == "M":
            player, calm, tense, weight, volume = part[2], part[3], part[4], num(part[5]), num(part[6])
            music_start.setdefault(player, frame)
            pos = (frame - music_start[player]) * spf  # each music player loops from its own start
            for name, gain in ((calm, weight * volume), (tense, (1 - weight) * volume)):
                if gain <= 0.001 or name not in clips:
                    continue
                loop = clips[name]
                idx = (np.arange(pos, pos + spf)) % len(loop)
                track[frame * spf:(frame + 1) * spf] += loop[idx] * gain

    track = track[:total * spf]
    peak = np.abs(track).max() if len(track) else 1
    if peak > 0.95:
        track *= 0.95 / peak
    os.makedirs(os.path.join(out, "segments"), exist_ok=True)
    audio_path = os.path.join(rec, "audio.wav")
    with wave.open(audio_path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes((track * 32767).astype(np.int16).tobytes())

    ham = os.path.join(out, "ham.mp4")
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-framerate", str(FPS),
                    "-i", os.path.join(rec, "frames", "f_%05d.jpg"), "-i", audio_path,
                    "-c:v", "libx264", "-preset", "medium", "-crf", "18", "-pix_fmt", "yuv420p",
                    "-c:a", "aac", "-b:a", "192k", "-ar", "48000", "-shortest", ham], check=True)

    for n, seg in enumerate(segments):
        end = segments[n + 1]["start_frame"] if n + 1 < len(segments) else total
        seg["end_frame"] = end
        seg["start_s"] = round(seg["start_frame"] / FPS, 2)
        seg["end_s"] = round(end / FPS, 2)
        seg["file"] = f"segments/{seg['name']}.mp4"
        subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", ham, "-ss", str(seg["start_s"]),
                        "-to", str(seg["end_s"]), "-c:v", "libx264", "-crf", "18", "-pix_fmt", "yuv420p",
                        "-c:a", "aac", "-b:a", "192k", os.path.join(out, seg["file"])], check=True)
    json.dump({"fps": FPS, "total_s": round(total / FPS, 2), "segments": segments},
              open(os.path.join(out, "segments.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=2)
    print(f"{total} frames, {total / FPS:.1f} s, {len(segments)} segments -> {out}")


if __name__ == "__main__":
    main(*sys.argv[1:4])
