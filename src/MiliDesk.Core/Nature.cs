namespace MiliDesk.Core;

public sealed partial class Care
{
    public double Energy { get; set; } = 85;
    public int Bond { get; set; } = 10;
    public double Boredom { get; set; }
    public double Safety => Math.Clamp(Bond * .6 + Mood * .4, 0, 100);
    public double Curiosity => Math.Clamp((Energy + Boredom + Mood) / 3, 0, 100);
    public string React(string area, int streak) => streak >= 5 ? "pout" : area switch
    {
        "head" => "pet",
        "ear" => "listen",
        "cheek" => "nuzzle",
        "chin" => "rub",
        "back" => "stretch",
        "paw" => "wave",
        "tail" => "tailtap",
        _ => Bond >= 60 ? "belly" : "startle"
    };
    public string Choose(int roll, bool ledge)
    {
        if (Hungry) return roll % 2 == 0 ? "sniff" : "sad";
        if (Energy < 22) return roll % 2 == 0 ? "nap" : "yawn";
        if (ledge && roll % 7 == 0) return "slide";
        if (Boredom > 50 && roll % 2 == 0) return roll % 4 == 0 ? "ball" : "butterfly";
        if (Safety >= 60 && roll % 4 == 1) return roll % 8 == 1 ? "knead" : "roll";
        string[] ids = ["rub", "wash", "scratch", "sit", "groom", "curious", "peek", "hide", "wave", "lick", "stretch", "sniff", "yawn", "dance"];
        return ids[roll % ids.Length];
    }
}
