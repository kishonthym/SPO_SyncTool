// Decompiled with JetBrains decompiler
// Type: Sharepoint.DataLoader.SharepointDataLoader
// Assembly: Sharepoint.DataLoader, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null
// MVID: E388B901-CF6F-4205-BF19-E39565075AC6
// Assembly location: C:\Work\Hofstädter\SharePointDataLoaderService\Sharepoint.DataLoader.exe

using Quartz;
using Quartz.Impl;
using Serilog;
using System;
using System.ComponentModel;
using System.Configuration;
using System.ServiceProcess;
using System.Threading;

#nullable disable
namespace Sharepoint.DataLoader;

public class SharepointDataLoader : ServiceBase
{
  private IContainer components;

  public SharepointDataLoader() => this.InitializeComponent();

  protected override void OnStart(string[] args)
  {
    try
    {
      Log.Information("DataLoader service starting...");
      IScheduler result = new StdSchedulerFactory().GetScheduler(new CancellationToken()).GetAwaiter().GetResult();
      result.Start();
      string cronExpression = $"0 0 {int.Parse(ConfigurationManager.AppSettings["StartHour"])} ? * *";
      result.ScheduleJob(JobBuilder.Create<DataLoaderJob>().WithIdentity("DataLoaderJob", "DataLoaderJobGroup").Build(), TriggerBuilder.Create().WithIdentity("DataLoaderJob", "DataLoaderJobGroup").WithCronSchedule(cronExpression).Build());
    }
    catch (Exception ex)
    {
      string message = ex.Message;
      Log.Error(ex, message);
    }
  }

  protected override void OnStop()
  {
    Log.Information("DataLoader service stopping...");
    Log.CloseAndFlush();
  }

  protected override void Dispose(bool disposing)
  {
    if (disposing && this.components != null)
      this.components.Dispose();
    base.Dispose(disposing);
  }

  private void InitializeComponent() => this.ServiceName = "Sharepoint Data Loader";
}
