using System.Speech.Recognition;

namespace SpeechApp;

public sealed record RecognizerOption(string Id, string Name, string Language)
{
    public override string ToString() => $"{Language} — {Name}";
}
public sealed record RecognitionEntry(DateTime Time, string Text, float Confidence)
{
    public override string ToString() => $"[{Time:HH:mm:ss}] {Text} (güven: {Confidence:P0})";
}

public sealed class SpeechInput : IDisposable
{
    private SpeechRecognitionEngine? engine;
    public bool IsListening { get; private set; }
    public bool IsStopping { get; private set; }
    public event Action<RecognitionEntry>? Recognized;
    public event Action<string>? Changed;
    public event Action<int>? LevelChanged;
    public static IReadOnlyList<RecognizerOption> Installed() => SpeechRecognitionEngine.InstalledRecognizers()
        .Select(r => new RecognizerOption(r.Id, r.Name, r.Culture.Name)).ToArray();

    public void Start(string recognizerId, string? wavePath = null)
    {
        if (IsListening) throw new InvalidOperationException("Dinleme zaten açık.");
        engine?.Dispose();
        engine = null;
        var candidate = new SpeechRecognitionEngine(recognizerId);
        try
        {
            candidate.LoadGrammar(new DictationGrammar());
            if (wavePath == null) candidate.SetInputToDefaultAudioDevice();
            else candidate.SetInputToWaveFile(wavePath);
            candidate.SpeechRecognized += (_, e) =>
            {
                if (ReferenceEquals(engine, candidate) && IsListening && !IsStopping)
                    Recognized?.Invoke(new RecognitionEntry(DateTime.Now, e.Result.Text, e.Result.Confidence));
            };
            candidate.SpeechRecognitionRejected += (_, _) =>
            {
                if (ReferenceEquals(engine, candidate) && IsListening && !IsStopping)
                    Changed?.Invoke("Konuşma anlaşılamadı. Seçili dilde yeniden deneyin.");
            };
            candidate.AudioLevelUpdated += (_, e) =>
            {
                if (ReferenceEquals(engine, candidate) && IsListening) LevelChanged?.Invoke(e.AudioLevel);
            };
            candidate.RecognizeCompleted += (_, e) =>
            {
                if (!ReferenceEquals(engine, candidate)) return;
                string? error = e.Error?.Message;
                try { candidate.SetInputToNull(); }
                catch (Exception ex) when (ex is InvalidOperationException or System.Runtime.InteropServices.COMException)
                { error ??= ex.Message; }
                IsListening = IsStopping = false;
                LevelChanged?.Invoke(0);
                Changed?.Invoke(error != null ? "Tanıma hatası: " + error : wavePath == null ? "Dinleme tamamlandı. Mikrofon kapalı." : "WAV çözümleme tamamlandı. Mikrofon kapalı.");
            };
            engine = candidate;
            IsListening = true;
            IsStopping = false;
            candidate.RecognizeAsync(RecognizeMode.Multiple);
            Changed?.Invoke(wavePath == null ? "Mikrofon açık — konuşabilirsiniz." : "WAV dosyası çözümleniyor; mikrofon kapalı.");
        }
        catch
        {
            engine = null;
            candidate.Dispose();
            IsListening = IsStopping = false;
            throw;
        }
    }

    public void Stop()
    {
        if (!IsListening || IsStopping || engine == null) return;
        IsStopping = true;
        engine.RecognizeAsyncCancel();
        Changed?.Invoke("Dinleme durduruluyor…");
    }

    public void Dispose()
    {
        var current = engine;
        engine = null;
        IsListening = IsStopping = false;
        current?.Dispose();
    }
}
