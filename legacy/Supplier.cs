// Decompiled with JetBrains decompiler
// Type: Application.DataContracts.Supplier
// Assembly: Application.DataContracts, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 93E9E7F4-096D-4B97-9536-FCD320A29766
// Assembly location: C:\Work\Hofstädter\SharePointDataLoaderService\Application.DataContracts.dll

#nullable disable
namespace Application.DataContracts;

public class Supplier
{
  public int Id { get; set; }

  public string SupplierCode { get; set; }

  public string Title { get; set; }

  public bool Deleted { get; set; }
}
