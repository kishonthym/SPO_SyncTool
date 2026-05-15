// Decompiled with JetBrains decompiler
// Type: Application.CsvRead.CsvReader
// Assembly: Application.CsvRead, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 8A4F0154-DE1F-477B-B5E1-62334333D703
// Assembly location: C:\Work\Hofstädter\SharePointDataLoaderService\Application.CsvRead.dll

using Application.DataContracts;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

#nullable disable
namespace Application.CsvRead;

public class CsvReader
{
  public static List<Supplier> GetSupplierList(string filePath)
  {
    List<Supplier> supplierList = new List<Supplier>();
    if (!File.Exists(filePath))
      return supplierList;
    using (StreamReader streamReader = new StreamReader(filePath, Encoding.GetEncoding("ISO-8859-2")))
    {
      bool flag = true;
      while (!streamReader.EndOfStream)
      {
        string str = streamReader.ReadLine();
        if (flag)
        {
          flag = false;
        }
        else
        {
          string[] strArray = str.Split(';');
          if (strArray.Length >= 1)
          {
            if (strArray.Length <= 2)
            {
              try
              {
                Supplier supplier = new Supplier()
                {
                  SupplierCode = strArray[0],
                  Title = strArray[1]
                };
                supplierList.Add(supplier);
              }
              catch (Exception ex)
              {
              }
            }
          }
        }
      }
    }
    return supplierList;
  }

  public static List<Product> GetProductList(string filePath)
  {
    List<Product> productList = new List<Product>();
    if (!File.Exists(filePath))
      return productList;
    using (StreamReader streamReader = new StreamReader(filePath, Encoding.GetEncoding("ISO-8859-2")))
    {
      bool flag = true;
      while (!streamReader.EndOfStream)
      {
        string str = streamReader.ReadLine();
        if (flag)
        {
          flag = false;
        }
        else
        {
          string[] strArray = str.Split(';');
          if (strArray.Length >= 1)
          {
            if (strArray.Length <= 4)
            {
              try
              {
                Product product = new Product()
                {
                  ProductCode = strArray[0],
                  PartnerProdCode = strArray[1],
                  Title = strArray[2],
                  Me = strArray[3]
                };
                productList.Add(product);
              }
              catch (Exception ex)
              {
              }
            }
          }
        }
      }
    }
    return productList;
  }

  public static List<Customer> GetCustomerList(string filePath)
  {
    List<Customer> customerList = new List<Customer>();
    if (!File.Exists(filePath))
      return customerList;
    using (StreamReader streamReader = new StreamReader(filePath, Encoding.GetEncoding("ISO-8859-2")))
    {
      bool flag = true;
      while (!streamReader.EndOfStream)
      {
        string str = streamReader.ReadLine();
        if (flag)
        {
          flag = false;
        }
        else
        {
          string[] strArray = str.Split(';');
          if (strArray.Length >= 1)
          {
            if (strArray.Length <= 7)
            {
              try
              {
                Customer customer = new Customer()
                {
                  CustomerCode = strArray[0],
                  Title = strArray[1],
                  Zip = strArray[2],
                  Settlement = strArray[3],
                  Address = strArray[4]
                };
                customerList.Add(customer);
              }
              catch (Exception ex)
              {
              }
            }
          }
        }
      }
    }
    return customerList;
  }
}
