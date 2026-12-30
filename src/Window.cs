using System;
using System.Drawing;
using System.IO;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Reflection;
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyProduct("EasyUnzip")]

internal sealed class Window : Form {
    static readonly Color Ink = Color.FromArgb(26,43,59), Green = Color.FromArgb(0,113,95),
        Muted = Color.FromArgb(78,101,120), Mist = Color.FromArgb(239,244,247);
    Label input, output, count, notice;
    Button select, change, start;
    Panel list;
    ProgressBar progress;
    List<Item> jobs = new List<Item>();
    List<Label> statuses = new List<Label>();
    bool busy;
    string source, destination;

    static Label TextAt(Control parent, string value, int x, int y, int width, int height, float size, Color color, bool bold) {
        var label = new Label { Text=value, Bounds=new Rectangle(x,y,width,height), ForeColor=color,
            Font=new Font("Microsoft YaHei UI", size, bold ? FontStyle.Bold : FontStyle.Regular),
            TextAlign=ContentAlignment.MiddleLeft, AutoEllipsis=true, UseMnemonic=false };
        parent.Controls.Add(label);
        return label;
    }
    Button ActionButton(string text, int x, int y, int width, bool primary) {
        var button = new Button { Text=text, Bounds=new Rectangle(x,y,width,38), FlatStyle=FlatStyle.Flat,
            BackColor=primary ? Green : Mist, ForeColor=primary ? Color.White : Ink,
            Font=new Font("Microsoft YaHei UI",9,FontStyle.Bold), UseVisualStyleBackColor=false };
        button.FlatAppearance.BorderSize=0;
        Controls.Add(button);
        return button;
    }

    internal Window() {
        AutoScaleMode=AutoScaleMode.Dpi;
        AutoScaleDimensions=new SizeF(96,96);
        ClientSize=new Size(824,570);
        BackColor=Color.White;
        Text="EasyUnzip";
        StartPosition=FormStartPosition.CenterScreen;
        FormBorderStyle=FormBorderStyle.FixedSingle;
        MaximizeBox=false;
        AllowDrop=true;
        TextAt(this,"EasyUnzip",30,17,250,50,22,Ink,true);
        TextAt(this,"ZIP   /   RAR      +      WINDOWS",568,26,242,30,10,Green,true);
        TextAt(this,"拖入文件夹预览压缩包，已有目录自动跳过。  Drop a folder to preview. Existing folders are skipped.",32,67,770,30,9,Muted,false);
        TextAt(this,"来源  FROM",32,109,106,38,9,Muted,true);
        TextAt(this,"输出  TO",32,157,106,38,9,Muted,true);
        input=TextAt(this,"选择或拖入文件夹  /  Select a folder",142,109,493,38,10,Ink,false);
        output=TextAt(this,"—",142,157,493,38,10,Ink,false);
        select=ActionButton("选择文件夹  Browse",645,109,147,false);
        change=ActionButton("更改输出  Change",645,157,147,false);
        change.Enabled=false;
        count=TextAt(this,"解压队列  /  Queue",32,210,760,35,11,Ink,true);
        var head=new Panel { Bounds=new Rectangle(32,252,760,34),BackColor=Mist };
        Controls.Add(head);
        TextAt(head,"文件  ARCHIVE",12,0,262,34,9,Muted,true);
        TextAt(head,"大小  SIZE",280,0,105,34,9,Muted,true);
        TextAt(head,"目标文件夹  FOLDER",392,0,173,34,9,Muted,true);
        TextAt(head,"状态  STATUS",578,0,157,34,9,Muted,true);
        list=new Panel {Bounds=new Rectangle(32,286,760,178),AutoScroll=true};
        Controls.Add(list);
        progress=new ProgressBar {Bounds=new Rectangle(32,477,760,6)};
        Controls.Add(progress);
        notice=TextAt(this,"等待选择文件夹  /  Ready",32,498,549,48,9,Muted,false);
        start=ActionButton("开始解压  Extract",598,503,194,true);
        start.Enabled=false;
        select.Click+=delegate { Pick(true); };
        change.Click+=delegate { Pick(false); };
        start.Click+=async delegate { await Execute(); };
        DragEnter+=delegate(object s,DragEventArgs e) {
            if (!busy && e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect=DragDropEffects.Copy;
        };
        DragDrop+=delegate(object s,DragEventArgs e) {
            var paths=(string[])e.Data.GetData(DataFormats.FileDrop);
            if (!busy && paths.Length==1 && Directory.Exists(paths[0])) Preview(paths[0],Path.Combine(paths[0],"Extracted"));
            else if (!busy) notice.Text="请拖入一个文件夹  /  Drop one folder";
        };
        FormClosing+=delegate(object s,FormClosingEventArgs e) { if (busy) e.Cancel=true; };
    }

    void Pick(bool from) {
        using (var picker=new FolderBrowserDialog()) {
            picker.Description=from ? "选择来源 / Source" : "选择输出 / Destination";
            if (picker.ShowDialog(this)==DialogResult.OK) {
                string path=picker.SelectedPath;
                Preview(from ? path : source, from ? Path.Combine(path,"Extracted") : path);
            }
        }
    }

    internal void Preview(string path, string target) {
        source=path; destination=target;
        input.Text=path; output.Text=target;
        progress.Value=0;
        while (list.Controls.Count>0) list.Controls[0].Dispose();
        statuses.Clear(); jobs.Clear();
        change.Enabled=true; start.Enabled=false;
        count.Text="解压队列  /  Queue";
        try { jobs=Batch.Plan(path,target); }
        catch (Exception ex) { notice.Text=ex.Message; return; }
        int ready=0;
        for(int i=0;i<jobs.Count;i++) {
            Item job=jobs[i];
            var row=new Panel { Bounds=new Rectangle(0,44*i,736,43), BackColor=i%2==0 ? Color.White : Color.FromArgb(248,250,252) };
            list.Controls.Add(row);
            TextAt(row,Path.GetFileName(job.FileName),12,0,258,43,9,Ink,true);
            TextAt(row,(job.Size/1048576.0).ToString("0.00")+" MB",280,0,109,43,9,Muted,false);
            TextAt(row,Path.GetFileName(job.Target),392,0,174,43,9,Ink,false);
            bool skip=job.Exists;
            if (!skip) ready++;
            statuses.Add(TextAt(row,skip ? "已存在  Skip" : "待解压  Ready",578,0,156,43,9,skip ? Muted : Green,true));
        }
        count.Text="解压队列  /  Queue     "+jobs.Count;
        notice.Text=jobs.Count==0 ? "当前目录没有 ZIP 或 RAR  /  No archives" :
            String.Format("待解压 {0}  Ready     ·     已存在 {1}  Existing",ready,jobs.Count-ready);
        start.Enabled=ready>0;
    }

    internal async Task Execute() {
        if (busy || !start.Enabled) return;
        busy=true;
        select.Enabled=change.Enabled=start.Enabled=false;
        int ok=0,skip=0,errors=0;
        progress.Maximum=jobs.Count;
        var log=new List<string>();
        for(int i=0;i<jobs.Count;i++) {
            var job=jobs[i];
            var status=statuses[i];
            notice.Text=(i+1)+" / "+jobs.Count+"    "+Path.GetFileName(job.FileName);
            status.Text="处理中  Busy";
            try {
                if (await Task.Run(()=>Batch.Extract(job))) { ok++; status.Text="已完成  Done"; }
                else { skip++; status.Text="已跳过  Skip"; }
            } catch (Exception ex) {
                errors++; status.Text="失败  Failed"; status.ForeColor=Color.Firebrick;
                log.Add(Path.GetFileName(job.FileName)+"  "+ex.Message);
            }
            progress.Value=i+1;
        }
        notice.Text=String.Format("完成 {0} Done    ·    跳过 {1} Skipped    ·    失败 {2} Failed",ok,skip,errors);
        if (errors>0) {
            try {
                string file="Errors-"+Guid.NewGuid().ToString("N").Substring(0,8)+".log";
                using (var writer=new StreamWriter(new FileStream(Path.Combine(destination,file),FileMode.CreateNew)))
                    foreach (var line in log) writer.WriteLine(line);
                notice.Text+="\n"+file;
            } catch { MessageBox.Show(String.Join(Environment.NewLine,log),"EasyUnzip"); }
        }
        busy=false;
        select.Enabled=change.Enabled=true;
    }

    [STAThread] static void Main() {
        Application.EnableVisualStyles();
        Application.Run(new Window());
    }
}
