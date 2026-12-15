import argparse
import asyncio
import json
from pathlib import Path

OUT = Path(__file__).parent / "out"


def stamp(seconds):
    ms = int(seconds * 1000)
    return f"{ms // 3600000:02}:{ms // 60000 % 60:02}:{ms // 1000 % 60:02},{ms % 1000:03}"


async def main():
    p = argparse.ArgumentParser()
    p.add_argument("--silent", action="store_true", help="Create subtitles without network or speech")
    args = p.parse_args()
    entries = json.loads((OUT / "manifest.json").read_text(encoding="utf-8"))
    if not args.silent:
        import edge_tts
    for entry in entries:
        audio = OUT / (entry["key"] + ".mp3")
        if args.silent:
            audio.unlink(missing_ok=True)
        else:
            await edge_tts.Communicate(entry["narration"], "vi-VN-NamMinhNeural").save(str(audio))
        (OUT / (entry["key"] + ".srt")).write_text(f"1\n{stamp(0)} --> {stamp(5)}\n{entry['narration']}\n", encoding="utf-8")


if __name__ == "__main__":
    asyncio.run(main())
