using Microsoft.Win32;
using MiliDesk.Core;
using MiliDesk.Windows;
namespace MiliDesk.App;

internal sealed partial class Session
{
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    static string Command => "\"" + Application.ExecutablePath + "\"";
    void Settings(Actor actor)
    {
        var pet = actor.Pet;
        using var form = new Form
        {
            Text = "米粒  ·  设置",
            Font = new Font("Microsoft YaHei UI", 10),
            BackColor = Color.FromArgb(255, 249, 239),
            ForeColor = Color.FromArgb(73, 51, 49),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            StartPosition = FormStartPosition.CenterScreen,
            TopMost = true,
            Icon = icon
        };
        var stack = new TableLayoutPanel { AutoSize = true, Padding = new Padding(18), ColumnCount = 2 };
        form.Controls.Add(stack);
        void Row(string caption, Control item)
        {
            int r = stack.RowCount++;
            stack.Controls.Add(new Label { Text = caption, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(4, 8, 14, 8) }, 0, r);
            stack.Controls.Add(item, 1, r);
        }
        var name = new TextBox { Text = pet.Name, MaxLength = 20, Width = 192 };
        var traits = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 192 };
        traits.Items.AddRange(["黏人", "高冷", "贪吃", "胆小", "调皮", "慵懒"]); traits.SelectedIndex = (int)pet.Temper;
        Row("名字", name); Row("性格", traits);
        TrackBar Slider(int min, int max, int value, int tick) => new() { Minimum = min, Maximum = max, Value = value, TickFrequency = tick, Width = 192 };
        var size = Slider(2, 5, Data.Size, 1); var volume = Slider(0, 100, Data.Volume, 10);
        Row("大小", size); Row("音量", volume);
        CheckBox Option(string text, bool value)
        {
            var box = new CheckBox { Text = text, AutoSize = true, Checked = value };
            int r = stack.RowCount++; stack.Controls.Add(box, 0, r); stack.SetColumnSpan(box, 2); return box;
        }
        var auto = Option("自主活动", Data.Auto);
        var climb = Option("窗口攀爬", Data.Climb);
        var full = Option("全屏时隐藏", Data.HideFull);
        var pass = Option("鼠标穿透 · 左键托盘图标可找回", Data.Pass);
        var startup = Option("登录时启动此版本", false);
        bool enabled = false;
        if (smoke) startup.Enabled = false;
        else try { using var key = Registry.CurrentUser.OpenSubKey(RunKey); startup.Checked = enabled = key?.GetValue("MiliDesk") as string == Command; }
            catch { startup.Enabled = false; }
        var ok = new Button { Text = "保存", AutoSize = true, BackColor = Color.FromArgb(255, 201, 143), FlatStyle = FlatStyle.Flat };
        var cancel = new Button { Text = "取消", AutoSize = true, DialogResult = DialogResult.Cancel };
        var bottom = new FlowLayoutPanel { AutoSize = true }; bottom.Controls.AddRange([ok, cancel]); Row("", bottom);
        form.AcceptButton = ok; form.CancelButton = cancel;
        ok.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(name.Text)) { name.Focus(); return; }
            if (startup.Enabled && enabled != startup.Checked)
            {
                try
                {
                    using var key = Registry.CurrentUser.CreateSubKey(RunKey);
                    if (startup.Checked) key.SetValue("MiliDesk", Command);
                    else if (key.GetValue("MiliDesk") as string == Command) key.DeleteValue("MiliDesk", false);
                }
                catch { MessageBox.Show(form, "启动项无法写入，其他选项仍可保存。"); }
            }
            pet.Name = name.Text.Trim(); pet.Temper = (Temper)traits.SelectedIndex;
            Data.Auto = auto.Checked; Data.Climb = climb.Checked; Data.HideFull = full.Checked;
            Data.Size = size.Value; Data.Pass = pass.Checked; Data.Volume = volume.Value;
            foreach (var a in actors) Native.Pass(a.Handle, Data.Pass);
            foreach (var s in sounds.Values) s.Dispose(); sounds.Clear();
            Save(); form.Close();
        };
        if (smoke) form.Shown += (_, _) => { name.Text = "星星"; ok.PerformClick(); };
        form.ShowDialog();
    }
}
