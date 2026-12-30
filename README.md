# EasyUnzip

**Windows 批量解压工具** · Preview ZIP and RAR archives before extracting them into separate folders.

[下载 EasyUnzip.exe](https://github.com/apple-666/win_unrar_robot/releases/latest/download/EasyUnzip.exe)　·　[版本说明 / Releases](https://github.com/apple-666/win_unrar_robot/releases)　·　[English](#english)

![EasyUnzip 预览窗口，四个压缩包中有一个已存在，将被跳过](docs/preview.png)

## 三步解压

1. 拖入一个文件夹，或点击 **选择文件夹**。只扫描当前层，保留原压缩包。
2. 核对队列中的文件大小和目标文件夹。默认输出到来源下的 `Extracted`，可以更改。
3. 点击 **开始解压**。已有目标直接跳过，失败记录在输出目录的 `Errors-*.log`。输出目录不可写时会弹窗提示。

| 输入 | 处理结果 |
| --- | --- |
| `Photo.zip` | 解压到 `Extracted/Photo/` |
| `Trip.part01.rar`、`Trip.part02.rar` | 以第一卷为入口，只排队一次，所有分卷须在同一目录 |
| `Design.zip`，目标已存在 | 跳过，保留原内容 |

**运行环境**　64 位 Windows 10/11，.NET Framework 4.8。ZIP 由系统组件处理。RAR 需要另行安装已更新的 WinRAR，程序从系统注册表定位同目录的 Rar.exe，发布包不包含 WinRAR。

**使用边界**　仅处理可信来源的压缩包，提前确认剩余空间。暂不支持加密包、分卷 ZIP 或递归扫描。单个 RAR 任务上限 10 分钟。此版本未进行代码签名。旧 BAT 脚本与桌面版相互独立，行为不同，桌面版不会调用它们。

## English

Download the portable executable above. Drop one folder, review the queue, choose a destination and click **Extract**. EasyUnzip scans the top level only. It stages each extraction in a temporary folder and skips existing destinations. Original archives stay in place. Look for `Errors-*.log` in the output directory if an item fails.

Requires Windows 10/11 x64 with .NET Framework 4.8. ZIP works out of the box. For RAR, install an up-to-date copy of WinRAR with Rar.exe. Keep multipart sets together. Encrypted archives and split ZIP files are unsupported. Use trusted archives only and check available disk space. The portable executable is unsigned.

## 从源码构建 / Build and test

在仓库根目录打开 PowerShell，使用 .NET Framework 自带的 C# 编译器。无需额外的 NuGet 包。

```powershell
.\build.ps1 -Test
.\out\EasyUnzip.exe
```

[核心逻辑](src/Batch.cs) · [Windows 界面](src/Window.cs) · [测试用例](tests/Tests.cs)

For the optional multipart test, set `EASY_RAR_TEST` to a directory containing one multipart RAR set and its original `sample.bin`. Set `EASY_SCREENSHOT` to an output PNG path to capture the sample preview and run the GUI batch check.
