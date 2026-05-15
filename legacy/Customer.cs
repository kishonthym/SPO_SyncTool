// Decompiled with JetBrains decompiler
// Type: Application.DataContracts.Customer
// Assembly: Application.DataContracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 93E9E7F4-096D-4B97-9536-FCD320A29766
// Assembly location: C:\Work\Hofstädter\SharePointDataLoaderService\Application.DataContracts.dll

#nullable disable
namespace Application.DataContracts;

public class Customer
{
  public int Id { get; set; }

  public string Title { get; set; }

  public string CustomerCode { get; set; }

  public string Zip { get; set; }

  public string Settlement { get; set; }

  public string Address { get; set; }

  public string Phone { get; set; }

  public string Mobile { get; set; }

  public bool Deleted { get; set; }
}
