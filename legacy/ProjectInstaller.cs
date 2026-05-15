// Decompiled with JetBrains decompiler
// Type: Sharepoint.DataLoader.ProjectInstaller
// Assembly: Sharepoint.DataLoader, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null
// MVID: E388B901-CF6F-4205-BF19-E39565075AC6
// Assembly location: C:\Work\Hofstädter\SharePointDataLoaderService\Sharepoint.DataLoader.exe

using System.ComponentModel;
using System.Configuration.Install;
using System.ServiceProcess;

#nullable disable
namespace Sharepoint.DataLoader;

[RunInstaller(true)]
public class ProjectInstaller : Installer
{
  private IContainer components;
  private ServiceProcessInstaller serviceProcessInstaller;
  private ServiceInstaller SharePointDataLoader;

  public ProjectInstaller() => this.InitializeComponent();

  protected override void Dispose(bool disposing)
  {
    if (disposing && this.components != null)
      this.components.Dispose();
    base.Dispose(disposing);
  }

  private void InitializeComponent()
  {
    this.serviceProcessInstaller = new ServiceProcessInstaller();
    this.SharePointDataLoader = new ServiceInstaller();
    this.serviceProcessInstaller.Account = ServiceAccount.LocalService;
    this.serviceProcessInstaller.Password = (string) null;
    this.serviceProcessInstaller.Username = (string) null;
    this.SharePointDataLoader.Description = "Sharepoint csv data loader";
    this.SharePointDataLoader.DisplayName = "Sharepoint data loader service";
    this.SharePointDataLoader.ServiceName = "SharePointDataLoader";
    this.SharePointDataLoader.StartType = ServiceStartMode.Automatic;
    this.Installers.AddRange(new Installer[2]
    {
      (Installer) this.serviceProcessInstaller,
      (Installer) this.SharePointDataLoader
    });
  }
}
