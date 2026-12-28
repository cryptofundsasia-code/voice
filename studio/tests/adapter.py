"""Run from studio. Isolate the SDK boundary without downloading any weights."""
import os
import sys
import tempfile
from pathlib import Path
from types import SimpleNamespace
from unittest.mock import patch, Mock

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import turbo

engine = Mock(sample_rate=48000)
engine.list_preset_voices.return_value = [("Giọng 1", "Hải Đăng")]
factory = Mock(return_value=engine)
write = Mock()
modules = {"vieneu": SimpleNamespace(Vieneu=factory), "soundfile": SimpleNamespace(write=write)}
cwd=os.getcwd()
with tempfile.TemporaryDirectory() as tmp, patch.dict(sys.modules,modules), patch.dict(os.environ):
    try:
        os.chdir(tmp)
        sys.argv=["turbo.py","prepare"]
        turbo.main()
        assert Path("voices.json").exists()
        Path("a.txt").write_text("Chào Việt Nam",encoding="utf8")
        sys.argv=["turbo.py","speak","a.txt","a.wav","Hải Đăng"]
        turbo.main()
        assert os.environ["HF_HUB_OFFLINE"]=="1"
        assert factory.call_args.kwargs["precision"]=="fp32"
        engine.infer.assert_called_with("Chào Việt Nam",voice="Hải Đăng")
        write.assert_called_once_with("a.wav",engine.infer.return_value,48000,subtype="PCM_16")
        sys.argv[-1]="không tồn tại"
        try:
            turbo.main()
            raise AssertionError("Unknown voice accepted")
        except ValueError:
            pass
    finally:
        os.chdir(cwd)
print("Turbo adapter OK (mock)")
