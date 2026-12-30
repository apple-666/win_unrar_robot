using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;

internal static class Tests {
    static void Check(bool pass, string test) {
        if (!pass) throw new Exception(test);
        Console.WriteLine("PASS "+test);
    }
    static void Zip(string file, string name, int kb) {
        using (var z=ZipFile.Open(file, ZipArchiveMode.Create))
        using (var s=z.CreateEntry(name,CompressionLevel.NoCompression).Open()) {
            byte[] bytes=new byte[kb*1024];
            new Random(42).NextBytes(bytes);
            s.Write(bytes,0,bytes.Length);
        }
    }
    [STAThread] static void Main() {
        string root=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"easy-"+Guid.NewGuid().ToString("N"))).FullName;
        try {
            var dest=Path.Combine(root,"Extracted");
            Check(Batch.Plan(root,dest).Count==0,"empty");
            string file=Path.Combine(root,"项目 素材.zip");
            Zip(file,"资料/test.txt",256);
            byte[] old=File.ReadAllBytes(file);
            var job=Batch.Plan(root,dest).Single();
            Check(Batch.Extract(job) && File.ReadAllBytes(Path.Combine(job.Target,"资料/test.txt")).Length==262144,"Unicode ZIP");
            Check(!Batch.Extract(job) && old.SequenceEqual(File.ReadAllBytes(file)),"skip and preserve");
            File.WriteAllText(Path.Combine(root,"photo.jpg"),"photo");
            foreach (var name in new[]{"Pack.part01.rar","Pack.part02.rar","Pack.zip","Bad.zip"})
                File.WriteAllText(Path.Combine(root,name),"invalid");
            Zip(Path.Combine(root,"Unsafe.zip"),"../escaped.txt",1);
            var jobs=Batch.Plan(root,dest);
            Check(jobs.Count==5 && jobs.Select(i=>i.Target).Distinct().Count()==5,"ignore photo, group parts, unique outputs");
            foreach(var bad in jobs.Where(i=>i.FileName.EndsWith("Bad.zip")||i.FileName.EndsWith("Unsafe.zip"))) {
                try { Batch.Extract(bad); throw new Exception("invalid ZIP accepted"); }
                catch(InvalidDataException) { Check(!Directory.Exists(bad.Target),"reject "+Path.GetFileName(bad.FileName)); }
            }
            Check(!File.Exists(Path.Combine(dest,"escaped.txt")) && Directory.GetDirectories(dest).Length==1,"no escape or staging leftovers");
            var real=Environment.GetEnvironmentVariable("EASY_RAR_TEST");
            if (!String.IsNullOrEmpty(real)) {
                var rar=Batch.Plan(real,Path.Combine(root,"rar")).Single();
                Check(Batch.Extract(rar) && File.ReadAllBytes(Path.Combine(rar.Target,"sample.bin")).SequenceEqual(File.ReadAllBytes(Path.Combine(real,"sample.bin"))),"real multipart RAR");
            }
            Application.EnableVisualStyles();
            using(var form=new Window()) {
                form.ShowInTaskbar=false;
                form.StartPosition=FormStartPosition.Manual;
                form.Location=new Point(-10000,-10000);
                form.Show();
                form.Preview(root,dest);
                var task=form.Execute();
                while(!task.IsCompleted) Application.DoEvents();
                task.GetAwaiter().GetResult();
                Check(Directory.GetFiles(dest,"Errors-*.log").Length==1,"error log");
                var image=Environment.GetEnvironmentVariable("EASY_SCREENSHOT");
                if(!String.IsNullOrEmpty(image)) {
                    var demo=Directory.CreateDirectory(Path.Combine(root,"Demo")).FullName;
                    foreach(var name in new[]{"Camera roll.zip","Design kit.zip","Project files.zip","旅行手册.zip"})
                        Zip(Path.Combine(demo,name),"sample.bin",new FileInfo(Path.Combine(demo,name)).Name.Length*125);
                    Directory.CreateDirectory(Path.Combine(demo,"Extracted","Design kit"));
                    var previous=Directory.GetCurrentDirectory();
                    Directory.SetCurrentDirectory(root);
                    form.Preview("Demo",@"Demo\Extracted");
                    Application.DoEvents();
                    using(var bitmap=new Bitmap(form.Width,form.Height)) {
                        form.DrawToBitmap(bitmap,new Rectangle(Point.Empty,form.Size));
                        bitmap.Save(image,System.Drawing.Imaging.ImageFormat.Png);
                    }
                    var run=form.Execute();
                    while(!run.IsCompleted) Application.DoEvents();
                    run.GetAwaiter().GetResult();
                    Check(Directory.GetDirectories(@"Demo\Extracted").Length==4,"GUI batch");
                    Directory.SetCurrentDirectory(previous);
                }
            }
        } finally { Directory.Delete(root,true); }
    }
}
