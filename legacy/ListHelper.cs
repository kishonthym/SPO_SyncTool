// Decompiled with JetBrains decompiler
// Type: Application.Sharepoint.ListHelper
// Assembly: Application.Sharepoint, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null
// MVID: C616B7E9-9DF4-435B-9E4C-1776DEF2AB17
// Assembly location: C:\Work\Hofstädter\SharePointDataLoaderService\Application.Sharepoint.dll

#nullable disable
namespace Application.Sharepoint;

public static class ListHelper
{
  public const string Cikkek = "Cikkek";
  public const string Vevok = "Vevok";
  public const string Szallitok = "Szallitok";

  public static class ListItemHelper
  {
    public static class Cikkek
    {
      public const string Id = "Id";
      public const string ProductCode = "ProductCode";
      public const string PartnerProductCode = "PartnerProdCode";
      public const string Name = "Title";
      public const string Me = "Me";
      public const string Deleted = "Deleted";
      public const string Query = "<View><Query><Where><Eq><FieldRef Name='ProductCode'/> <Value Type='Text'>{0}</Value></Eq></Where></Query><ViewFields><FieldRef Name='ProductCode' /><FieldRef Name='PartnerProdCode' /><FieldRef Name='Title' /><FieldRef Name='Deleted' /><FieldRef Name='Me' /><FieldRef Name='ID' /></ViewFields></View>";
    }

    public static class Vevok
    {
      public const string Id = "Id";
      public const string Name = "Title";
      public const string VevoKod = "VevoKod";
      public const string Zip = "Zip";
      public const string Settlement = "Settlement";
      public const string Address = "Address";
      public const string Telefon = "Telefon";
      public const string Mobil = "Mobil";
      public const string Deleted = "Deleted";
      public const string Query = "<View><Query><Where><Eq><FieldRef Name='VevoKod'/> <Value Type='Number'>{0}</Value></Eq></Where></Query><ViewFields><FieldRef Name='VevoKod' /><FieldRef Name='Zip' /><FieldRef Name='Title' /><FieldRef Name='Deleted' /><FieldRef Name='Settlement' /><FieldRef Name='ID' /><FieldRef Name='Address' /><FieldRef Name='Telefon' /><FieldRef Name='Mobil' /></ViewFields></View>";
    }

    public static class Szallitok
    {
      public const string Id = "Id";
      public const string SzallitoKod = "SzallitoKod";
      public const string Name = "Title";
      public const string Deleted = "Deleted";
      public const string Query = "<View><Query><Where><Eq><FieldRef Name='SzallitoKod'/> <Value Type='Number'>{0}</Value></Eq></Where></Query><ViewFields><FieldRef Name='SzallitoKod' /><FieldRef Name='Title' /><FieldRef Name='Deleted' /><FieldRef Name='ID' /></ViewFields></View>";
    }
  }
}
