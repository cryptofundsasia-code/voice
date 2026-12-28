# Giọng Việt · Long Ngo

Ứng dụng Windows độc lập trong thư mục studio. Nhập tiếng Việt hoặc thu âm, chép lời, chọn giọng đọc lại, nghe và xuất WAV. Giao diện WinForms dùng WebView2 hiển thị HTML và TypeScript đã biên dịch trong ứng dụng. Không cần mở trình duyệt hay chạy máy chủ khi dùng cấu hình mặc định.

## Bản Windows biên dịch sẵn cho CMD

Trong [GitHub Actions](https://github.com/cryptofundsasia-code/voice/actions/workflows/giong-viet.yml), chọn lần chạy có bước Upload artifact thành công. Đăng nhập GitHub để tải GiongViet-win-x64.zip ở mục Artifacts. Gói được tạo sau bước biên dịch, trước kiểm thử mô hình. Giải nén toàn bộ vào thư mục mới có quyền ghi, ví dụ C:\Users\Admin\GiongViet. Không di chuyển sau khi cài. Cần Internet cho lần đầu, Python 3.11 x64 kèm launcher để chạy Turbo, WebView2 và VC++ Redistributable. Không cần Visual Studio, Node hay .NET SDK. Nếu thiếu Python, dùng `winget install -e --id Python.Python.3.11` rồi mở lại CMD.

```cmd
cd /d "%USERPROFILE%\GiongViet"
CaiDat.cmd
```

CaiDat.cmd nằm trong gói đã giải nén và chỉ dùng với các tệp đã biên dịch. Khi cài xong, chạy lại tệp này để mở ứng dụng. Bản x86 dùng Piper. Bản ZIP chưa chứa các mô hình.

## Tự biên dịch từ Terminal

Trên máy dựng Windows x64, cài Git, .NET SDK 8, Node.js 22 kèm npm, Visual Studio 2022 Build Tools với Desktop development with C++ và Windows SDK. Cần Python 3.11 x64 kèm Python Launcher cho Turbo. Máy chạy cần Microsoft Edge WebView2 Runtime và Visual C++ Redistributable 2015–2022 đúng kiến trúc. Dùng PowerShell từ một đường dẫn ngắn. Lần dựng cần Internet.

```powershell
git clone --depth 1 --filter=blob:none --sparse https://github.com/cryptofundsasia-code/voice.git
cd voice
git sparse-checkout set studio
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\studio\install.ps1 -Arch x64
& "$env:LOCALAPPDATA\LongNgo\GiongViet-x64\Voice.exe"
```

Dựng bản x86 trên máy x64 rồi chép nguyên thư mục GiongViet-x86 vào thư mục có quyền ghi của người dùng Windows 10 32-bit. Windows 11 dùng x64 hoặc chạy ứng dụng x86 qua WOW64. Bản Turbo cần giữ nguyên đường dẫn, Python nền và môi trường ảo. Bản gọn không dùng Python.

```powershell
.\studio\install.ps1 -Arch x86
.\studio\install.ps1 -Arch x64 -Lite -Destination C:\GiongVietLite
```

Trình cài chạy kiểm tra trước khi tạo lối tắt. Nếu dựng lỗi, chọn -Destination mới khi thử lại. Không ghi đè bản đã cài. Có thể gỡ bằng cách xóa thư mục cài riêng và lối tắt sau khi chuyển các phiên đã lưu ra ngoài.

## Dùng khi ngắt mạng

1. Chọn Ghi âm rồi Dừng và chép lời, hoặc mở WAV PCM 16 bit mono 8–48 kHz tối đa 10 phút và 64 MiB. Kiểm tra văn bản trước khi sử dụng.
2. Chọn giọng đọc lại. Lưu phiên trước khi tạo bản khác nếu cần giữ âm thanh gốc. Tạo giọng xử lý tối đa 3.000 ký tự. Chọn Nghe WAV hoặc Xuất WAV.
3. Lưu phiên tạo tệp .giong gồm goc.wav, phien.json và phien.sha256. Mở phiên khôi phục đúng byte WAV, nội dung, mã giọng và ID gốc. Giọng thiếu trên máy mới vẫn nghe được qua WAV. Muốn tạo lại cần cài đúng giọng. WAV xuất rời không chứa văn bản.
4. Tệp phiên không mã hóa. SHA-256 phát hiện hỏng dữ liệu, không xác thực tác giả. Thư mục job tạm được dọn khi thoát bình thường. Sau sự cố hãy kiểm tra job-* trước khi chia sẻ máy.

ID gắn một lần xử lý với một bản ghi. Nhiều bản ghi có thể cùng văn bản. STT không xác định danh tính, không nhân bản giọng và không dùng embedding giọng TTS. Giọng đặt trước trong phiên STT chỉ quyết định giọng phát lại. Phép nhận dạng và tổng hợp không nghịch đảo toán học. Không thể phục hồi chính xác bản thu nếu chỉ giữ chữ.

## Dòng lệnh trong thư mục cài

Dùng tên tệp ASCII cho lõi C++, nội dung UTF-8. Lệnh tts của voice-core dùng bản gọn.

```powershell
.\voice-core.exe stt input.wav text.txt
.\voice-core.exe tts text.txt lite.wav
.\py\Scripts\python.exe -X utf8 turbo.py speak text.txt turbo.wav "Hải Đăng"
```

## Kiến trúc và giới hạn

- native/voice.cpp dùng C API của Sherpa-ONNX 1.13.5. Zipformer vi 30M dùng encoder và joiner INT8, decoder gốc. Cắt gần điểm yên tĩnh khoảng 19–22 giây để hạn chế bộ nhớ attention. Tệp WAV vẫn nạp vào RAM. Giới hạn 1–4 luồng. Tiến trình thoát sau mỗi tác vụ để giải phóng RAM, có chi phí nạp lại. Không cam kết INT8 không suy giảm.
- x64 dùng VieNeu-TTS v3 Turbo qua SDK Python ONNX CPU FP32, WAV PCM16 48 kHz. Không có tùy chọn ngôn ngữ khác. Mô hình gốc song ngữ vẫn có thể phát âm từ ngoại ngữ. Không huấn luyện lại trọng số. Danh sách giọng lấy từ SDK. Khi chạy đặt HF_HUB_OFFLINE=1. Sau cài hãy thử lại khi ngắt mạng.
- x86 và -Lite dùng C++ Piper VAIS 22,05 kHz một giọng, từ điển và FST tiếng Việt. Không có giọng Turbo trên hệ điều hành 32-bit. Hai bản cùng định dạng phiên và giao diện.
- Tham khảo quy trình của [CIT Voice Studio](https://github.com/Cuongyd196/cit-voice-studio). Tùy chọn tích hợp cho bản Turbo khi đã mở CIT cùng máy, chọn đúng VieNeu v3 Turbo CPU và cùng bộ giọng. Tạo tệp rỗng cit-local.flag cạnh Voice.exe để gọi POST /api/tts/generate trên 127.0.0.1:8001, không dùng proxy hay chuyển hướng. Xóa cờ để về SDK. Chỉ bật khi tin cậy dịch vụ cục bộ. CIT quản lý lịch sử riêng.
- Kiểm tra Windows bằng tests/smoke.ps1 trên thư mục cài mới. Thử STT, lưu và mở chính xác phiên, phát hiện WAV bị sửa, TTS rồi STT lại. Không dùng kết quả này để suy ra độ chính xác hay độ trễ. Cần kiểm tra micro và giọng vùng miền trên máy đích.

## Phạm vi giấy phép

MIT © 2026 Long Ngo áp dụng cho mã mới trong studio. Phần TinyASR GPL ở thư mục gốc không được liên kết hay đóng gói. Bộ cài tải riêng các thành phần bên ngoài. Giữ giấy phép, ghi công và kiểm tra điều khoản mô hình trước khi phân phối lại.

- [VieNeu-TTS](https://github.com/pnnbao97/VieNeu-TTS) và [trọng số Turbo](https://huggingface.co/pnnbao-ump/VieNeu-TTS-v3-Turbo) của Phạm Nguyễn Ngọc Bảo, Apache-2.0. CIT Voice Studio của Cuongyd196, Apache-2.0.
- [Sherpa-ONNX](https://github.com/k2-fsa/sherpa-onnx) Apache-2.0, [Zipformer vi](https://huggingface.co/hynt/Zipformer-30M-RNNT-6000h), [Piper VAIS](https://k2-fsa.github.io/sherpa/onnx/tts/pretrained_models/vits.html), ONNX Runtime, NAudio, WebView2 và các phụ thuộc giữ điều khoản riêng.

### Tiếp tục khi mạng gián đoạn

Nếu đã biên dịch xong và dừng ở bước tải mô hình, chạy lại với cùng kiến trúc, đường dẫn cài và lựa chọn Lite. Ví dụ cho bản x64 mặc định

```powershell
.\studio\install.ps1 -Arch x64 -Stage Resume
```

Mỗi gói giải nén thành công có dấu .ready. Tùy chọn Resume bỏ qua bước biên dịch, kiểm tra lại STT/TTS sau khi tải và tạo lối tắt. Kiểm thử độc lập giao diện và hợp đồng SDK trong thư mục studio bằng Node 22.13+ và Python 3.11 với `node tests/ui.mjs` và `python -B tests/adapter.py`. Hai kiểm thử này dùng đối tượng giả lập.
