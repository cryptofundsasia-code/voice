// MIT — Long Ngo. Run from the application directory.
#include "c-api.h"
#include <algorithm>
#include <fstream>
#include <iostream>
#include <stdexcept>
#include <string>
#include <thread>
#include <memory>
#ifdef _WIN32
#include <windows.h>
static auto library = LoadLibraryExW(L"sherpa-onnx-c-api.dll",nullptr,
    LOAD_LIBRARY_SEARCH_APPLICATION_DIR | LOAD_LIBRARY_SEARCH_SYSTEM32);
#define API(n) auto n = reinterpret_cast<decltype(&SherpaOnnx##n)>(GetProcAddress(library,"SherpaOnnx" #n)); if(!n) throw std::runtime_error(#n)
#else
#define API(n) auto n = &SherpaOnnx##n
#endif
using namespace std;
static int threads() { return int(clamp(thread::hardware_concurrency()/2,1u,4u)); }
static void check(bool ok,const char* error){if(!ok) throw runtime_error(error);}

static void transcribe(const char* input,const char* output){
    API(ReadWave); API(FreeWave);
    API(CreateOfflineRecognizer); API(DestroyOfflineRecognizer);
    API(CreateOfflineStream); API(DestroyOfflineStream);
    API(AcceptWaveformOffline); API(DecodeOfflineStream);
    API(GetOfflineStreamResult); API(DestroyOfflineRecognizerResult);
    unique_ptr<const SherpaOnnxWave,decltype(FreeWave)> w(ReadWave(input),FreeWave);
    check(w && w->num_samples>0 && w->sample_rate>0,"Can WAV PCM mono");
    SherpaOnnxOfflineRecognizerConfig cfg{};
    cfg.feat_config.sample_rate=16000;
    cfg.feat_config.feature_dim=80;
    auto &m=cfg.model_config;
    m.transducer.encoder="asr/encoder.int8.onnx";
    m.transducer.decoder="asr/decoder.onnx";
    m.transducer.joiner="asr/joiner.int8.onnx";
    m.tokens="asr/tokens.txt"; m.num_threads=threads(); m.provider="cpu";
    cfg.decoding_method="greedy_search"; cfg.max_active_paths=4;
    unique_ptr<const SherpaOnnxOfflineRecognizer,decltype(DestroyOfflineRecognizer)>
        rec(CreateOfflineRecognizer(&cfg),DestroyOfflineRecognizer);
    check(bool(rec),"Khong nap duoc Zipformer vi");
    ofstream out(output,ios::binary);
    // Limit attention memory. Seek a quiet 40 ms boundary near each cut.
    for(int pos=0;pos<w->num_samples;){
        int end=min(pos+22*w->sample_rate,w->num_samples);
        if(end<w->num_samples){
            int step=max(1,w->sample_rate/25), cut=end;
            double best=1e30;
            for(int i=end-3*w->sample_rate;i+step<=end;i+=step){
                double e=0;
                for(int j=i;j<i+step;j++) e+=w->samples[j]*w->samples[j];
                if(e<best){ best=e; cut=i+step/2; }
            }
            end=cut;
        }
        unique_ptr<const SherpaOnnxOfflineStream,decltype(DestroyOfflineStream)>
            st(CreateOfflineStream(rec.get()),DestroyOfflineStream);
        check(bool(st),"Stream");
        AcceptWaveformOffline(st.get(),w->sample_rate,w->samples+pos,end-pos);
        DecodeOfflineStream(rec.get(),st.get());
        unique_ptr<const SherpaOnnxOfflineRecognizerResult,decltype(DestroyOfflineRecognizerResult)>
            r(GetOfflineStreamResult(st.get()),DestroyOfflineRecognizerResult);
        check(r && r->text,"STT");
        if(*r->text) out<<r->text<<"\n";
        pos=end;
    }
    check(bool(out.flush()),"Ghi van ban");
}
static void speak(const char* input,const char* output){
    API(CreateOfflineTts); API(DestroyOfflineTts);
    API(OfflineTtsGenerateWithConfig); API(DestroyOfflineTtsGeneratedAudio); API(WriteWave);
    ifstream file(input,ios::binary);
    string text((istreambuf_iterator<char>(file)),{});
    check(!text.empty() && text.size()<=12000,"Van ban rong hoac qua dai");
    SherpaOnnxOfflineTtsConfig c{};
    auto &v=c.model.vits;
    v.model="piper/vi_VN-vais1000-medium.onnx";
    v.tokens="piper/tokens.txt"; v.lexicon="lexicon-vi.txt";
    v.noise_scale=.667f; v.noise_scale_w=.8f; v.length_scale=1;
    c.rule_fsts="vietnamese-tn/vietnamese_tn.fst";
    c.model.provider="cpu"; c.model.num_threads=threads();
    c.max_num_sentences=1; c.silence_scale=1;
    unique_ptr<const SherpaOnnxOfflineTts,decltype(DestroyOfflineTts)>
        t(CreateOfflineTts(&c),DestroyOfflineTts);
    check(bool(t),"Khong nap duoc VAIS");
    SherpaOnnxGenerationConfig gen{}; gen.speed=1; gen.silence_scale=1;
    unique_ptr<const SherpaOnnxGeneratedAudio,decltype(DestroyOfflineTtsGeneratedAudio)>
        a(OfflineTtsGenerateWithConfig(t.get(),text.c_str(),&gen,nullptr,nullptr),DestroyOfflineTtsGeneratedAudio);
    check(a && a->n>0 && WriteWave(a->samples,a->n,a->sample_rate,output),"TTS WAV");
}
int main(int argc,char** argv) try{
#ifdef _WIN32
    check(library!=nullptr,"Thieu sherpa-onnx-c-api.dll hoac onnxruntime.dll");
#endif
    check(argc==4,"voice-core stt in.wav out.txt | tts in.txt out.wav");
    string mode=argv[1];
    if(mode=="stt") transcribe(argv[2],argv[3]);
    else if(mode=="tts") speak(argv[2],argv[3]);
    else throw runtime_error("stt | tts");
    return 0;
}catch(const exception& e){cerr<<e.what();return 1;}
