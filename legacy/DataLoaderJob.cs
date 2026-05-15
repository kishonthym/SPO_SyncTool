// Decompiled with JetBrains decompiler
// Type: Sharepoint.DataLoader.DataLoaderJob
// Assembly: Sharepoint.DataLoader, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null
// MVID: E388B901-CF6F-4205-BF19-E39565075AC6
// Assembly location: C:\Work\Hofstädter\SharePointDataLoaderService\Sharepoint.DataLoader.exe

using Application.CsvRead;
using Application.DataContracts;
using Application.Sharepoint;
using Quartz;
using Serilog;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Threading.Tasks;

#nullable disable
namespace Sharepoint.DataLoader;

public class DataLoaderJob : IJob
{
  public Task Execute(IJobExecutionContext context)
  {
    SharepointService sharepointService = new SharepointService();
    string appSetting1 = ConfigurationManager.AppSettings["FilePath"];
    string str1 = Path.Combine(appSetting1, "Archive", DateTime.Now.ToString("yyyyMMddHHmm"));
    if (!Directory.Exists(str1))
      Directory.CreateDirectory(str1);
    string appSetting2 = ConfigurationManager.AppSettings["ProductsFileName"];
    string str2 = Path.Combine(appSetting1, appSetting2);
    if (File.Exists(str2))
    {
      Log.Information("Updating product code table items started.");
      List<Product> productList = CsvReader.GetProductList(str2);
      sharepointService.UpdateProductList(productList);
      File.Move(str2, Path.Combine(str1, appSetting2));
      Log.Information("Updating product code table items finished.");
    }
    string appSetting3 = ConfigurationManager.AppSettings["CustomersFileName"];
    string str3 = Path.Combine(appSetting1, appSetting3);
    if (File.Exists(str3))
    {
      Log.Information("Updating customer code table items started.");
      List<Customer> customerList = CsvReader.GetCustomerList(str3);
      sharepointService.UpdateCustomerList(customerList);
      File.Move(str3, Path.Combine(str1, appSetting3));
      Log.Information("Updating customer code table items finished.");
    }
    string appSetting4 = ConfigurationManager.AppSettings["SuppliersFileName"];
    string str4 = Path.Combine(appSetting1, appSetting4);
    if (File.Exists(str4))
    {
      Log.Information("Updating supplier code table items started.");
      List<Supplier> supplierList = CsvReader.GetSupplierList(str4);
      sharepointService.UpdateSuppliersList(supplierList);
      File.Move(str4, Path.Combine(str1, appSetting4));
      Log.Information("Updating supplier code table items finished.");
    }
    return (Task) Task.FromResult<bool>(true);
  }
}
