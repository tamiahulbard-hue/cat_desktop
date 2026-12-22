// Build with the Windows .NET Framework C# compiler. No network or elevation.
using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Windows.Forms;
using System.Diagnostics;
using System.Collections.Generic;

internal static class Setup
{
    static void Extract(string target)
    {
        string root = Path.GetFullPath(target).TrimEnd('\\') + "\\";
        if (Directory.Exists(target) || File.Exists(target)) throw new IOException("Target already exists.");
        Directory.CreateDirectory(root);
        using (Stream data = Assembly.GetExecutingAssembly().GetManifestResourceStream("payload"))
        using (ZipArchive zip = new ZipArchive(data, ZipArchiveMode.Read))
        {
            const string prefix = "MiliDesk-win-x64/";
            foreach (ZipArchiveEntry entry in zip.Entries)
            {
                if (!entry.FullName.StartsWith(prefix, StringComparison.Ordinal)) throw new InvalidDataException();
                string part = entry.FullName.Substring(prefix.Length);
                if (part.Contains(":") || Path.IsPathRooted(part)) throw new InvalidDataException();
                string path = Path.GetFullPath(Path.Combine(root,part));
                if (!path.StartsWith(root,StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException();
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                using (Stream input=entry.Open())
                using (FileStream output=new FileStream(path,FileMode.CreateNew,FileAccess.Write))
                {
                    input.CopyTo(output);
                    if (output.Length!=entry.Length) throw new InvalidDataException();
                }
            }
        }
        if (!File.Exists(Path.Combine(root,"MiliDesk.exe"))) throw new InvalidDataException();
    }

    [STAThread]
    static int Main(string[] args)
    {
        bool test = args.Length==1 && args[0]=="--verify";
        string version=Assembly.GetExecutingAssembly().GetName().Version.ToString(3);
        string title="MiliDesk "+version;
        string target="";
        try
        {
            if(test)
            {
                target=Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location),"setup-test-"+Guid.NewGuid().ToString("N"));
                Extract(target);
                return 0;
            }
            Application.EnableVisualStyles();
            bool zh=System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="zh";
            string parent=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","MiliDesk");
            target=Path.Combine(parent,version);
            if(Directory.Exists(target)) target+="-"+Guid.NewGuid().ToString("N").Substring(0,8);
            string prompt=zh?"请先退出旧版。安装到以下新目录并创建开始菜单快捷方式？原版文件和存档将保留。":"Exit older versions first. Install here and add a Start menu shortcut? Existing files and saves are kept.";
            if(MessageBox.Show(prompt+Environment.NewLine+target,title,MessageBoxButtons.OKCancel,MessageBoxIcon.Question)!=DialogResult.OK)return 0;
            Extract(target);
            string app=Path.Combine(target,"MiliDesk.exe");
            string shortcut=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),title+".lnk");
            if(File.Exists(shortcut))shortcut=Path.Combine(Path.GetDirectoryName(shortcut),"MiliDesk "+Path.GetFileName(target)+".lnk");
            dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
            dynamic link=shell.CreateShortcut(shortcut);
            link.TargetPath=app;
            link.WorkingDirectory=target;
            link.Save();
            if(MessageBox.Show(zh?"安装完成。现在启动米粒？":"Installed. Start MiliDesk now?","MiliDesk",MessageBoxButtons.YesNo)==DialogResult.Yes)
                Process.Start(app);
            return 0;
        }
        catch(Exception e)
        {
            if (!test) MessageBox.Show(target+Environment.NewLine+e.Message,"MiliDesk",MessageBoxButtons.OK,MessageBoxIcon.Warning);
            return 1;
        }
    }
}
