// Decompiled with JetBrains decompiler
// Type: Sharepoint.DataLoader.Program
// Assembly: Sharepoint.DataLoader, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null
// MVID: E388B901-CF6F-4205-BF19-E39565075AC6
// Assembly location: C:\Work\Hofstädter\SharePointDataLoaderService\Sharepoint.DataLoader.exe

using Serilog;
using System;
using System.IO;
using System.ServiceProcess;

#nullable disable
namespace Sharepoint.DataLoader;

internal static class Program
{
  private static void Main()
  {
    Program.InitializeLogger();
    ServiceBase.Run(new ServiceBase[1]
    {
      (ServiceBase) new SharepointDataLoader()
    });
  }

  private static void InitializeLogger()
  {
    string str = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Log");
    if (!Directory.Exists(str))
      Directory.CreateDirectory(str);
    Log.Logger = (ILogger) new LoggerConfiguration().WriteTo.File(Path.Combine(str, "log.txt"), shared: true, rollingInterval: RollingInterval.Day, retainedFileCountLimit: new int?(14)).CreateLogger();
  }
}
