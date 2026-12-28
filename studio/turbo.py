"""Adapter for the upstream SDK. Only 'prepare' may download models."""
import os
import sys
import json
from pathlib import Path

def main():
    mode, *args = sys.argv[1:]
    if mode not in ("prepare", "speak"):
        raise ValueError("prepare | speak text.txt audio.wav voice_id")
    os.environ.update(HF_HOME=str(Path(__file__).resolve().parent / "cache"),
                      HF_HUB_DISABLE_TELEMETRY="1", HF_HUB_OFFLINE="0" if mode=="prepare" else "1",
                      GRADIO_ANALYTICS_ENABLED="False", OMP_NUM_THREADS="1")
    import soundfile as sf
    from vieneu import Vieneu
    engine = Vieneu(mode="v3turbo", backend="onnx", precision="fp32",
                    threads=max(1,min(4,(os.cpu_count() or 2)//2)))
    names = [key for _,key in engine.list_preset_voices()]
    if mode == "prepare":
        if not names:
            raise RuntimeError("Không tìm thấy giọng VieNeu")
        engine.infer("Xin chào Việt Nam.",voice=names[0])
        Path("voices.json").write_text(json.dumps(names),encoding="utf8")
        return
    source, target, voice = args
    if voice not in names:
        raise ValueError("Giọng không có sẵn")
    text = Path(source).read_text(encoding="utf-8-sig").strip()
    if not 0 < len(text) <= 3000:
        raise ValueError("Cần từ 1 đến 3000 ký tự")
    sf.write(target,engine.infer(text,voice=voice),engine.sample_rate,subtype="PCM_16")

if __name__ == "__main__":
    main()
