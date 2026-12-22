using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using MiliDesk.Windows;
using MiliDesk.Core;
namespace MiliDesk.App;

public sealed partial class Pet
{
    readonly VoiceGate consent = new();
    readonly LocalSpeech speech = new();
    double microphoneUntil;
    void StopVoice()
    {
        consent.Cancel(); speech.Stop(false); if (Mouse.Captured is Button button && button.Tag as string == "MiliMic") button.ReleaseMouseCapture();
        try { speech.Silence(); } catch { }
    }
    void ReadAloud(string text)
    {
        if (Silent || prefs.Mute || consent.Holding) return;
        try { speech.Speak(text); } catch { note.Text = english ? "No local voice available" : "无法朗读，请检查 Windows 本地语音包。"; }
    }
    void VoiceControls()
    {
        var row = Row(chat);
        Btn(row, english ? "Read last reply" : "朗读上一条回复", () => ReadAloud(recent.LastOrDefault()?.Reply ?? greeting));
        Btn(row, english ? "Stop" : "停止语音", StopVoice);
        Btn(row, english ? "Letter & album" : "来信和记忆相册", Letter, true);
        Label(chat, english ? "Local dictation · up to 20 s. Release to review, then press Send yourself." : "本地听写 · 最长 20 秒。松开后仅填写输入框，核对后手动发送。缺少系统语言包时可打字。");
        var mic = Btn(chat, english ? "Hold to talk" : "按住说话", () => { }); mic.Tag = "MiliMic"; mic.IsEnabled = false;
        Check(chat, english ? "Allow microphone for this panel session" : "本次打开面板期间允许按住说话使用麦克风", false, v => { StopVoice(); consent.Allow(v); mic.IsEnabled = v; });
        mic.PreviewMouseLeftButtonDown += (_, e) =>
        {
            e.Handled = true;
            if (!consent.Press(panel?.IsActive == true && !hidden && !desktop.Locked && !desktop.Full)) return;
            try
            {
                if (!mic.CaptureMouse()) throw new InvalidOperationException();
                speech.Start(); microphoneUntil = clock.Seconds + 20;
                note.Text = english ? "Recording locally…" : "正在本地听写…";
            }
            catch { StopVoice(); mic.ReleaseMouseCapture(); note.Text = english ? "Microphone unavailable. Type instead." : "麦克风不可用，可继续打字。"; }
        };
        mic.PreviewMouseLeftButtonUp += async (_, e) =>
        {
            e.Handled = true;
            int token = consent.Release();
            var bytes = speech.Stop(token >= 0);
            mic.ReleaseMouseCapture();
            if (token < 0) return;
            bool language = english;
            note.Text = english ? "Transcribing…" : "正在识别…";
            try
            {
                var text = await Task.Run(() => LocalSpeech.Recognize(bytes, language));
                if (!consent.Accept(token) || panel?.IsActive != true) return;
                if (!string.IsNullOrWhiteSpace(text)) message.AppendText(text);
                note.Text = string.IsNullOrWhiteSpace(text) ? (english ? "No speech recognized" : "没有识别到内容") : (english ? "Review before sending" : "请核对文字，再点击发送");
            }
            catch { if (consent.Accept(token)) note.Text = english ? "Local dictation unavailable" : "本地识别不可用，可继续打字。"; }
        };
        mic.LostMouseCapture += (_, _) => { if (consent.Holding) StopVoice(); };
        panel!.Deactivated += (_, _) => StopVoice();
        tabs.SelectionChanged += (_, e) => { if (e.Source == tabs && tabs.SelectedIndex != 4) StopVoice(); };
    }
}
