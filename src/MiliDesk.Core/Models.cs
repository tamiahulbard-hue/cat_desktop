using System.Text.RegularExpressions;
namespace MiliDesk.Core;

public partial class Preferences
{
    public bool English { get; set; }
    public string Provider { get; set; } = "OpenAI";
    public string Endpoint { get; set; } = "";
    public decimal InputRate { get; set; }
    public decimal OutputRate { get; set; }
    public string Character { get; set; } = "软萌";
}
public static class Models
{
    public static readonly Dictionary<string, string> Personas = new()
    {
        ["软萌"] = "温柔爱撒娇",
        ["傲娇"] = "嘴硬心软，礼貌俏皮",
        ["高冷"] = "简洁安静，偶尔关心",
        ["活泼"] = "好奇活泼，喜欢探索",
        ["治愈"] = "耐心倾听，温和陪伴",
        ["学习搭子"] = "把学习任务拆成具体小步骤"
    };
    public static readonly Dictionary<string, string> Routes = new()
    {
        ["OpenAI"] = "https://api.openai.com/v1/responses",
        ["DeepSeek"] = "https://api.deepseek.com/chat/completions",
        ["通义千问"] = "https://dashscope.aliyuncs.com/compatible-mode/v1/chat/completions",
        ["智谱"] = "https://open.bigmodel.cn/api/paas/v4/chat/completions",
        ["Ollama"] = "http://127.0.0.1:11434/api/chat",
        ["兼容接口"] = ""
    };
    public static string? Route(string provider, string custom)
    {
        if (!Routes.TryGetValue(provider, out var path)) return null;
        if (provider != "兼容接口") return path;
        if (!Uri.TryCreate(custom, UriKind.Absolute, out var uri) || uri.Scheme != "https" || uri.UserInfo != "" || uri.Query != "" || uri.Fragment != "" || uri.IsLoopback || !uri.AbsolutePath.EndsWith("/chat/completions", StringComparison.Ordinal)) return null;
        return uri.AbsoluteUri;
    }
    public static Answer Parse(string text)
    {
        var m = Regex.Match(text, @"^\[(wave|dance|proud|sad|curious|nuzzle|gift|yawn|shy|tear|ponder|comfort|doze)\]\s*(.+)$", RegexOptions.Singleline);
        return m.Success ? new(true, m.Groups[2].Value, m.Groups[1].Value) : new(true, text);
    }
}
